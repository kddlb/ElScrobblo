namespace ElScrobblo.Configuration;

public sealed class LastFmOptions
{
    public string? ApiKey { get; set; }

    public string? SharedSecret { get; set; }

    public string ApiBaseUrl { get; set; } = "https://ws.audioscrobbler.com/2.0/";

    public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);

    public bool HasSharedSecret => !string.IsNullOrWhiteSpace(SharedSecret);

    public bool IsConfigured => HasApiKey && HasSharedSecret;

    public void ValidateForApiUse()
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException(
                "Last.fm API credentials are missing. Set LastFm:ApiKey and LastFm:SharedSecret in appsettings.json or LastFm__ApiKey and LastFm__SharedSecret in the environment.");
        }
    }
}
