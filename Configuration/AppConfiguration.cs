using Microsoft.Extensions.Configuration;

namespace ElScrobblo.Configuration;

public static class AppConfiguration
{
    public static IConfigurationRoot Build(string[] args) =>
        new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
            .AddJsonFile(Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json"), optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .AddCommandLine(args)
            .Build();

    public static LastFmOptions GetLastFmOptions(this IConfiguration configuration)
    {
        var options = new LastFmOptions();
        configuration.GetSection("LastFm").Bind(options);
        return options;
    }
}
