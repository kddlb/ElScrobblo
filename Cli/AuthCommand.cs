using System.Diagnostics;
using ElScrobblo.Scrobbling;
using Spectre.Console;

namespace ElScrobblo.Cli;

public static class AuthCommand
{
    public static async Task<int> ExecuteAsync(CancellationToken commandCancellationToken)
    {
        var services = RuntimeServicesProvider.Current;
        if (!services.LastFmOptions.IsConfigured)
        {
            AnsiConsole.MarkupLine("[red]Last.fm API credentials are missing.[/]");
            AnsiConsole.MarkupLine("Set [grey]LastFm__ApiKey[/] and [grey]LastFm__SharedSecret[/] or fill [grey]appsettings.json[/].");
            return 2;
        }

        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(commandCancellationToken);
        Console.CancelKeyPress += (_, args) =>
        {
            args.Cancel = true;
            cancellation.Cancel();
        };

        using var client = new LastFmClient(services.LastFmOptions);
        var sessionStore = new LastFmSessionStore();

        try
        {
            var token = await AnsiConsole.Status()
                .Spinner(Spinner.Known.Dots)
                .StartAsync("Requesting Last.fm token...", _ => client.GetRequestTokenAsync(cancellation.Token));
            var url = LastFmClient.BuildAuthorizationUri(services.LastFmOptions.ApiKey!, token);

            AnsiConsole.MarkupLine("[bold]Authorize ElScrobblo with Last.fm[/]");
            AnsiConsole.WriteLine(url.ToString());

            if (!TryOpenBrowser(url))
            {
                AnsiConsole.MarkupLine("[yellow]Could not open the browser automatically. Open the URL above manually.[/]");
            }

            if (!AnsiConsole.Confirm("Press Y after approving access in Last.fm.", defaultValue: true))
            {
                AnsiConsole.MarkupLine("[yellow]Authorization cancelled.[/]");
                return 1;
            }

            var session = await AnsiConsole.Status()
                .Spinner(Spinner.Known.Dots)
                .StartAsync("Exchanging token for session...", _ => client.GetSessionAsync(token, cancellation.Token));
            sessionStore.SaveSessionKey(session.SessionKey);
            AnsiConsole.MarkupLine($"[green]Stored Last.fm session for {Markup.Escape(session.UserName)}.[/]");
            return 0;
        }
        catch (OperationCanceledException)
        {
            AnsiConsole.MarkupLine("[grey]Authorization cancelled.[/]");
            return 1;
        }
        catch (Exception ex)
        {
            AnsiConsole.WriteException(ex);
            return 1;
        }
    }

    private static bool TryOpenBrowser(Uri uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = uri.ToString(),
                UseShellExecute = true
            });
            return true;
        }
        catch
        {
            return false;
        }
    }
}
