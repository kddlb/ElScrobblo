namespace ElScrobblo.Playback;

public sealed record TimelineSnapshot(
    DateTimeOffset ObservedAt,
    DateTimeOffset LastUpdatedAt,
    TimeSpan Position,
    TimeSpan StartTime,
    TimeSpan EndTime,
    TimeSpan MinSeekTime,
    TimeSpan MaxSeekTime)
{
    public TimeSpan Duration => EndTime > StartTime ? EndTime - StartTime : TimeSpan.Zero;
}
