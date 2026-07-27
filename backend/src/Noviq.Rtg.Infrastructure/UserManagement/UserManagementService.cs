using Microsoft.EntityFrameworkCore;
using Noviq.Rtg.Application.UserManagement;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Infrastructure.UserManagement;

public sealed class UserManagementService
    : IUserManagementService
{
    private const int MaximumPageSize = 200;

    private readonly RtgDbContext _dbContext;

    public UserManagementService(
        RtgDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<PagedResult<UserListItem>> GetUsersAsync(
        int page,
        int pageSize,
        string? search,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, MaximumPageSize);

        var query = _dbContext.Users
            .AsNoTracking()
            .Where(user => !user.IsDeleted);

        if (!includeInactive)
        {
            query = query.Where(user => user.IsActive);
        }

        var normalizedSearch = search?.Trim();

        if (!string.IsNullOrWhiteSpace(normalizedSearch))
        {
            query = query.Where(
                user =>
                    user.UserName.Contains(normalizedSearch) ||
                    user.DisplayName.Contains(normalizedSearch) ||
                    (user.Email != null &&
                     user.Email.Contains(normalizedSearch)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var users = await query
            .OrderBy(user => user.UserName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(
                user => new
                {
                    user.Id,
                    user.UserName,
                    user.DisplayName,
                    user.Email,
                    user.IsActive,
                    user.LockedUntilUtc,
                    user.LastLoginAtUtc,
                    user.CreatedAtUtc
                })
            .ToListAsync(cancellationToken);

        var userIds = users.Select(user => user.Id).ToArray();

        var roleRows =
            await (
                from userRole in _dbContext.UserRoles.AsNoTracking()
                join role in _dbContext.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                where userIds.Contains(userRole.UserId)
                select new
                {
                    userRole.UserId,
                    role.Name
                })
            .ToListAsync(cancellationToken);

        var rolesByUserId = roleRows
            .GroupBy(row => row.UserId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group
                    .Select(row => row.Name)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray());

        var now = DateTimeOffset.UtcNow;

        var items = users
            .Select(
                user => new UserListItem(
                    user.Id,
                    user.UserName,
                    user.DisplayName,
                    user.Email,
                    user.IsActive,
                    user.LockedUntilUtc is not null &&
                    user.LockedUntilUtc > now,
                    user.LockedUntilUtc,
                    user.LastLoginAtUtc,
                    user.CreatedAtUtc,
                    rolesByUserId.GetValueOrDefault(
                        user.Id,
                        Array.Empty<string>())))
            .ToArray();

        return new PagedResult<UserListItem>(
            items,
            page,
            pageSize,
            totalCount);
    }

    public async Task<UserDetails?> GetUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users
            .AsNoTracking()
            .Where(entity => entity.Id == userId)
            .Select(
                entity => new
                {
                    entity.Id,
                    entity.UserName,
                    entity.DisplayName,
                    entity.Email,
                    entity.IsActive,
                    entity.IsDeleted,
                    entity.MustChangePassword,
                    entity.FailedLoginCount,
                    entity.LockedUntilUtc,
                    entity.LastLoginAtUtc,
                    entity.CreatedAtUtc,
                    entity.UpdatedAtUtc
                })
            .SingleOrDefaultAsync(cancellationToken);

        if (user is null)
        {
            return null;
        }

        var roles =
            await (
                from userRole in _dbContext.UserRoles.AsNoTracking()
                join role in _dbContext.Roles.AsNoTracking()
                    on userRole.RoleId equals role.Id
                where userRole.UserId == userId
                orderby role.Name
                select role.Name)
            .Distinct()
            .ToArrayAsync(cancellationToken);

        return new UserDetails(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            user.IsActive,
            user.IsDeleted,
            user.MustChangePassword,
            user.FailedLoginCount,
            user.LockedUntilUtc,
            user.LastLoginAtUtc,
            user.CreatedAtUtc,
            user.UpdatedAtUtc,
            roles);
    }
}
