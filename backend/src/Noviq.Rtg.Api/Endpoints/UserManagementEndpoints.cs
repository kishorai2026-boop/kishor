using Noviq.Rtg.Application.UserManagement;
using Noviq.Rtg.Infrastructure.Authorization;

namespace Noviq.Rtg.Api.Endpoints;

public static class UserManagementEndpoints
{
    public static IEndpointRouteBuilder MapUserManagementEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints
            .MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization(
                PermissionPolicy.For("users.read"));

        group.MapGet("/", GetUsersAsync)
            .WithName("GetUsers");

        group.MapGet("/{userId:guid}", GetUserAsync)
            .WithName("GetUser");

        return endpoints;
    }

    private static async Task<IResult> GetUsersAsync(
        IUserManagementService service,
        int page = 1,
        int pageSize = 50,
        string? search = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var result = await service.GetUsersAsync(
            page,
            pageSize,
            search,
            includeInactive,
            cancellationToken);

        return Results.Ok(result);
    }

    private static async Task<IResult> GetUserAsync(
        Guid userId,
        IUserManagementService service,
        CancellationToken cancellationToken)
    {
        var user = await service.GetUserAsync(
            userId,
            cancellationToken);

        return user is null
            ? Results.NotFound(
                new
                {
                    errorCode = "user_not_found",
                    errorMessage = "The requested user was not found."
                })
            : Results.Ok(user);
    }
}
