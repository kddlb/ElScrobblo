using ElScrobblo.Playback;
using ElScrobblo.Scrobbling;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace ElScrobblo;

public static class ConsoleDashboard
{
    public static async Task RunAsync(
        ConsoleTrackingState state,
        Task trackerTask,
        CancellationToken cancellationToken,
        LastFmTrackingState? lastFmState = null)
    {
        await AnsiConsole.Live(Render(state, lastFmState))
            .AutoClear(false)
            .StartAsync(async context =>
            {
                while (!trackerTask.IsCompleted && !cancellationToken.IsCancellationRequested)
                {
                    context.UpdateTarget(Render(state, lastFmState));
                    await Task.Delay(250, cancellationToken);
                }

                context.UpdateTarget(Render(state, lastFmState));
            });
    }

    private static IRenderable Render(ConsoleTrackingState state, LastFmTrackingState? lastFmState)
    {
        var renderState = state.SnapshotForRender();
        var renderLastFmState = lastFmState?.SnapshotForRender();
        var snapshot = renderState.Snapshot;

        var grid = new Grid()
            .AddColumn(new GridColumn().NoWrap())
            .AddColumn();

        grid.AddRow("[grey]Status[/]", Markup.Escape(renderState.StatusMessage));
        grid.AddRow("[grey]Source[/]", Markup.Escape(snapshot?.SourceAppUserModelId ?? "Waiting for Apple Music"));
        grid.AddRow("[grey]Track[/]", Markup.Escape(snapshot?.Metadata.DisplayTitle ?? "Unknown title"));
        grid.AddRow("[grey]Artist[/]", Markup.Escape(snapshot?.Metadata.DisplayArtist ?? "Unknown artist"));
        grid.AddRow("[grey]Album[/]", Markup.Escape(snapshot?.Metadata.AlbumTitle ?? "Unknown album"));
        grid.AddRow("[grey]Playback[/]", Markup.Escape(snapshot?.PlaybackStatus.ToString() ?? "Not available"));
        grid.AddRow("[grey]Position[/]", Markup.Escape(FormatPosition(snapshot)));
        grid.AddRow("[grey]Scrobble length[/]", Markup.Escape(FormatBool(snapshot?.IsTrackLongEnoughForScrobble)));
        grid.AddRow("[grey]Scrobble progress[/]", Markup.Escape(FormatScrobbleProgress(snapshot)));
        grid.AddRow("[grey]Snapshots[/]", renderState.SnapshotCount.ToString());
        grid.AddRow("[grey]Sessions[/]", renderState.SessionChangeCount.ToString());

        if (renderLastFmState is not null)
        {
            grid.AddRow("[grey]Last.fm API key[/]", FormatPresent(renderLastFmState.ApiKeyConfigured));
            grid.AddRow("[grey]Last.fm secret[/]", FormatPresent(renderLastFmState.SharedSecretConfigured));
            grid.AddRow("[grey]Last.fm session[/]", FormatPresent(renderLastFmState.SessionPresent));
            grid.AddRow("[grey]Now playing[/]", Markup.Escape(renderLastFmState.LastNowPlayingResult));
            grid.AddRow("[grey]Scrobble[/]", Markup.Escape(renderLastFmState.LastScrobbleResult));
            grid.AddRow("[grey]Pending retries[/]", renderLastFmState.PendingRetryCount.ToString());

            if (renderLastFmState.AuthRequired && renderLastFmState.Warning is not null)
            {
                grid.AddRow("[yellow]Last.fm auth[/]", Markup.Escape(renderLastFmState.Warning));
            }
        }

        var events = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Time")
            .AddColumn("Event")
            .AddColumn("Details");

        foreach (var playbackEvent in renderState.RecentEvents.Reverse())
        {
            events.AddRow(
                Markup.Escape(playbackEvent.ObservedAt.ToLocalTime().ToString("HH:mm:ss")),
                Markup.Escape(playbackEvent.Kind.ToString()),
                Markup.Escape(playbackEvent.Description));
        }

        if (renderState.RecentEvents.Count == 0)
        {
            events.AddRow("-", "Waiting", "No events observed yet");
        }

        return new Panel(
                new Rows(
                    new Markup("[bold]ElScrobblo Apple Music Tracker[/]"),
                    grid,
                    events))
            .Header("GSMTC")
            .Expand();
    }

    private static string FormatPosition(PlaybackSnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return "--:-- / --:--";
        }

        return $"{FormatTime(snapshot.Timeline.Position)} / {FormatTime(snapshot.Metadata.Duration)}";
    }

    private static string FormatTime(TimeSpan value)
    {
        if (value <= TimeSpan.Zero)
        {
            return "--:--";
        }

        return value.TotalHours >= 1
            ? value.ToString(@"h\:mm\:ss")
            : value.ToString(@"m\:ss");
    }

    private static string FormatBool(bool? value) =>
        value switch
        {
            true => "Yes",
            false => "No",
            null => "Unknown"
        };

    private static string FormatPresent(bool value) => value ? "Present" : "Missing";

    private static string FormatScrobbleProgress(PlaybackSnapshot? snapshot)
    {
        if (snapshot is null)
        {
            return "Unknown";
        }

        return $"{FormatBool(snapshot.HasEnoughProgressForScrobble)} ({FormatTime(snapshot.ScrobbleProgressThreshold)} threshold)";
    }
}
