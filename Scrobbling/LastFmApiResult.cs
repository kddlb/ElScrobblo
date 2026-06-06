namespace ElScrobblo.Scrobbling;

public sealed record LastFmApiResult(
    bool IsSuccess,
    int? ErrorCode,
    string? Message,
    int IgnoredCount,
    IReadOnlyList<string> IgnoredMessages)
{
    public static LastFmApiResult Success(int ignoredCount = 0, IReadOnlyList<string>? ignoredMessages = null) =>
        new(true, null, null, ignoredCount, ignoredMessages ?? []);

    public static LastFmApiResult Failure(int? errorCode, string? message) =>
        new(false, errorCode, message, 0, []);

    public bool IsInvalidSession => ErrorCode == 9;

    public bool IsRetryableLastFmFailure => ErrorCode is 11 or 16;

    public string DisplayMessage
    {
        get
        {
            if (IsSuccess)
            {
                return IgnoredCount > 0
                    ? $"Accepted with {IgnoredCount} ignored scrobble(s): {string.Join("; ", IgnoredMessages)}"
                    : "OK";
            }

            return ErrorCode is null ? Message ?? "Failed" : $"Error {ErrorCode}: {Message ?? "Failed"}";
        }
    }
}
