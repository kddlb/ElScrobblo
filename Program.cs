using ElScrobblo.Cli;
using Spectre.Console;

RuntimeServicesProvider.Initialize(args);

using var commandCancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    commandCancellation.Cancel();
};

return await DispatchAsync(args, commandCancellation.Token);

static async Task<int> DispatchAsync(string[] args, CancellationToken cancellationToken)
{
    var command = args.FirstOrDefault();
    if (string.IsNullOrWhiteSpace(command))
    {
        return await TrackCommand.ExecuteAsync(cancellationToken);
    }

    return command.ToLowerInvariant() switch
    {
        "track" => await TrackCommand.ExecuteAsync(cancellationToken),
        "auth" => await AuthCommand.ExecuteAsync(cancellationToken),
        "logout" => LogoutCommand.Execute(cancellationToken),
        "status" => StatusCommand.Execute(cancellationToken),
        "-h" or "--help" or "help" => ShowHelp(),
        _ => ShowUnknownCommand(command)
    };
}

static int ShowUnknownCommand(string command)
{
    AnsiConsole.MarkupLine($"[red]Unknown command:[/] {Markup.Escape(command)}");
    return ShowHelp(exitCode: 2);
}

static int ShowHelp(int exitCode = 0)
{
    var table = new Table()
        .Border(TableBorder.Rounded)
        .AddColumn("Command")
        .AddColumn("Description");

    table.AddRow("track", "Track Apple Music playback and scrobble eligible plays to Last.fm. Default command.");
    table.AddRow("auth", "Authorize Last.fm desktop access and store the session in Windows Credential Locker.");
    table.AddRow("logout", "Remove the stored Last.fm session from Windows Credential Locker.");
    table.AddRow("status", "Show Last.fm configuration and session status without printing secrets.");

    AnsiConsole.Write(new Markup("[bold]ElScrobblo[/]\n"));
    AnsiConsole.Write(table);
    return exitCode;
}
