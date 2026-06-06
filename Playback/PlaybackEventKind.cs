namespace ElScrobblo.Playback;

public enum PlaybackEventKind
{
    Snapshot,
    SessionChanged,
    MetadataChanged,
    PlaybackStateChanged,
    TimelineChanged,
    TrackChanged,
    TrackStarted,
    TrackEnded,
    SeekDetected,
    ScrobbleCandidate
}
