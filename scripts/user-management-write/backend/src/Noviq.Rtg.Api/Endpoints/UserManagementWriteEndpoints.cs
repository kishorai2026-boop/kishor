using System.Security.Claims;
using Noviq.Rtg.Application.UserManagement;
using Noviq.Rtg.Infrastructure.Authorization;

namespace Noviq.Rtg.Api.Endpoints;

public static class UserManagementWriteEndpoints
{
    public static IEndpointRouteBuilder MapUserManagementWriteEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var group = endpoints
            .MapGroup("/api/users")
            .WithTags("Users")
            .RequireAuthorization(
                PermissionPolicy.For("users.manage"));

        group.MapPost("/", CreateUserAsync);
        group.MapPut("/{userId:guid}", UpdateUserAsync);
        group.MapPost("/{userId:guid}/activate", ActivateUserAsync);
        group.MapPost("/{userId:guid}/deactivate", DeactivateUserAsync);
        group.MapPost("/{userId:guid}/unlock", UnlockUserAsync);
        group.MapPost("/{userId:guid}/reset-password", ResetPasswordAsync);
        group.MapPost("/{userId:guid}/roles", AssignRoleAsync);
        group.MapDelete(
            "/{userId:guid}/roles/{roleId:guid}",
            RemoveRoleAsync);

        return endpoints;
    }

    private static async Task<IResult> CreateUserAsync(
        CreateUserCommand command,
        IUserManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var result = await writer.CreateUserAsync(
            command,
            GetActorUserId(principal),
            cancellationToken);

        return ToHttpResult(
            result,
            StatusCodes.Status201Created);
    }

    private static async Task<IResult> UpdateUserAsync(
        Guid userId,
        UpdateUserCommand command,
        IUserManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.UpdateUserAsync(
                userId,
                command,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> ActivateUserAsync(
        Guid userId,
        IUserManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.ActivateUserAsync(
                userId,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> DeactivateUserAsync(
        Guid userId,
        IUserManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.DeactivateUserAsync(
                userId,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> UnlockUserAsync(
        Guid userId,
        IUserManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.UnlockUserAsync(
                userId,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> ResetPasswordAsync(
        Guid userId,
        ResetUserPasswordCommand command,
        IUserManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.ResetPasswordAsync(
                userId,
                command,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> AssignRoleAsync(
        Guid userId,
        SetUserRoleCommand command,
        IUserManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.AssignRoleAsync(
                userId,
                command,
                GetActorUserId(principal),
                cancellationToken));

    private static async Task<IResult> RemoveRoleAsync(
        Guid userId,
        Guid roleId,
        IUserManagementWriter writer,
        ClaimsPrincipal principal,
        CancellationToken cancellationToken) =>
        ToHttpResult(
            await writer.RemoveRoleAsync(
                userId,
                new SetUserRoleCommand(roleId),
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
        UserMutationResult result,
        int successStatusCode = StatusCodes.Status200OK)
    {
        if (result.Succeeded &&
            result.User is not null)
        {
            return Results.Json(
                result.User,
                statusCode: successStatusCode);
        }

        var statusCode = result.ErrorCode switch
        {
            "user_not_found" or "role_not_found" =>
                StatusCodes.Status404NotFound,

            "duplicate_user_name" or "duplicate_email" =>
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
