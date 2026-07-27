namespace Noviq.Rtg.Application.RoleManagement;

public interface IRoleManagementWriter
{
    Task<RoleMutationResult> CreateRoleAsync(
        CreateRoleCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<RoleMutationResult> UpdateRoleAsync(
        Guid roleId,
        UpdateRoleCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<RoleMutationResult> ActivateRoleAsync(
        Guid roleId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<RoleMutationResult> DeactivateRoleAsync(
        Guid roleId,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<RoleMutationResult> AssignPermissionAsync(
        Guid roleId,
        SetRolePermissionCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);

    Task<RoleMutationResult> RemovePermissionAsync(
        Guid roleId,
        SetRolePermissionCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default);
}
