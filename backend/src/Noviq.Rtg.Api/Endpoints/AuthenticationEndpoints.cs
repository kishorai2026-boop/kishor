using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Noviq.Rtg.Application.Authentication;
using Noviq.Rtg.Infrastructure.Authentication;

namespace Noviq.Rtg.Api.Endpoints;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints
            .MapGroup("/api/auth")
            .WithTags("Authentication");

        group.MapPost("/login", LoginAsync)
            .AllowAnonymous();

        group.MapGet("/me", GetCurrentUser)
            .RequireAuthorization();

        return endpoints;
    }

    private static async Task<
        Results<Ok<LoginResult>, UnauthorizedHttpResult>>
        LoginAsync(
            LoginCommand command,
            AuthenticationService authenticationService,
            CancellationToken cancellationToken)
    {
        var result = await authenticationService.LoginAsync(
            command,
            cancellationToken);

        return result.Succeeded
            ? TypedResults.Ok(result)
            : TypedResults.Unauthorized();
    }

    private static Ok<object> GetCurrentUser(
        ClaimsPrincipal principal)
    {
        return TypedResults.Ok<object>(
            new
            {
                id = principal.FindFirstValue(
                    ClaimTypes.NameIdentifier),
                userName = principal.FindFirstValue(
                    "unique_name"),
                displayName = principal.FindFirstValue(
                    ClaimTypes.Name),
                roles = principal.FindAll(ClaimTypes.Role)
                    .Select(claim => claim.Value)
                    .Distinct()
                    .OrderBy(value => value)
                    .ToArray(),
                permissions = principal.FindAll("permission")
                    .Select(claim => claim.Value)
                    .Distinct()
                    .OrderBy(value => value)
                    .ToArray()
            });
    }
}