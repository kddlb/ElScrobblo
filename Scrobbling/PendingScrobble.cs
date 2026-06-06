namespace ElScrobblo.Scrobbling;

public sealed record PendingScrobble(
    string Artist,
    string Track,
    DateTimeOffset StartedAt,
    string? Album,
    string? AlbumArtist,
    int? DurationSeconds,
    int? TrackNumber)
{
    public string DeduplicationKey =>
        $"{Normalize(Artist)}\u001f{Normalize(Track)}\u001f{StartedAt.ToUnixTimeSeconds()}";

    public static bool TryCreate(
        ElScrobblo.Playback.PlaybackSnapshot snapshot,
        DateTimeOffset startedAt,
        out PendingScrobble? scrobble,
        out string error)
    {
        var artist = NormalizeForRequest(snapshot.Metadata.Artist);
        var track = NormalizeForRequest(snapshot.Metadata.Title);

        if (artist is null || track is null)
        {
            scrobble = null;
            error = "Last.fm scrobble skipped because artist or title is unknown.";
            return false;
        }

        scrobble = new PendingScrobble(
            artist,
            track,
            startedAt,
            NormalizeForRequest(snapshot.Metadata.AlbumTitle),
            NormalizeForRequest(snapshot.Metadata.AlbumArtist),
            snapshot.Metadata.Duration > TimeSpan.Zero ? (int)Math.Round(snapshot.Metadata.Duration.TotalSeconds) : null,
            snapshot.Metadata.TrackNumber > 0 ? snapshot.Metadata.TrackNumber : null);
        error = string.Empty;
        return true;
    }

    private static string Normalize(string value) => value.Trim().ToUpperInvariant();

    private static string? NormalizeForRequest(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
