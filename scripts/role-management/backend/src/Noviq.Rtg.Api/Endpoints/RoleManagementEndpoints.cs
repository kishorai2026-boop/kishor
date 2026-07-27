using System.Security.Claims;
using Noviq.Rtg.Application.RoleManagement;
using Noviq.Rtg.Infrastructure.Authorization;

namespace Noviq.Rtg.Api.Endpoints;

public static class RoleManagementEndpoints
{
    public static IEndpointRouteBuilder MapRoleManagementEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var readGroup = endpoints
            .MapGroup("/api/roles")
            .WithTags("Roles")
            .RequireAuthorization(
                PermissionPolicy.For("roles.read"));

        readGroup.MapGet("/", GetRolesAsync);
        readGroup.MapGet("/{roleId:guid}", GetRoleAsync);

        endpoints.MapGet(
                "/api/permissions",
                GetPermissionsAsync)
            .WithTags("Permissions")
            .RequireAuthorization(
                PermissionPolicy.For("roles.read"));

        var writeGroup = endpoints
            .MapGroup("/api/roles")
            .WithTags("Roles")
            .RequireAuthorization(
                PermissionPolicy.For("roles.manage"));

        writeGroup.MapPost("/", CreateRoleAsync);
        writeGroup.MapPut("/{roleId:guid}", UpdateRoleAsync);
        writeGroup.MapPost("/{roleId:guid}/activate", ActivateRoleAsync);
        writeGroup.MapPost("/{roleId:guid}/deactivate", DeactivateRoleAsync);
        writeGroup.MapPost(
            "/{roleId:guid}/permissions",
            AssignPermissionAsync);
        writeGroup.MapDelete(
            "/{roleId:guid}/permissions/{permissionId:guid}",
            RemovePermissionAsync);

        return endpoints;
    }

    private static async Task<IResult> GetRolesAsync(
        IRoleManagementService service,
        int page = 1,
        int pageSize = 50,
        string? search = null,
        bool includeInactive = false,
        CancellationToken cancellationToken = default) =>
        Results.Ok(
            await service.GetRolesAsync(
                page,
                pageSize,
                search,
                includeInactive,
                cancellationToken));

    private static async Task<IResult> GetRoleAsync(
        Guid roleId,
        IRoleManagementService service,
        CancellationToken cancellationToken)
    {
        var role = await service.GetRoleAsync(
            roleId,
            cancellationToken);

        return role is null
            ? Results.NotFound(
                new
                {
                    errorCode = "role_not_found",
                    errorMessage =
                        "The requested role was not found."
                })
            : Results.Ok(role);
    }

    private static async Task<IResult> GetPermissionsAsync(
        IRoleManagementService service,
        string? search = null,
        CancellationToken cancellationToken = default) =>
        Results.Ok(
            await service.GetPermissionsAsync(
                search,
                cancellationToken));

    private static async Task<IResult> CreateRoleAsync(
        CreateRoleCommand command,
        IRoleManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.CreateRoleAsync(
                command,
                GetActorUserId(principal),
                cancellationToken),
            StatusCodes.Status201Created);

    private static async Task<IResult> UpdateRoleAsync(
        Guid roleId,
        UpdateRoleCommand command,
        IRoleManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.UpdateRoleAsync(
                roleId,
                command,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> ActivateRoleAsync(
        Guid roleId,
        IRoleManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.ActivateRoleAsync(
                roleId,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> DeactivateRoleAsync(
        Guid roleId,
        IRoleManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.DeactivateRoleAsync(
                roleId,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> AssignPermissionAsync(
        Guid roleId,
        SetRolePermissionCommand command,
        IRoleManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.AssignPermissionAsync(
                roleId,
                command,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> RemovePermissionAsync(
        Guid roleId,
        Guid permissionId,
        IRoleManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.RemovePermissionAsync(
                roleId,
                new SetRolePermissionCommand(permissionId),
                GetActorUserId(principal),
                cancellationToken));

    private static Guid GetActorUserId(
        ClaimsPrincipal principal)
    {
        var value =
            principal.FindFirstValue(
                ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        return Guid.TryParse(value, out var userId)
            ? userId
            : throw new InvalidOperationException(
                "Authenticated user identifier is missing.");
    }

    private static IResult ToHttpResult(
        RoleMutationResult result,
        int successStatusCode = StatusCodes.Status200OK)
    {
        if (result.Succeeded &&
            result.Role is not null)
        {
            return Results.Json(
                result.Role,
                statusCode: successStatusCode);
        }

        var statusCode = result.ErrorCode switch
        {
            "role_not_found" or
            "permission_not_found" =>
                StatusCodes.Status404NotFound,

            "duplicate_role_name" =>
                StatusCodes.Status409Conflict,

            _ =>
                StatusCodes.Status400BadRequest
        };

        return Results.Json(
            new
            {
                errorCode = result.ErrorCode,
                errorMessage = result.ErrorMessage
            },
            statusCode: statusCode);
    }
}
