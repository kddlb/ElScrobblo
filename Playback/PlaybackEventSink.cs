namespace ElScrobblo.Playback;

public abstract class PlaybackEventSink : IPlaybackEventSink
{
    public virtual ValueTask OnSessionChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnSnapshotAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnMetadataChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnPlaybackStateChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnTimelineChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnTrackChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnTrackStartedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnTrackEndedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnSeekDetectedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;

    public virtual ValueTask OnScrobbleCandidateAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken) =>
        ValueTask.CompletedTask;
}
