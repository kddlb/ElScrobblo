namespace ElScrobblo.Playback;

public interface IPlaybackEventSink
{
    ValueTask OnSessionChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnSnapshotAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnMetadataChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnPlaybackStateChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnTimelineChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnTrackChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnTrackStartedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnTrackEndedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnSeekDetectedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);

    ValueTask OnScrobbleCandidateAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken);
}
