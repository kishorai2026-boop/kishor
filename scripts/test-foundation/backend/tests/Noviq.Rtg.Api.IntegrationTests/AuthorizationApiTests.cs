using System.Net;

namespace Noviq.Rtg.Api.IntegrationTests;

public sealed class AuthorizationApiTests
    : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AuthorizationApiTests(
        TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/api/users")]
    [InlineData("/api/roles")]
    [InlineData("/api/permissions")]
    [InlineData("/api/audit-events")]
    public async Task ProtectedEndpoint_WithoutToken_ReturnsUnauthorized(
        string path)
    {
        using var client =
            _factory.CreateClient();

        using var response =
            await client.GetAsync(path);

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            response.StatusCode);
    }

    [Fact]
    public async Task UsersRead_WithoutPermission_ReturnsForbidden()
    {
        using var client =
            _factory.CreateAuthenticatedClient();

        using var response =
            await client.GetAsync("/api/users");

        Assert.Equal(
            HttpStatusCode.Forbidden,
            response.StatusCode);
    }

    [Fact]
    public async Task UsersRead_WithPermission_ReturnsOk()
    {
        using var client =
            _factory.CreateAuthenticatedClient(
                "users.read");

        using var response =
            await client.GetAsync("/api/users");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }

    [Fact]
    public async Task RolesRead_WithPermission_ReturnsOk()
    {
        using var client =
            _factory.CreateAuthenticatedClient(
                "roles.read");

        using var response =
            await client.GetAsync("/api/roles");

        Assert.Equal(
            HttpStatusCode.OK,
            response.StatusCode);
    }
}
