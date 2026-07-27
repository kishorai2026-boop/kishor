using Microsoft.Extensions.Configuration;

namespace Noviq.Rtg.Infrastructure.Logging;

public static class LoggingPathResolver
{
    public static string Resolve(
        string component,
        IConfiguration configuration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(component);
        ArgumentNullException.ThrowIfNull(configuration);

        var configured =
            configuration["Logging:FilePath"];

        var directory =
            string.IsNullOrWhiteSpace(configured)
                ? GetDefaultDirectory()
                : Environment.ExpandEnvironmentVariables(
                    configured.Trim());

        Directory.CreateDirectory(directory);

        return Path.Combine(
            directory,
            $"NoviqRtg-{component}-.log");
    }

    private static string GetDefaultDirectory()
    {
        var basePath =
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(basePath))
        {
            basePath = AppContext.BaseDirectory;
        }

        return Path.Combine(
            basePath,
            "NOVIQ",
            "NoviqRtg",
            "Logs");
    }
}
