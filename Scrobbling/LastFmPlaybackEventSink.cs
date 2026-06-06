using ElScrobblo.Configuration;
using ElScrobblo.Playback;

namespace ElScrobblo.Scrobbling;

public sealed class LastFmPlaybackEventSink : PlaybackEventSink
{
    private readonly LastFmOptions _options;
    private readonly LastFmClient _client;
    private readonly LastFmSessionStore _sessionStore;
    private readonly PendingScrobbleCache _cache;
    private readonly LastFmTrackingState _state;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly HashSet<string> _submittedScrobbles = new(StringComparer.Ordinal);
    private string? _lastNowPlayingIdentity;
    private TrackStart? _currentTrackStart;

    public LastFmPlaybackEventSink(
        LastFmOptions options,
        LastFmClient client,
        LastFmSessionStore sessionStore,
        PendingScrobbleCache cache,
        LastFmTrackingState state)
    {
        _options = options;
        _client = client;
        _sessionStore = sessionStore;
        _cache = cache;
        _state = state;
    }

    public override async ValueTask OnTrackStartedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        await HandleTrackStartOrChangeAsync(playbackEvent, cancellationToken);
    }

    public override async ValueTask OnTrackChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        await HandleTrackStartOrChangeAsync(playbackEvent, cancellationToken);
    }

    public override async ValueTask OnScrobbleCandidateAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        if (playbackEvent.Current is null)
        {
            return;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            await RefreshPendingCountAsync(cancellationToken);
            await FlushCachedScrobblesAsync(cancellationToken);

            var startedAt = ResolveStartedAt(playbackEvent.Current);
            if (!PendingScrobble.TryCreate(playbackEvent.Current, startedAt, out var scrobble, out var error) || scrobble is null)
            {
                _state.RecordScrobble(error);
                return;
            }

            if (!_submittedScrobbles.Add(scrobble.DeduplicationKey))
            {
                _state.RecordScrobble("Skipped duplicate scrobble event.");
                return;
            }

            await SubmitOrCacheAsync(scrobble, cancellationToken);
            await RefreshPendingCountAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task HandleTrackStartOrChangeAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        if (playbackEvent.Current is null)
        {
            return;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var identity = TrackIdentity.From(playbackEvent.Current);
            _currentTrackStart = new TrackStart(identity, playbackEvent.ObservedAt);

            if (_lastNowPlayingIdentity == identity.Value)
            {
                return;
            }

            _lastNowPlayingIdentity = identity.Value;

            if (!PendingScrobble.TryCreate(playbackEvent.Current, playbackEvent.ObservedAt, out var scrobble, out var error) || scrobble is null)
            {
                _state.RecordNowPlaying(error.Replace("scrobble", "now-playing", StringComparison.OrdinalIgnoreCase));
                return;
            }

            var sessionKey = _sessionStore.TryGetSessionKey();
            _state.RecordConfiguration(_options.HasApiKey, _options.HasSharedSecret, sessionKey is not null);

            if (sessionKey is null)
            {
                _state.RecordNowPlaying("Skipped: Last.fm session missing.");
                return;
            }

            try
            {
                var result = await _client.UpdateNowPlayingAsync(scrobble, sessionKey, cancellationToken);
                if (result.IsInvalidSession)
                {
                    _sessionStore.ClearSession();
                    _state.RecordSessionMissing();
                }

                _state.RecordNowPlaying(result.DisplayMessage);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                _state.RecordNowPlaying($"Failed: {ex.Message}");
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task SubmitOrCacheAsync(PendingScrobble scrobble, CancellationToken cancellationToken)
    {
        var sessionKey = _sessionStore.TryGetSessionKey();
        _state.RecordConfiguration(_options.HasApiKey, _options.HasSharedSecret, sessionKey is not null);

        if (sessionKey is null)
        {
            _state.RecordScrobble("Skipped: Last.fm session missing.");
            return;
        }

        try
        {
            var result = await _client.ScrobbleAsync([scrobble], sessionKey, cancellationToken);
            if (result.IsSuccess)
            {
                _state.RecordScrobble(result.DisplayMessage);
                return;
            }

            if (result.IsInvalidSession)
            {
                _sessionStore.ClearSession();
                _state.RecordSessionMissing();
                await _cache.AddAsync(scrobble, cancellationToken);
                _state.RecordScrobble("Invalid Last.fm session; cached scrobble and auth is required.");
                return;
            }

            if (result.IsRetryableLastFmFailure)
            {
                await _cache.AddAsync(scrobble, cancellationToken);
                _state.RecordScrobble($"Cached retryable Last.fm failure: {result.DisplayMessage}");
                return;
            }

            _state.RecordScrobble($"Rejected: {result.DisplayMessage}");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            await _cache.AddAsync(scrobble, cancellationToken);
            _state.RecordScrobble($"Cached network failure: {ex.Message}");
        }
        catch (InvalidOperationException ex)
        {
            _state.RecordScrobble($"Failed: {ex.Message}");
        }
    }

    private async Task FlushCachedScrobblesAsync(CancellationToken cancellationToken)
    {
        var sessionKey = _sessionStore.TryGetSessionKey();
        if (sessionKey is null)
        {
            _state.RecordSessionMissing();
            return;
        }

        var pending = (await _cache.ReadAsync(cancellationToken)).ToList();
        if (pending.Count == 0)
        {
            return;
        }

        var batch = pending.Take(50).ToArray();
        try
        {
            var result = await _client.ScrobbleAsync(batch, sessionKey, cancellationToken);
            if (result.IsSuccess)
            {
                pending.RemoveRange(0, batch.Length);
                await _cache.ReplaceAsync(pending, cancellationToken);
                foreach (var scrobble in batch)
                {
                    _submittedScrobbles.Add(scrobble.DeduplicationKey);
                }

                _state.RecordScrobble($"Flushed {batch.Length} cached scrobble(s).");
                return;
            }

            if (result.IsInvalidSession)
            {
                _sessionStore.ClearSession();
                _state.RecordSessionMissing();
                _state.RecordScrobble("Invalid Last.fm session while flushing cache; auth is required.");
                return;
            }

            if (!result.IsRetryableLastFmFailure)
            {
                pending.RemoveRange(0, batch.Length);
                await _cache.ReplaceAsync(pending, cancellationToken);
                _state.RecordScrobble($"Dropped cached batch: {result.DisplayMessage}");
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _state.RecordScrobble($"Cache flush deferred: {ex.Message}");
        }
    }

    private async Task RefreshPendingCountAsync(CancellationToken cancellationToken)
    {
        _state.RecordPendingRetryCount(await _cache.CountAsync(cancellationToken));
    }

    private DateTimeOffset ResolveStartedAt(PlaybackSnapshot snapshot)
    {
        var identity = TrackIdentity.From(snapshot);
        if (_currentTrackStart is not null && _currentTrackStart.Identity == identity)
        {
            return _currentTrackStart.StartedAt;
        }

        return snapshot.ObservedAt - snapshot.Timeline.Position;
    }

    private sealed record TrackStart(TrackIdentity Identity, DateTimeOffset StartedAt);

    private sealed record TrackIdentity(string Value)
    {
        public static TrackIdentity From(PlaybackSnapshot snapshot) =>
            new(string.Join(
                "\u001f",
                Normalize(snapshot.Metadata.Artist),
                Normalize(snapshot.Metadata.Title),
                Normalize(snapshot.Metadata.AlbumTitle),
                snapshot.Metadata.Duration.TotalSeconds.ToString("F0", System.Globalization.CultureInfo.InvariantCulture)));

        private static string Normalize(string? value) =>
            string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim().ToUpperInvariant();
    }
}
