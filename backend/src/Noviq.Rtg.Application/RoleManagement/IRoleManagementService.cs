namespace Noviq.Rtg.Application.RoleManagement;

public interface IRoleManagementService
{
    Task<PagedResult<RoleListItem>> GetRolesAsync(
        int page,
        int pageSize,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<RoleDetails?> GetRoleAsync(
        Guid roleId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PermissionListItem>> GetPermissionsAsync(
        string? search,
        CancellationToken cancellationToken = default);
}
