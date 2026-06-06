namespace ElScrobblo.Playback;

public sealed record AppleMusicPlaybackEvent(
    PlaybackEventKind Kind,
    DateTimeOffset ObservedAt,
    PlaybackSnapshot? Previous,
    PlaybackSnapshot? Current,
    string Description);
