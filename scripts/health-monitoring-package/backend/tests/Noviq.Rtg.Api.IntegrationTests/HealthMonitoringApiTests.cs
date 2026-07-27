using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Noviq.Rtg.Api.IntegrationTests;

public sealed class HealthMonitoringApiTests(
    TestWebApplicationFactory factory)
    : IClassFixture<TestWebApplicationFactory>
{
    [Fact]
    public async Task Live_health_returns_healthy()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/health/live");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        using var document =
            JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

        Assert.Equal(
            "Healthy",
            document.RootElement
                .GetProperty("status")
                .GetString());
    }

    [Fact]
    public async Task Ready_health_checks_database_and_storage()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/health/ready");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        using var document =
            JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

        var checkNames = document.RootElement
            .GetProperty("checks")
            .EnumerateArray()
            .Select(
                check => check
                    .GetProperty("name")
                    .GetString())
            .ToArray();

        Assert.Contains(
            "rtg-database",
            checkNames);

        Assert.Contains(
            "log-directory",
            checkNames);
    }

    [Fact]
    public async Task Database_health_returns_healthy()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/health/database");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task System_info_returns_runtime_metadata()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/api/system/info");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        var payload =
            await response.Content.ReadFromJsonAsync<
                SystemInfoResponse>();

        Assert.NotNull(payload);
        Assert.False(
            string.IsNullOrWhiteSpace(
                payload.Version));
        Assert.Equal(
            "Testing",
            payload.Environment);
        Assert.False(
            string.IsNullOrWhiteSpace(
                payload.Framework));
    }

    [Fact]
    public async Task Diagnostics_requires_authentication()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(
            "/api/system/diagnostics");

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    private sealed record SystemInfoResponse(
        string Application,
        string Version,
        string Environment,
        string Framework,
        string OperatingSystem,
        string ProcessArchitecture,
        DateTimeOffset StartedAtUtc);
}
