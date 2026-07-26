using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Noviq.Rtg.Infrastructure;
using Noviq.Rtg.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddInfrastructure(
    builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.ApplyDatabaseStartupTasksAsync(
    app.Lifetime.ApplicationStopping);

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
        Predicate = _ => false
    });

app.MapHealthChecks(
    "/health/ready",
    new HealthCheckOptions
    {
        Predicate = registration =>
            registration.Tags.Contains("ready")
    });

app.MapHealthChecks(
    "/health/database",
    new HealthCheckOptions
    {
        Predicate = registration =>
            registration.Tags.Contains("database")
    });

app.Run();