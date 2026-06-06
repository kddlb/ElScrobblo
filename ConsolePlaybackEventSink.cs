using ElScrobblo.Playback;

namespace ElScrobblo;

public sealed class ConsolePlaybackEventSink : PlaybackEventSink
{
    private readonly ConsoleTrackingState _state;

    public ConsolePlaybackEventSink(ConsoleTrackingState state)
    {
        _state = state;
    }

    public override ValueTask OnSessionChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnSnapshotAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        if (playbackEvent.Current is not null)
        {
            _state.RecordSnapshot(playbackEvent.Current);
        }

        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnMetadataChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnPlaybackStateChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnTimelineChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnTrackChangedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnTrackStartedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnTrackEndedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnSeekDetectedAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }

    public override ValueTask OnScrobbleCandidateAsync(AppleMusicPlaybackEvent playbackEvent, CancellationToken cancellationToken)
    {
        _state.RecordEvent(playbackEvent);
        return ValueTask.CompletedTask;
    }
}
