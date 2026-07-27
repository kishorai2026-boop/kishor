namespace Noviq.Rtg.Application.UserManagement;

public interface IUserManagementService
{
    Task<PagedResult<UserListItem>> GetUsersAsync(
        int page,
        int pageSize,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default);

    Task<UserDetails?> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);
}
