using ElScrobblo.Configuration;

namespace ElScrobblo.Cli;

public sealed class RuntimeServices
{
    public RuntimeServices(string[] args)
    {
        Configuration = AppConfiguration.Build(args);
        LastFmOptions = Configuration.GetLastFmOptions();
    }

    public Microsoft.Extensions.Configuration.IConfigurationRoot Configuration { get; }

    public LastFmOptions LastFmOptions { get; }
}

public static class RuntimeServicesProvider
{
    public static RuntimeServices Current { get; private set; } = new([]);

    public static void Initialize(string[] args)
    {
        Current = new RuntimeServices(FilterCommandName(args));
    }

    private static string[] FilterCommandName(string[] args)
    {
        if (args.Length == 0)
        {
            return args;
        }

        var first = args[0].ToLowerInvariant();
        return first is "track" or "auth" or "logout" or "status" or "help"
            ? args[1..]
            : args;
    }
}
