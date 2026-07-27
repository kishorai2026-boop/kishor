using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Noviq.Rtg.Application.Authentication;
using Noviq.Rtg.Domain.Users;
using Noviq.Rtg.Infrastructure.Authentication;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Api.IntegrationTests;

public sealed class TestWebApplicationFactory
    : WebApplicationFactory<Program>,
      IAsyncLifetime
{
    private const string AdminPassword =
        "Noviq-Test-Admin-Password-2026!";

    private const string SigningKey =
        "noviq-test-signing-key-2026-at-least-32-bytes";

    private readonly string _databaseName =
        $"NoviqRtgTests_{Guid.NewGuid():N}";

    public string ConnectionString
    {
        get
        {
            var configured =
                Environment.GetEnvironmentVariable(
                    "NOVIQ_TEST_SQLSERVER");

            var server = string.IsNullOrWhiteSpace(configured)
                ? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True"
                : configured.Trim().TrimEnd(';');

            return $"{server};Database={_databaseName}";
        }
    }

    public TestWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__RtgDatabase",
            ConnectionString);

        Environment.SetEnvironmentVariable(
            "Database__ApplyMigrationsOnStartup",
            "false");

        Environment.SetEnvironmentVariable(
            "Database__CommandTimeoutSeconds",
            "30");

        Environment.SetEnvironmentVariable(
            "Database__MaxRetryCount",
            "0");

        Environment.SetEnvironmentVariable(
            "Database__MaxRetryDelaySeconds",
            "1");

        Environment.SetEnvironmentVariable(
            "Jwt__Issuer",
            "Noviq.Rtg.Tests");

        Environment.SetEnvironmentVariable(
            "Jwt__Audience",
            "Noviq.Rtg.Tests.Client");

        Environment.SetEnvironmentVariable(
            "Jwt__SigningKey",
            SigningKey);

        Environment.SetEnvironmentVariable(
            "Jwt__AccessTokenMinutes",
            "10");

        Environment.SetEnvironmentVariable(
            "Jwt__ClockSkewSeconds",
            "0");

        Environment.SetEnvironmentVariable(
            "SecuritySeed__Enabled",
            "false");
    }
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration(
            (_, configurationBuilder) =>
            {
                configurationBuilder.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:RtgDatabase"] =
                            ConnectionString,
                        ["Database:ApplyMigrationsOnStartup"] =
                            "false",
                        ["Database:CommandTimeoutSeconds"] =
                            "30",
                        ["Database:MaxRetryCount"] =
                            "0",
                        ["Database:MaxRetryDelaySeconds"] =
                            "1",
                        ["Jwt:Issuer"] =
                            "Noviq.Rtg.Tests",
                        ["Jwt:Audience"] =
                            "Noviq.Rtg.Tests.Client",
                        ["Jwt:SigningKey"] =
                            SigningKey,
                        ["Jwt:AccessTokenMinutes"] =
                            "10",
                        ["Jwt:ClockSkewSeconds"] =
                            "0",
                        ["SecuritySeed:Enabled"] =
                            "false"
                    });
            });

        builder.ConfigureServices(
            services =>
            {
                services.RemoveAll<
                    DbContextOptions<RtgDbContext>>();

                services.RemoveAll<RtgDbContext>();

                services.AddDbContext<RtgDbContext>(
                    (serviceProvider, options) =>
                    {
                        options.AddInterceptors(
                            serviceProvider
                                .GetRequiredService<
                                    Noviq.Rtg.Infrastructure.Persistence.Interceptors.AuditableEntityInterceptor>());

                        options.UseSqlServer(
                            ConnectionString);
                    });
            });
    }

    public async Task InitializeAsync()
    {
        using var scope =
            Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<RtgDbContext>();

        await dbContext.Database.EnsureDeletedAsync();
        await dbContext.Database.EnsureCreatedAsync();

        await SeedAsync(
            scope.ServiceProvider,
            dbContext);
    }

    public new async Task DisposeAsync()
    {
        using var scope =
            Services.CreateScope();

        var dbContext = scope.ServiceProvider
            .GetRequiredService<RtgDbContext>();

        await dbContext.Database.EnsureDeletedAsync();

        await base.DisposeAsync();
    }

    public HttpClient CreateAuthenticatedClient(
        params string[] permissions)
    {
        var client = CreateClient();

        using var scope =
            Services.CreateScope();

        var tokenService = scope.ServiceProvider
            .GetRequiredService<ITokenService>();

        var currentUser = new CurrentUser(
            Guid.NewGuid(),
            "test-user",
            "Test User",
            "test-user@noviq.local",
            ["test-role"],
            permissions);

        var token =
            tokenService.CreateAccessToken(
                currentUser);

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                token.AccessToken);

        return client;
    }

    private static async Task SeedAsync(
        IServiceProvider services,
        RtgDbContext dbContext)
    {
        var passwordHasher = services
            .GetRequiredService<IPasswordHasher>();

        var permissions = new[]
        {
            "users.read",
            "users.manage",
            "roles.read",
            "roles.manage",
            "audit.read"
        }
        .Select(
            name => new Permission(
                name,
                name,
                $"Test permission for {name}."))
        .ToArray();

        dbContext.Permissions.AddRange(
            permissions);

        var administrator = new Role(
            "administrator",
            "Administrator",
            isSystemRole: true);

        dbContext.Roles.Add(administrator);

        var admin = new User(
            "admin",
            "System Administrator",
            passwordHasher.HashPassword(
                AdminPassword),
            "admin@noviq.test");

        dbContext.Users.Add(admin);

        await dbContext.SaveChangesAsync();

        dbContext.RolePermissions.AddRange(
            permissions.Select(
                permission => new RolePermission(
                    administrator.Id,
                    permission.Id,
                    DateTimeOffset.UtcNow,
                    admin.Id)));

        dbContext.UserRoles.Add(
            new UserRole(
                admin.Id,
                administrator.Id,
                DateTimeOffset.UtcNow,
                admin.Id));

        await dbContext.SaveChangesAsync();
    }

    public static object ValidAdminLogin =>
        new
        {
            userName = "admin",
            password = AdminPassword
        };
}
