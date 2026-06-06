using ElScrobblo.Scrobbling;
using Spectre.Console;

namespace ElScrobblo.Cli;

public static class StatusCommand
{
    public static int Execute(CancellationToken cancellationToken)
    {
        var services = RuntimeServicesProvider.Current;
        var sessionStore = new LastFmSessionStore();
        var table = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn("Item")
            .AddColumn("Status");

        table.AddRow("Last.fm API key", services.LastFmOptions.HasApiKey ? "[green]Present[/]" : "[red]Missing[/]");
        table.AddRow("Last.fm shared secret", services.LastFmOptions.HasSharedSecret ? "[green]Present[/]" : "[red]Missing[/]");
        table.AddRow("Last.fm session", sessionStore.HasSession() ? "[green]Present[/]" : "[yellow]Missing[/]");
        table.AddRow("Retry cache", PendingCacheStatus());

        AnsiConsole.Write(table);

        if (!services.LastFmOptions.IsConfigured)
        {
            AnsiConsole.MarkupLine("[yellow]Set LastFm__ApiKey and LastFm__SharedSecret or fill appsettings.json before auth/track.[/]");
        }

        if (!sessionStore.HasSession())
        {
            AnsiConsole.MarkupLine("[yellow]Run `dotnet run -- auth` to authorize Last.fm scrobbling.[/]");
        }

        return 0;
    }

    private static string PendingCacheStatus()
    {
        try
        {
            var count = new PendingScrobbleCache().CountAsync(CancellationToken.None).GetAwaiter().GetResult();
            return count == 0 ? "Empty" : $"{count} pending";
        }
        catch (Exception ex)
        {
            return Markup.Escape($"Unavailable: {ex.Message}");
        }
    }
}
