using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Noviq.Rtg.Api.Endpoints;
using Noviq.Rtg.Api.Health;
using Noviq.Rtg.Api.Middleware;
using Noviq.Rtg.Infrastructure;
using Noviq.Rtg.Infrastructure.Authentication;
using Noviq.Rtg.Infrastructure.Audit;
using Noviq.Rtg.Infrastructure.Authorization;
using Noviq.Rtg.Infrastructure.Logging;
using Noviq.Rtg.Infrastructure.Persistence;
using Noviq.Rtg.Infrastructure.RoleManagement;
using Noviq.Rtg.Infrastructure.UserManagement;
using Serilog;

const string FrontendCorsPolicy = "FrontendCors";

var builder = WebApplication.CreateBuilder(args);

Log.Logger = LoggingBootstrap
    .Create(
        builder.Configuration,
        "Api",
        builder.Environment.EnvironmentName)
    .CreateBootstrapLogger();

builder.Host.UseSerilog(
    (context, _, loggerConfiguration) =>
    {
        LoggingBootstrap.Configure(
            loggerConfiguration,
            context.Configuration,
            "Api",
            context.HostingEnvironment
                .EnvironmentName);
    });

try
{
    Log.Information(
        "Starting Noviq RTG API.");

    builder.Services.AddOpenApi();

    builder.Services.AddAuditRuntime();

    builder.Services.AddInfrastructure(
        builder.Configuration);

    builder.Services.AddRtgAuthentication(
        builder.Configuration);

    builder.Services.AddRtgAuthorization();

    builder.Services.AddUserManagement();

    builder.Services.AddRoleManagement();

    builder.Services.AddCors(options =>
    {
        options.AddPolicy(
            FrontendCorsPolicy,
            policy =>
            {
                policy
                    .WithOrigins(
                        "http://localhost:5173",
                        "http://localhost:5174")
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials();
            });
    });

    var app = builder.Build();

    app.Lifetime.ApplicationStarted.Register(
        () => Log.Information(
            "Noviq RTG API started."));

    app.Lifetime.ApplicationStopping.Register(
        () => Log.Information(
            "Noviq RTG API stopping."));

    app.Lifetime.ApplicationStopped.Register(
        () => Log.Information(
            "Noviq RTG API stopped."));

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
    }

    await app.Services.ApplyDatabaseStartupTasksAsync(
        app.Lifetime.ApplicationStopping);

    app.UseMiddleware<CorrelationIdMiddleware>();

    app.UseMiddleware<GlobalExceptionMiddleware>();

    app.UseMiddleware<SecurityHeadersMiddleware>();

    app.UseCors(FrontendCorsPolicy);

    app.UseAuthentication();

    app.UseMiddleware<RequestLoggingMiddleware>();

    app.UseAuthorization();

    app.MapGet(
        "/",
        () => Results.Ok(
            new
            {
                service = "Noviq RTG API",
                status = "running"
            }));

    app.MapHealthChecks(
        "/health/live",
        new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter =
                HealthResponseWriter.WriteAsync
        });

    app.MapHealthChecks(
        "/health/ready",
        new HealthCheckOptions
        {
            Predicate = registration =>
                registration.Tags.Contains("ready"),
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] =
                    StatusCodes.Status200OK,
                [HealthStatus.Degraded] =
                    StatusCodes.Status200OK,
                [HealthStatus.Unhealthy] =
                    StatusCodes.Status503ServiceUnavailable
            },
            ResponseWriter =
                HealthResponseWriter.WriteAsync
        });

    app.MapHealthChecks(
        "/health/database",
        new HealthCheckOptions
        {
            Predicate = registration =>
                registration.Tags.Contains("database"),
            ResultStatusCodes =
            {
                [HealthStatus.Healthy] =
                    StatusCodes.Status200OK,
                [HealthStatus.Degraded] =
                    StatusCodes.Status200OK,
                [HealthStatus.Unhealthy] =
                    StatusCodes.Status503ServiceUnavailable
            },
            ResponseWriter =
                HealthResponseWriter.WriteAsync
        });

    app.MapAuthenticationEndpoints();

    app.MapUserManagementEndpoints();

    app.MapUserManagementWriteEndpoints();

    app.MapRoleManagementEndpoints();

    app.MapAuditEndpoints();

    app.MapSystemEndpoints();

    await app.RunAsync();
}
catch (Exception exception)
{
    Log.Fatal(
        exception,
        "Noviq RTG API terminated unexpectedly.");

    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}

public partial class Program;