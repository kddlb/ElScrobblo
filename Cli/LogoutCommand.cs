using ElScrobblo.Scrobbling;
using Spectre.Console;

namespace ElScrobblo.Cli;

public static class LogoutCommand
{
    public static int Execute(CancellationToken cancellationToken)
    {
        var removed = new LastFmSessionStore().ClearSession();
        AnsiConsole.MarkupLine(removed
            ? "[green]Removed stored Last.fm session.[/]"
            : "[yellow]No stored Last.fm session was found.[/]");
        return 0;
    }
}
