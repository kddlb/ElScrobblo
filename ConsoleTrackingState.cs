using ElScrobblo.Playback;

namespace ElScrobblo;

public sealed class ConsoleTrackingState
{
    private readonly Lock _lock = new();
    private readonly Queue<AppleMusicPlaybackEvent> _recentEvents = new();

    public PlaybackSnapshot? Snapshot { get; private set; }

    public string StatusMessage { get; private set; } = "Starting tracker";

    public int SnapshotCount { get; private set; }

    public int SessionChangeCount { get; private set; }

    public IReadOnlyList<AppleMusicPlaybackEvent> RecentEvents
    {
        get
        {
            lock (_lock)
            {
                return _recentEvents.ToArray();
            }
        }
    }

    public void RecordSnapshot(PlaybackSnapshot snapshot)
    {
        lock (_lock)
        {
            Snapshot = snapshot;
            SnapshotCount++;
            StatusMessage = "Tracking Apple Music";
        }
    }

    public void RecordEvent(AppleMusicPlaybackEvent playbackEvent)
    {
        lock (_lock)
        {
            if (playbackEvent.Current is not null)
            {
                Snapshot = playbackEvent.Current;
            }

            if (playbackEvent.Kind == PlaybackEventKind.SessionChanged)
            {
                SessionChangeCount++;
                StatusMessage = playbackEvent.Description;
            }

            _recentEvents.Enqueue(playbackEvent);
            while (_recentEvents.Count > 8)
            {
                _recentEvents.Dequeue();
            }
        }
    }

    public ConsoleTrackingState SnapshotForRender()
    {
        lock (_lock)
        {
            var copy = new ConsoleTrackingState
            {
                Snapshot = Snapshot,
                StatusMessage = StatusMessage,
                SnapshotCount = SnapshotCount,
                SessionChangeCount = SessionChangeCount
            };

            foreach (var playbackEvent in _recentEvents)
            {
                copy._recentEvents.Enqueue(playbackEvent);
            }

            return copy;
        }
    }
}
