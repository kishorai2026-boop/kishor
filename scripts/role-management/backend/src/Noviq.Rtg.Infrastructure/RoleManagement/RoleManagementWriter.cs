using Microsoft.EntityFrameworkCore;
using Noviq.Rtg.Application.RoleManagement;
using Noviq.Rtg.Domain.Users;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Infrastructure.RoleManagement;

public sealed class RoleManagementWriter
    : IRoleManagementWriter
{
    private readonly RtgDbContext _dbContext;
    private readonly IRoleManagementService _reader;

    public RoleManagementWriter(
        RtgDbContext dbContext,
        IRoleManagementService reader)
    {
        _dbContext = dbContext;
        _reader = reader;
    }

    public async Task<RoleMutationResult> CreateRoleAsync(
        CreateRoleCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var normalizedName =
            command.Name.Trim().ToLowerInvariant();

        if (await _dbContext.Roles.AnyAsync(
                role =>
                    role.Name == normalizedName &&
                    !role.IsDeleted,
                cancellationToken))
        {
            return RoleMutationResult.Failure(
                "duplicate_role_name",
                "A role with this name already exists.");
        }

        var permissionIds =
            command.PermissionIds?
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToArray()
            ?? [];

        var permissions = await _dbContext.Permissions
            .Where(permission =>
                permissionIds.Contains(permission.Id))
            .ToListAsync(cancellationToken);

        if (permissions.Count != permissionIds.Length)
        {
            return RoleMutationResult.Failure(
                "invalid_permission",
                "One or more requested permissions were not found.");
        }

        var role = new Role(
            command.Name,
            command.DisplayName,
            command.Description);

        var now = DateTimeOffset.UtcNow;

        foreach (var permission in permissions)
        {
            role.AddPermission(
                permission.Id,
                now,
                actorUserId);
        }

        _dbContext.Roles.Add(role);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return await GetSuccessAsync(
            role.Id,
            cancellationToken);
    }

    public async Task<RoleMutationResult> UpdateRoleAsync(
        Guid roleId,
        UpdateRoleCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var role = await FindRoleAsync(
            roleId,
            cancellationToken);

        if (role is null)
        {
            return RoleNotFound();
        }

        role.UpdateDetails(
            command.DisplayName,
            command.Description);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return await GetSuccessAsync(
            roleId,
            cancellationToken);
    }

    public async Task<RoleMutationResult> ActivateRoleAsync(
        Guid roleId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var role = await FindRoleAsync(
            roleId,
            cancellationToken);

        if (role is null)
        {
            return RoleNotFound();
        }

        role.Activate();

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return await GetSuccessAsync(
            roleId,
            cancellationToken);
    }

    public async Task<RoleMutationResult> DeactivateRoleAsync(
        Guid roleId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var role = await FindRoleAsync(
            roleId,
            cancellationToken);

        if (role is null)
        {
            return RoleNotFound();
        }

        if (role.IsSystemRole)
        {
            return RoleMutationResult.Failure(
                "system_role",
                "A system role cannot be deactivated.");
        }

        role.Deactivate();

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return await GetSuccessAsync(
            roleId,
            cancellationToken);
    }

    public async Task<RoleMutationResult> AssignPermissionAsync(
        Guid roleId,
        SetRolePermissionCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var role = await FindRoleWithPermissionsAsync(
            roleId,
            cancellationToken);

        if (role is null)
        {
            return RoleNotFound();
        }

        var permissionExists =
            await _dbContext.Permissions.AnyAsync(
                permission =>
                    permission.Id == command.PermissionId,
                cancellationToken);

        if (!permissionExists)
        {
            return RoleMutationResult.Failure(
                "permission_not_found",
                "The requested permission was not found.");
        }

        role.AddPermission(
            command.PermissionId,
            DateTimeOffset.UtcNow,
            actorUserId);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return await GetSuccessAsync(
            roleId,
            cancellationToken);
    }

    public async Task<RoleMutationResult> RemovePermissionAsync(
        Guid roleId,
        SetRolePermissionCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var role = await FindRoleWithPermissionsAsync(
            roleId,
            cancellationToken);

        if (role is null)
        {
            return RoleNotFound();
        }

        if (role.IsSystemRole)
        {
            return RoleMutationResult.Failure(
                "system_role",
                "Permissions cannot be removed from a system role.");
        }

        role.RemovePermission(
            command.PermissionId);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return await GetSuccessAsync(
            roleId,
            cancellationToken);
    }

    private Task<Role?> FindRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken) =>
        _dbContext.Roles.SingleOrDefaultAsync(
            role =>
                role.Id == roleId &&
                !role.IsDeleted,
            cancellationToken);

    private Task<Role?> FindRoleWithPermissionsAsync(
        Guid roleId,
        CancellationToken cancellationToken) =>
        _dbContext.Roles
            .Include(role => role.RolePermissions)
            .SingleOrDefaultAsync(
                role =>
                    role.Id == roleId &&
                    !role.IsDeleted,
                cancellationToken);

    private async Task<RoleMutationResult> GetSuccessAsync(
        Guid roleId,
        CancellationToken cancellationToken)
    {
        var role = await _reader.GetRoleAsync(
            roleId,
            cancellationToken);

        return role is null
            ? RoleNotFound()
            : RoleMutationResult.Success(role);
    }

    private static RoleMutationResult RoleNotFound() =>
        RoleMutationResult.Failure(
            "role_not_found",
            "The requested role was not found.");
}
