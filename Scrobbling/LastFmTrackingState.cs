namespace ElScrobblo.Scrobbling;

public sealed class LastFmTrackingState
{
    private readonly Lock _lock = new();

    public bool ApiKeyConfigured { get; private set; }

    public bool SharedSecretConfigured { get; private set; }

    public bool SessionPresent { get; private set; }

    public bool AuthRequired { get; private set; }

    public string LastNowPlayingResult { get; private set; } = "Not sent";

    public string LastScrobbleResult { get; private set; } = "Not sent";

    public int PendingRetryCount { get; private set; }

    public string? Warning { get; private set; }

    public void RecordConfiguration(bool apiKeyConfigured, bool sharedSecretConfigured, bool sessionPresent)
    {
        lock (_lock)
        {
            ApiKeyConfigured = apiKeyConfigured;
            SharedSecretConfigured = sharedSecretConfigured;
            SessionPresent = sessionPresent;
            AuthRequired = !sessionPresent;
            Warning = !sessionPresent ? "Run `dotnet run -- auth` to authorize Last.fm." : null;
        }
    }

    public void RecordSessionMissing()
    {
        lock (_lock)
        {
            SessionPresent = false;
            AuthRequired = true;
            Warning = "Last.fm session is missing or invalid.";
        }
    }

    public void RecordNowPlaying(string message)
    {
        lock (_lock)
        {
            LastNowPlayingResult = message;
        }
    }

    public void RecordScrobble(string message)
    {
        lock (_lock)
        {
            LastScrobbleResult = message;
        }
    }

    public void RecordPendingRetryCount(int count)
    {
        lock (_lock)
        {
            PendingRetryCount = count;
        }
    }

    public LastFmTrackingState SnapshotForRender()
    {
        lock (_lock)
        {
            return new LastFmTrackingState
            {
                ApiKeyConfigured = ApiKeyConfigured,
                SharedSecretConfigured = SharedSecretConfigured,
                SessionPresent = SessionPresent,
                AuthRequired = AuthRequired,
                LastNowPlayingResult = LastNowPlayingResult,
                LastScrobbleResult = LastScrobbleResult,
                PendingRetryCount = PendingRetryCount,
                Warning = Warning
            };
        }
    }
}
