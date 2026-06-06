namespace ElScrobblo.Playback;

public sealed class CompositePlaybackEventSink : IPlaybackEventSink
{
    private readonly IReadOnlyList<IPlaybackEventSink> _sinks;

    public CompositePlaybackEventSink(params IPlaybackEventSink[] sinks)
    {
        _sinks = sinks;
    }

    public async ValueTask OnSessionChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnSessionChangedAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnSnapshotAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnSnapshotAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnMetadataChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnMetadataChangedAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnPlaybackStateChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnPlaybackStateChangedAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnTimelineChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnTimelineChangedAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnTrackChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnTrackChangedAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnTrackStartedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnTrackStartedAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnTrackEndedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnTrackEndedAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnSeekDetectedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnSeekDetectedAsync(playbackEvent, token), cancellationToken);

    public async ValueTask OnScrobbleCandidateAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        await DispatchAsync((sink, token) => sink.OnScrobbleCandidateAsync(playbackEvent, token), cancellationToken);

    private async ValueTask DispatchAsync(
        Func<IPlaybackEventSink, CancellationToken, ValueTask> dispatch,
        CancellationToken cancellationToken)
    {
        foreach (var sink in _sinks)
        {
            await dispatch(sink, cancellationToken);
        }
    }
}
