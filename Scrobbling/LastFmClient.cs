using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using ElScrobblo.Configuration;

namespace ElScrobblo.Scrobbling;

public sealed class LastFmClient : IDisposable
{
    private readonly LastFmOptions _options;
    private readonly HttpClient _httpClient;
    private readonly bool _disposeHttpClient;

    public LastFmClient(LastFmOptions options)
        : this(options, new HttpClient(), disposeHttpClient: true)
    {
    }

    public LastFmClient(LastFmOptions options, HttpClient httpClient, bool disposeHttpClient = false)
    {
        _options = options;
        _httpClient = httpClient;
        _disposeHttpClient = disposeHttpClient;
    }

    public async Task<string> GetRequestTokenAsync(CancellationToken cancellationToken)
    {
        var document = await PostForDocumentAsync(new Dictionary<string, string>
        {
            ["method"] = "auth.getToken"
        }, cancellationToken);

        ThrowIfFailed(document);
        return document.Root?.Element("token")?.Value.Trim()
            ?? throw new InvalidOperationException("Last.fm did not return a request token.");
    }

    public async Task<LastFmSession> GetSessionAsync(string token, CancellationToken cancellationToken)
    {
        var document = await PostForDocumentAsync(new Dictionary<string, string>
        {
            ["method"] = "auth.getSession",
            ["token"] = token
        }, cancellationToken);

        ThrowIfFailed(document);
        var session = document.Root?.Element("session");
        var name = session?.Element("name")?.Value.Trim();
        var key = session?.Element("key")?.Value.Trim();

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException("Last.fm did not return a session key.");
        }

        return new LastFmSession(name ?? "Last.fm user", key);
    }

    public Task<LastFmApiResult> UpdateNowPlayingAsync(
        PendingScrobble scrobble,
        string sessionKey,
        CancellationToken cancellationToken)
    {
        var parameters = BuildTrackParameters("track.updateNowPlaying", scrobble, sessionKey, includeTimestamp: false);
        return PostForResultAsync(parameters, cancellationToken);
    }

    public Task<LastFmApiResult> ScrobbleAsync(
        IReadOnlyList<PendingScrobble> scrobbles,
        string sessionKey,
        CancellationToken cancellationToken)
    {
        if (scrobbles.Count == 0)
        {
            return Task.FromResult(LastFmApiResult.Success());
        }

        var parameters = new Dictionary<string, string>
        {
            ["method"] = "track.scrobble",
            ["sk"] = sessionKey
        };

        for (var index = 0; index < scrobbles.Count; index++)
        {
            AddIndexedTrackParameters(parameters, scrobbles[index], index);
        }

        return PostForResultAsync(parameters, cancellationToken);
    }

    public static Uri BuildAuthorizationUri(string apiKey, string token) =>
        new($"https://www.last.fm/api/auth/?api_key={Uri.EscapeDataString(apiKey)}&token={Uri.EscapeDataString(token)}");

    public void Dispose()
    {
        if (_disposeHttpClient)
        {
            _httpClient.Dispose();
        }
    }

    private async Task<LastFmApiResult> PostForResultAsync(
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken)
    {
        var document = await PostForDocumentAsync(parameters, cancellationToken);
        if (TryReadFailure(document, out var failure))
        {
            return failure;
        }

        var ignoredMessages = document
            .Descendants("ignoredMessage")
            .Select(element => element.Value.Trim())
            .Where(value => value.Length > 0)
            .ToArray();

        var ignoredCount = document
            .Descendants()
            .Attributes("ignored")
            .Select(attribute => int.TryParse(attribute.Value, CultureInfo.InvariantCulture, out var value) ? value : 0)
            .DefaultIfEmpty(0)
            .Max();

        return LastFmApiResult.Success(ignoredCount, ignoredMessages);
    }

    private async Task<XDocument> PostForDocumentAsync(
        Dictionary<string, string> parameters,
        CancellationToken cancellationToken)
    {
        _options.ValidateForApiUse();

        parameters["api_key"] = _options.ApiKey!;
        parameters["api_sig"] = Sign(parameters, _options.SharedSecret!);

        using var content = new FormUrlEncodedContent(parameters);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/x-www-form-urlencoded")
        {
            CharSet = Encoding.UTF8.WebName
        };

        using var response = await _httpClient.PostAsync(_options.ApiBaseUrl, content, cancellationToken);
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);
    }

    private static Dictionary<string, string> BuildTrackParameters(
        string method,
        PendingScrobble scrobble,
        string sessionKey,
        bool includeTimestamp)
    {
        var parameters = new Dictionary<string, string>
        {
            ["method"] = method,
            ["artist"] = scrobble.Artist,
            ["track"] = scrobble.Track,
            ["sk"] = sessionKey
        };

        AddOptionalTrackParameters(parameters, scrobble, prefix: null);

        if (includeTimestamp)
        {
            parameters["timestamp"] = scrobble.StartedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        }

        return parameters;
    }

    private static void AddIndexedTrackParameters(Dictionary<string, string> parameters, PendingScrobble scrobble, int index)
    {
        parameters[$"artist[{index}]"] = scrobble.Artist;
        parameters[$"track[{index}]"] = scrobble.Track;
        parameters[$"timestamp[{index}]"] = scrobble.StartedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        AddOptionalTrackParameters(parameters, scrobble, $"[{index}]");
    }

    private static void AddOptionalTrackParameters(
        Dictionary<string, string> parameters,
        PendingScrobble scrobble,
        string? prefix)
    {
        AddOptional(parameters, $"album{prefix}", scrobble.Album);
        AddOptional(parameters, $"albumArtist{prefix}", scrobble.AlbumArtist);
        AddOptional(parameters, $"duration{prefix}", scrobble.DurationSeconds?.ToString(CultureInfo.InvariantCulture));
        AddOptional(parameters, $"trackNumber{prefix}", scrobble.TrackNumber?.ToString(CultureInfo.InvariantCulture));
    }

    private static void AddOptional(Dictionary<string, string> parameters, string name, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parameters[name] = value;
        }
    }

    private static string Sign(IReadOnlyDictionary<string, string> parameters, string sharedSecret)
    {
        var builder = new StringBuilder();
        foreach (var pair in parameters
            .Where(pair => pair.Key != "format" && pair.Key != "callback" && pair.Key != "api_sig")
            .OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            builder.Append(pair.Key);
            builder.Append(pair.Value);
        }

        builder.Append(sharedSecret);
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(builder.ToString()));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static void ThrowIfFailed(XDocument document)
    {
        if (TryReadFailure(document, out var failure))
        {
            throw new InvalidOperationException(failure.DisplayMessage);
        }
    }

    private static bool TryReadFailure(XDocument document, out LastFmApiResult result)
    {
        var status = document.Root?.Attribute("status")?.Value;
        if (!string.Equals(status, "failed", StringComparison.OrdinalIgnoreCase))
        {
            result = LastFmApiResult.Success();
            return false;
        }

        var error = document.Root?.Element("error");
        var code = int.TryParse(error?.Attribute("code")?.Value, CultureInfo.InvariantCulture, out var parsedCode)
            ? parsedCode
            : (int?)null;
        result = LastFmApiResult.Failure(code, error?.Value.Trim());
        return true;
    }
}
