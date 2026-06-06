namespace ElScrobblo.Playback;

public sealed record MediaTrackMetadata(
    string SourceAppUserModelId,
    string? Title,
    string? Artist,
    string? AlbumTitle,
    string? AlbumArtist,
    int TrackNumber,
    TimeSpan Duration,
    bool HasThumbnail)
{
    public static MediaTrackMetadata Empty(string sourceAppUserModelId) =>
        new(sourceAppUserModelId, null, null, null, null, 0, TimeSpan.Zero, false);

    public string DisplayTitle => string.IsNullOrWhiteSpace(Title) ? "Unknown title" : Title;

    public string DisplayArtist => string.IsNullOrWhiteSpace(Artist) ? "Unknown artist" : Artist;
}
