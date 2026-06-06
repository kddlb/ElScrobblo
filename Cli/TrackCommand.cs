using ElScrobblo.Playback;
using ElScrobblo.Scrobbling;
using ElScrobblo.Tracking;
using Spectre.Console;

namespace ElScrobblo.Cli;

public static class TrackCommand
{
    public static async Task<int> ExecuteAsync(CancellationToken commandCancellationToken)
    {
        var services = RuntimeServicesProvider.Current;
        var consoleState = new ConsoleTrackingState();
        var lastFmState = new LastFmTrackingState();
        var sessionStore = new LastFmSessionStore();
        var cache = new PendingScrobbleCache();
        lastFmState.RecordConfiguration(
            services.LastFmOptions.HasApiKey,
            services.LastFmOptions.HasSharedSecret,
            sessionStore.HasSession());
        lastFmState.RecordPendingRetryCount(await cache.CountAsync(commandCancellationToken));

        using var client = new LastFmClient(services.LastFmOptions);
        var consoleSink = new ConsolePlaybackEventSink(consoleState);
        var lastFmSink = new LastFmPlaybackEventSink(
            services.LastFmOptions,
            client,
            sessionStore,
            cache,
            lastFmState);
        var sink = new CompositePlaybackEventSink(consoleSink, lastFmSink);

        await using var tracker = new AppleMusicPlaybackTracker(sink);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(commandCancellationToken);

        Console.CancelKeyPress += (_, args) =>
        {
            args.Cancel = true;
            cancellation.Cancel();
        };

        try
        {
            var trackerTask = tracker.RunAsync(cancellation.Token);
            await ConsoleDashboard.RunAsync(consoleState, trackerTask, cancellation.Token, lastFmState);
            await trackerTask;
            return 0;
        }
        catch (OperationCanceledException)
        {
            AnsiConsole.MarkupLine("[grey]Tracker stopped.[/]");
            return 0;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteException(ex);
            return 1;
        }
    }
}
