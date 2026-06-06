using ElScrobblo.Playback;
using Windows.Media.Control;

namespace ElScrobblo.Tracking;

public sealed class AppleMusicPlaybackTracker : IAsyncDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan SeekTolerance = TimeSpan.FromSeconds(3);

    private readonly IPlaybackEventSink _sink;
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private PlaybackSnapshot? _previousSnapshot;
    private bool _forceSessionRefresh = true;
    private bool _forceImportantPoll;
    private int _sessionRefreshCount;

    public AppleMusicPlaybackTracker(IPlaybackEventSink sink)
    {
        _sink = sink;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        _manager.SessionsChanged += OnSessionsChanged;
        _manager.CurrentSessionChanged += OnCurrentSessionChanged;

        while (!cancellationToken.IsCancellationRequested)
        {
            await RefreshSessionIfNeededAsync(cancellationToken);

            if (_session is null)
            {
                _previousSnapshot = null;
                await Task.Delay(PollInterval, cancellationToken);
                continue;
            }

            var snapshot = await BuildSnapshotAsync(_session);
            await DispatchSnapshotAsync(snapshot, cancellationToken);

            _previousSnapshot = snapshot;
            _forceImportantPoll = false;

            await Task.Delay(PollInterval, cancellationToken);
        }
    }

    public ValueTask DisposeAsync()
    {
        if (_manager is not null)
        {
            _manager.SessionsChanged -= OnSessionsChanged;
            _manager.CurrentSessionChanged -= OnCurrentSessionChanged;
        }

        UnsubscribeFromSession(_session);
        return ValueTask.CompletedTask;
    }

    private async Task RefreshSessionIfNeededAsync(CancellationToken cancellationToken)
    {
        if (!_forceSessionRefresh || _manager is null)
        {
            return;
        }

        _forceSessionRefresh = false;
        var nextSession = AppleMusicSessionMatcher.FindAppleMusicSession(_manager.GetSessions());
        if (ReferenceEquals(_session, nextSession))
        {
            return;
        }

        UnsubscribeFromSession(_session);
        _session = nextSession;
        SubscribeToSession(_session);
        _previousSnapshot = null;
        _sessionRefreshCount++;

        var playbackEvent = new AppleMusicPlaybackEvent(
            PlaybackEventKind.SessionChanged,
            DateTimeOffset.Now,
            null,
            null,
            _session is null
                ? "Waiting for Apple Music GSMTC session"
                : $"Tracking Apple Music session #{_sessionRefreshCount}: {_session.SourceAppUserModelId}");

        await _sink.OnSessionChangedAsync(playbackEvent, cancellationToken);
    }

    private async Task<PlaybackSnapshot> BuildSnapshotAsync(GlobalSystemMediaTransportControlsSession session)
    {
        var observedAt = DateTimeOffset.Now;
        var sourceAppUserModelId = session.SourceAppUserModelId;
        var playbackInfo = session.GetPlaybackInfo();
        var timeline = session.GetTimelineProperties();
        var mediaProperties = await session.TryGetMediaPropertiesAsync();

        var timelineSnapshot = new TimelineSnapshot(
            observedAt,
            timeline.LastUpdatedTime,
            timeline.Position,
            timeline.StartTime,
            timeline.EndTime,
            timeline.MinSeekTime,
            timeline.MaxSeekTime);
        var artistAlbum = SplitArtistAndAlbum(mediaProperties.Artist);
        var albumTitle = Normalize(mediaProperties.AlbumTitle) ?? artistAlbum.AlbumTitle;

        var metadata = new MediaTrackMetadata(
            sourceAppUserModelId,
            Normalize(mediaProperties.Title),
            artistAlbum.Artist,
            albumTitle,
            Normalize(mediaProperties.AlbumArtist),
            mediaProperties.TrackNumber,
            timelineSnapshot.Duration,
            mediaProperties.Thumbnail is not null);

        return new PlaybackSnapshot(
            observedAt,
            sourceAppUserModelId,
            playbackInfo.PlaybackStatus,
            playbackInfo.PlaybackType,
            playbackInfo.AutoRepeatMode,
            playbackInfo.IsShuffleActive,
            playbackInfo.PlaybackRate,
            metadata,
            timelineSnapshot);
    }

    private async Task DispatchSnapshotAsync(PlaybackSnapshot current, CancellationToken cancellationToken)
    {
        var previous = _previousSnapshot;
        await _sink.OnSnapshotAsync(CreateEvent(
            PlaybackEventKind.Snapshot,
            previous,
            current,
            $"Snapshot: {current.Metadata.DisplayArtist} - {current.Metadata.DisplayTitle}"), cancellationToken);

        if (previous is null)
        {
            if (current.IsPlaying)
            {
                await _sink.OnTrackStartedAsync(CreateEvent(
                    PlaybackEventKind.TrackStarted,
                    previous,
                    current,
                    "Initial playing track observed"), cancellationToken);
            }

            return;
        }

        if (HasMetadataChanged(previous, current))
        {
            await _sink.OnMetadataChangedAsync(CreateEvent(
                PlaybackEventKind.MetadataChanged,
                previous,
                current,
                "Metadata changed"), cancellationToken);

            await _sink.OnTrackChangedAsync(CreateEvent(
                PlaybackEventKind.TrackChanged,
                previous,
                current,
                "Track metadata changed"), cancellationToken);

            if (previous.IsPlaying)
            {
                await _sink.OnTrackEndedAsync(CreateEvent(
                    PlaybackEventKind.TrackEnded,
                    previous,
                    current,
                    "Previous track ended or was replaced"), cancellationToken);
            }

            if (current.IsPlaying)
            {
                await _sink.OnTrackStartedAsync(CreateEvent(
                    PlaybackEventKind.TrackStarted,
                    previous,
                    current,
                    "New track observed"), cancellationToken);
            }
        }

        if (previous.PlaybackStatus != current.PlaybackStatus)
        {
            await _sink.OnPlaybackStateChangedAsync(CreateEvent(
                PlaybackEventKind.PlaybackStateChanged,
                previous,
                current,
                $"Playback changed from {previous.PlaybackStatus} to {current.PlaybackStatus}"), cancellationToken);

            if (!previous.IsPlaying && current.IsPlaying)
            {
                await _sink.OnTrackStartedAsync(CreateEvent(
                    PlaybackEventKind.TrackStarted,
                    previous,
                    current,
                    "Playback started"), cancellationToken);
            }

            if (previous.IsPlaying && !current.IsPlaying)
            {
                await _sink.OnTrackEndedAsync(CreateEvent(
                    PlaybackEventKind.TrackEnded,
                    previous,
                    current,
                    "Playback stopped or paused"), cancellationToken);
            }
        }

        if (_forceImportantPoll || HasTimelineChanged(previous, current))
        {
            await _sink.OnTimelineChangedAsync(CreateEvent(
                PlaybackEventKind.TimelineChanged,
                previous,
                current,
                "Timeline changed"), cancellationToken);
        }

        if (HasSeeked(previous, current))
        {
            await _sink.OnSeekDetectedAsync(CreateEvent(
                PlaybackEventKind.SeekDetected,
                previous,
                current,
                "Likely seek or timeline jump detected"), cancellationToken);
        }

        if (IsScrobbleCandidatePlaceholder(previous, current))
        {
            await _sink.OnScrobbleCandidateAsync(CreateEvent(
                PlaybackEventKind.ScrobbleCandidate,
                previous,
                current,
                "Placeholder scrobble candidate threshold reached"), cancellationToken);
        }
    }

    private static AppleMusicPlaybackEvent CreateEvent(
        PlaybackEventKind kind,
        PlaybackSnapshot? previous,
        PlaybackSnapshot? current,
        string description)
    {
        return new AppleMusicPlaybackEvent(kind, DateTimeOffset.Now, previous, current, description);
    }

    private static bool HasMetadataChanged(PlaybackSnapshot previous, PlaybackSnapshot current)
    {
        return previous.Metadata.Title != current.Metadata.Title
            || previous.Metadata.Artist != current.Metadata.Artist
            || previous.Metadata.AlbumTitle != current.Metadata.AlbumTitle
            || previous.Metadata.AlbumArtist != current.Metadata.AlbumArtist
            || previous.Metadata.TrackNumber != current.Metadata.TrackNumber
            || previous.Metadata.Duration != current.Metadata.Duration;
    }

    private static bool HasTimelineChanged(PlaybackSnapshot previous, PlaybackSnapshot current)
    {
        return previous.Timeline.Position != current.Timeline.Position
            || previous.Timeline.StartTime != current.Timeline.StartTime
            || previous.Timeline.EndTime != current.Timeline.EndTime;
    }

    private static bool HasSeeked(PlaybackSnapshot previous, PlaybackSnapshot current)
    {
        if (!previous.IsPlaying || !current.IsPlaying)
        {
            return false;
        }

        var elapsed = current.ObservedAt - previous.ObservedAt;
        var expectedPosition = previous.Timeline.Position + elapsed;
        return (current.Timeline.Position - expectedPosition).Duration() > SeekTolerance;
    }

    private static bool IsScrobbleCandidatePlaceholder(PlaybackSnapshot previous, PlaybackSnapshot current)
    {
        if (!current.IsPlaying || HasMetadataChanged(previous, current))
        {
            return false;
        }

        return current.IsTrackLongEnoughForScrobble
            && !previous.HasEnoughProgressForScrobble
            && current.HasEnoughProgressForScrobble;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ArtistAlbum SplitArtistAndAlbum(string? artist)
    {
        var normalizedArtist = Normalize(artist);
        if (normalizedArtist is null)
        {
            return new ArtistAlbum(null, null);
        }

        const char appleMusicArtistAlbumSeparator = '\u2014';
        var separatorIndex = normalizedArtist.IndexOf(appleMusicArtistAlbumSeparator);
        if (separatorIndex < 0)
        {
            return new ArtistAlbum(normalizedArtist, null);
        }

        var parsedArtist = Normalize(normalizedArtist[..separatorIndex]);
        var parsedAlbum = Normalize(normalizedArtist[(separatorIndex + 1)..]);
        return new ArtistAlbum(parsedArtist, parsedAlbum);
    }

    private sealed record ArtistAlbum(string? Artist, string? AlbumTitle);

    private void SubscribeToSession(GlobalSystemMediaTransportControlsSession? session)
    {
        if (session is null)
        {
            return;
        }

        session.MediaPropertiesChanged += OnSessionChanged;
        session.PlaybackInfoChanged += OnSessionChanged;
        session.TimelinePropertiesChanged += OnSessionChanged;
    }

    private void UnsubscribeFromSession(GlobalSystemMediaTransportControlsSession? session)
    {
        if (session is null)
        {
            return;
        }

        session.MediaPropertiesChanged -= OnSessionChanged;
        session.PlaybackInfoChanged -= OnSessionChanged;
        session.TimelinePropertiesChanged -= OnSessionChanged;
    }

    private void OnSessionsChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        SessionsChangedEventArgs args)
    {
        _forceSessionRefresh = true;
        _forceImportantPoll = true;
    }

    private void OnCurrentSessionChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        CurrentSessionChangedEventArgs args)
    {
        _forceSessionRefresh = true;
        _forceImportantPoll = true;
    }

    private void OnSessionChanged(
        GlobalSystemMediaTransportControlsSession sender,
        object args)
    {
        _forceImportantPoll = true;
    }
}
