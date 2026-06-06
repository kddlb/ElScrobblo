using Windows.Media.Control;

namespace ElScrobblo.Playback;

public sealed record PlaybackSnapshot(
    DateTimeOffset ObservedAt,
    string SourceAppUserModelId,
    GlobalSystemMediaTransportControlsSessionPlaybackStatus PlaybackStatus,
    Windows.Media.MediaPlaybackType? PlaybackType,
    Windows.Media.MediaPlaybackAutoRepeatMode? AutoRepeatMode,
    bool? IsShuffleActive,
    double? PlaybackRate,
    MediaTrackMetadata Metadata,
    TimelineSnapshot Timeline)
{
    public static readonly TimeSpan MinimumScrobbleTrackDuration = TimeSpan.FromSeconds(30);

    public static readonly TimeSpan MaximumScrobbleProgressThreshold = TimeSpan.FromMinutes(4);

    public bool IsPlaying =>
        PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

    public bool IsTrackLongEnoughForScrobble =>
        Metadata.Duration > MinimumScrobbleTrackDuration;

    public TimeSpan ScrobbleProgressThreshold
    {
        get
        {
            if (Metadata.Duration <= TimeSpan.Zero)
            {
                return TimeSpan.Zero;
            }

            var halfway = Metadata.Duration / 2;
            return halfway < MaximumScrobbleProgressThreshold
                ? halfway
                : MaximumScrobbleProgressThreshold;
        }
    }

    public bool HasEnoughProgressForScrobble =>
        ScrobbleProgressThreshold > TimeSpan.Zero
        && Timeline.Position >= ScrobbleProgressThreshold;
}
