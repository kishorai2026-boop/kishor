namespace Noviq.Rtg.Application.UserManagement;

public interface IUserManagementWriter
{
    Task<UserMutationResult> CreateUserAsync(
        CreateUserCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<UserMutationResult> UpdateUserAsync(
        Guid userId,
        UpdateUserCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<UserMutationResult> ActivateUserAsync(
        Guid userId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<UserMutationResult> DeactivateUserAsync(
        Guid userId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<UserMutationResult> UnlockUserAsync(
        Guid userId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<UserMutationResult> ResetPasswordAsync(
        Guid userId,
        ResetUserPasswordCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<UserMutationResult> AssignRoleAsync(
        Guid userId,
        SetUserRoleCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<UserMutationResult> RemoveRoleAsync(
        Guid userId,
        SetUserRoleCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
