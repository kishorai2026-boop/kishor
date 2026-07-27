using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Noviq.Rtg.Api.Endpoints;
using Noviq.Rtg.Api.Middleware;
using Noviq.Rtg.Infrastructure;
using Noviq.Rtg.Infrastructure.Authentication;
using Noviq.Rtg.Infrastructure.Audit;
using Noviq.Rtg.Infrastructure.Authorization;
using Noviq.Rtg.Infrastructure.Persistence;
using Noviq.Rtg.Infrastructure.RoleManagement;
using Noviq.Rtg.Infrastructure.UserManagement;



var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddAuditRuntime();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddRtgAuthentication(builder.Configuration);
builder.Services.AddRtgAuthorization();
builder.Services.AddUserManagement();
builder.Services.AddRoleManagement();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

await app.Services.ApplyDatabaseStartupTasksAsync(
    app.Lifetime.ApplicationStopping);

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseAuthentication();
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

app.MapAuthenticationEndpoints();
app.MapUserManagementEndpoints();
app.MapUserManagementWriteEndpoints();
app.MapRoleManagementEndpoints();
app.MapAuditEndpoints();

app.Run();

public partial class Program;
