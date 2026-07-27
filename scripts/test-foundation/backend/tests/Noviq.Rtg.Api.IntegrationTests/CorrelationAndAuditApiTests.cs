using System.Net;

namespace Noviq.Rtg.Api.IntegrationTests;

public sealed class CorrelationAndAuditApiTests
    : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public CorrelationAndAuditApiTests(
        TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CustomCorrelationId_IsPreserved()
    {
        using var client =
            _factory.CreateAuthenticatedClient(
                "users.read");

        using var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                "/api/users");

        request.Headers.Add(
            "X-Correlation-ID",
            "integration-test-correlation");

        using var response =
            await client.SendAsync(request);

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);

        Assert.True(
            response.Headers.TryGetValues(
                "X-Correlation-ID",
                out var values));

        Assert.Contains(
            "integration-test-correlation",
            values);
    }

    [Fact]
    public async Task AuditRead_WithPermission_ReturnsOk()
    {
        using var client =
            _factory.CreateAuthenticatedClient(
                "audit.read");

        using var response =
            await client.GetAsync(
                "/api/audit-events");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }
}
