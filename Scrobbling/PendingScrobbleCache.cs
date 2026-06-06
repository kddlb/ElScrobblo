using System.Text.Json;

namespace ElScrobblo.Scrobbling;

public sealed class PendingScrobbleCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public PendingScrobbleCache()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ElScrobblo",
            "pending-scrobbles.json"))
    {
    }

    public PendingScrobbleCache(string filePath)
    {
        _filePath = filePath;
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return (await ReadCoreAsync(cancellationToken)).Count;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<IReadOnlyList<PendingScrobble>> ReadAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            return await ReadCoreAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task AddAsync(PendingScrobble scrobble, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var pending = await ReadCoreAsync(cancellationToken);
            if (pending.Any(existing => existing.DeduplicationKey == scrobble.DeduplicationKey))
            {
                return;
            }

            pending.Add(scrobble);
            await WriteCoreAsync(pending, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task ReplaceAsync(IReadOnlyList<PendingScrobble> scrobbles, CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await WriteCoreAsync(scrobbles, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<PendingScrobble>> ReadCoreAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<PendingScrobble>>(stream, JsonOptions, cancellationToken)
            ?? [];
    }

    private async Task WriteCoreAsync(IReadOnlyList<PendingScrobble> scrobbles, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

        if (scrobbles.Count == 0)
        {
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
            }

            return;
        }

        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, scrobbles, JsonOptions, cancellationToken);
    }
}
