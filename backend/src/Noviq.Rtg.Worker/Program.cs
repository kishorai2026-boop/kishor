using Noviq.Rtg.Infrastructure.Logging;
using Noviq.Rtg.Worker;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

Log.Logger = LoggingBootstrap
    .Create(
        builder.Configuration,
        "Worker",
        builder.Environment.EnvironmentName)
    .CreateBootstrapLogger();

builder.Services.AddSerilog(
    (services, loggerConfiguration) =>
    {
        LoggingBootstrap.Configure(
            loggerConfiguration,
            builder.Configuration,
            "Worker",
            builder.Environment
                .EnvironmentName);
    });

try
{
    Log.Information(
        "Starting Noviq RTG Worker.");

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
