using System.Text.Json;

namespace Noviq.Rtg.Worker.Health;

public sealed class WorkerHeartbeatFile(
    IConfiguration configuration)
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };

    public string FilePath { get; } =
        ResolvePath(configuration);

    public async Task WriteAsync(
        WorkerHealthSnapshot snapshot,
        CancellationToken cancellationToken)
    {
        var directory =
            Path.GetDirectoryName(FilePath)
            ?? AppContext.BaseDirectory;

        Directory.CreateDirectory(directory);

        var temporaryPath =
            $"{FilePath}.{Guid.NewGuid():N}.tmp";

        await File.WriteAllTextAsync(
            temporaryPath,
            JsonSerializer.Serialize(
                snapshot,
                JsonOptions),
            cancellationToken);

        File.Move(
            temporaryPath,
            FilePath,
            overwrite: true);
    }

    private static string ResolvePath(
        IConfiguration configuration)
    {
        var configured =
            configuration["WorkerHealth:HeartbeatFilePath"];

        if (!string.IsNullOrWhiteSpace(configured))
        {
            return Path.GetFullPath(
                Environment.ExpandEnvironmentVariables(
                    configured));
        }

        var localApplicationData =
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localApplicationData))
        {
            localApplicationData =
                AppContext.BaseDirectory;
        }

        return Path.Combine(
            localApplicationData,
            "NOVIQ",
            "NoviqRtg",
            "Health",
            "worker-heartbeat.json");
    }
}
