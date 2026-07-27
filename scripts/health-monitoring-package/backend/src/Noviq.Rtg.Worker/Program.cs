using Noviq.Rtg.Infrastructure.Logging;
using Noviq.Rtg.Worker;
using Noviq.Rtg.Worker.Health;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddWindowsService(
    options =>
    {
        options.ServiceName = "Noviq RTG Worker";
    });

builder.Services.AddSystemd();

Log.Logger = LoggingBootstrap
    .Create(
        builder.Configuration,
        "Worker",
        builder.Environment.EnvironmentName)
    .CreateBootstrapLogger();

builder.Services.AddSerilog(
    (_, loggerConfiguration) =>
    {
        LoggingBootstrap.Configure(
            loggerConfiguration,
            builder.Configuration,
            "Worker",
            builder.Environment.EnvironmentName);
    });

try
{
    Log.Information(
        "Starting Noviq RTG Worker.");

    builder.Services.AddSingleton<WorkerHealthState>();
    builder.Services.AddSingleton<WorkerHeartbeatFile>();
    builder.Services.AddHostedService<Worker>();

    var host = builder.Build();

    await host.RunAsync();
}
catch (Exception exception)
{
    Log.Fatal(
        exception,
        "Noviq RTG Worker terminated unexpectedly.");

    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
