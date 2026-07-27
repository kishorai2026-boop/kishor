using Microsoft.EntityFrameworkCore;
using Noviq.Rtg.Application.RoleManagement;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Infrastructure.RoleManagement;

public sealed class RoleManagementService
    : IRoleManagementService
{
    private const int MaximumPageSize = 200;

    private readonly RtgDbContext _dbContext;

    public RoleManagementService(
        RtgDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<RoleListItem>> GetRolesAsync(
        int page,
        int pageSize,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(
            pageSize,
            1,
            MaximumPageSize);

        var query = _dbContext.Roles
            .AsNoTracking()
            .Where(role => !role.IsDeleted);

        if (!includeInactive)
        {
            query = query.Where(role => role.IsActive);
        }

        var normalizedSearch = search?.Trim();

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(
                role =>
                    role.Name.Contains(normalizedSearch) ||
                    role.DisplayName.Contains(normalizedSearch) ||
                    (role.Description != null &&
                     role.Description.Contains(normalizedSearch)));
        }

        var totalCount =
            await query.CountAsync(
                cancellationToken);

        var items = await query
            .OrderBy(role => role.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(
                role => new RoleListItem(
                    role.Id,
                    role.Name,
                    role.DisplayName,
                    role.Description,
                    role.IsSystemRole,
                    role.IsActive,
                    role.CreatedAtUtc,
                    role.UpdatedAtUtc,
                    _dbContext.RolePermissions.Count(
                        item => item.RoleId == role.Id)))
            .ToListAsync(
                cancellationToken);

        return new PagedResult<RoleListItem>(
            items,
            page,
            pageSize,
            totalCount);
    }

    public async Task<RoleDetails?> GetRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken = default)
    {
        var role = await _dbContext.Roles
            .AsNoTracking()
            .Where(entity =>
                entity.Id == roleId &&
                !entity.IsDeleted)
            .Select(
                entity => new
                {
                    entity.Id,
                    entity.Name,
                    entity.DisplayName,
                    entity.Description,
                    entity.IsSystemRole,
                    entity.IsActive,
                    entity.CreatedAtUtc,
                    entity.UpdatedAtUtc
                })
            .SingleOrDefaultAsync(
                cancellationToken);

        if (role is null)
        {
            return null;
        }

        var permissions =
            await (
                from rolePermission in
                    _dbContext.RolePermissions.AsNoTracking()
                join permission in
                    _dbContext.Permissions.AsNoTracking()
                    on rolePermission.PermissionId
                    equals permission.Id
                where rolePermission.RoleId == roleId
                orderby permission.Name
                select new PermissionListItem(
                    permission.Id,
                    permission.Name,
                    permission.DisplayName,
                    permission.Description))
            .ToListAsync(
                cancellationToken);

        return new RoleDetails(
            role.Id,
            role.Name,
            role.DisplayName,
            role.Description,
            role.IsSystemRole,
            role.IsActive,
            role.CreatedAtUtc,
            role.UpdatedAtUtc,
            permissions);
    }

    public async Task<IReadOnlyList<PermissionListItem>> GetPermissionsAsync(
        string? search,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.Permissions
            .AsNoTracking();

        var normalizedSearch = search?.Trim();

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(
                permission =>
                    permission.Name.Contains(normalizedSearch) ||
                    permission.DisplayName.Contains(normalizedSearch) ||
                    (permission.Description != null &&
                     permission.Description.Contains(normalizedSearch)));
        }

        return await query
            .OrderBy(permission => permission.Name)
            .Select(
                permission => new PermissionListItem(
                    permission.Id,
                    permission.Name,
                    permission.DisplayName,
                    permission.Description))
            .ToListAsync(
                cancellationToken);
    }
}
