using Windows.Media.Control;

namespace ElScrobblo.Tracking;

public static class AppleMusicSessionMatcher
{
    private static readonly string[] AppleMusicSourceTokens =
    [
        "applemusic",
        "apple music",
        "itunes"
    ];

    public static GlobalSystemMediaTransportControlsSession? FindAppleMusicSession(
        IReadOnlyList<GlobalSystemMediaTransportControlsSession> sessions)
    {
        return sessions.FirstOrDefault(IsAppleMusicSession);
    }

    public static bool IsAppleMusicSession(GlobalSystemMediaTransportControlsSession session)
    {
        var sourceAppUserModelId = session.SourceAppUserModelId;
        return !string.IsNullOrWhiteSpace(sourceAppUserModelId)
            && AppleMusicSourceTokens.Any(token =>
                sourceAppUserModelId.Contains(token, StringComparison.OrdinalIgnoreCase));
    }
}
