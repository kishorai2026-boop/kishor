using Microsoft.EntityFrameworkCore;
using Noviq.Rtg.Application.Authentication;
using Noviq.Rtg.Application.UserManagement;
using Noviq.Rtg.Domain.Users;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Infrastructure.UserManagement;

public sealed class UserManagementWriter : IUserManagementWriter
{
    private const string AdministratorRoleName = "administrator";

    private readonly RtgDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IUserManagementService _reader;

    public UserManagementWriter(
        RtgDbContext dbContext,
        IPasswordHasher passwordHasher,
        IUserManagementService reader)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _reader = reader;
    }

    public async Task<UserMutationResult> CreateUserAsync(
        CreateUserCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var normalizedUserName = command.UserName.Trim().ToUpperInvariant();

        if (await _dbContext.Users.AnyAsync(
                user =>
                    user.NormalizedUserName == normalizedUserName &&
                    !user.IsDeleted,
                cancellationToken))
        {
            return UserMutationResult.Failure(
                "duplicate_user_name",
                "A user with this username already exists.");
        }

        var normalizedEmail = string.IsNullOrWhiteSpace(command.Email)
            ? null
            : command.Email.Trim().ToLowerInvariant();

        if (normalizedEmail is not null &&
            await _dbContext.Users.AnyAsync(
                user =>
                    user.Email == normalizedEmail &&
                    !user.IsDeleted,
                cancellationToken))
        {
            return UserMutationResult.Failure(
                "duplicate_email",
                "A user with this email address already exists.");
        }

        var roleIds = command.RoleIds?
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray() ?? [];

        var roles = await _dbContext.Roles
            .Where(role =>
                roleIds.Contains(role.Id) &&
                role.IsActive &&
                !role.IsDeleted)
            .ToListAsync(cancellationToken);

        if (roles.Count != roleIds.Length)
        {
            return UserMutationResult.Failure(
                "invalid_role",
                "One or more requested roles were not found or are inactive.");
        }

        var user = new User(
            command.UserName,
            command.DisplayName,
            _passwordHasher.HashPassword(command.Password),
            command.Email);

        var now = DateTimeOffset.UtcNow;

        foreach (var role in roles)
        {
            user.AssignRole(role.Id, now, actorUserId);
        }

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetSuccessAsync(user.Id, cancellationToken);
    }

    public async Task<UserMutationResult> UpdateUserAsync(
        Guid userId,
        UpdateUserCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await FindUserAsync(userId, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        var normalizedEmail = string.IsNullOrWhiteSpace(command.Email)
            ? null
            : command.Email.Trim().ToLowerInvariant();

        if (normalizedEmail is not null &&
            await _dbContext.Users.AnyAsync(
                entity =>
                    entity.Id != userId &&
                    entity.Email == normalizedEmail &&
                    !entity.IsDeleted,
                cancellationToken))
        {
            return UserMutationResult.Failure(
                "duplicate_email",
                "A user with this email address already exists.");
        }

        user.UpdateProfile(command.DisplayName, command.Email);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetSuccessAsync(userId, cancellationToken);
    }

    public async Task<UserMutationResult> ActivateUserAsync(
        Guid userId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(userId, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        user.Activate();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetSuccessAsync(userId, cancellationToken);
    }

    public async Task<UserMutationResult> DeactivateUserAsync(
        Guid userId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        if (userId == actorUserId)
        {
            return UserMutationResult.Failure(
                "self_deactivation_not_allowed",
                "You cannot deactivate your own account.");
        }

        var user = await FindUserWithRolesAsync(userId, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        if (await IsLastActiveAdministratorAsync(user, cancellationToken))
        {
            return UserMutationResult.Failure(
                "last_administrator",
                "The last active administrator cannot be deactivated.");
        }

        user.Deactivate();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetSuccessAsync(userId, cancellationToken);
    }

    public async Task<UserMutationResult> UnlockUserAsync(
        Guid userId,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        var user = await FindUserAsync(userId, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        user.Unlock();
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetSuccessAsync(userId, cancellationToken);
    }

    public async Task<UserMutationResult> ResetPasswordAsync(
        Guid userId,
        ResetUserPasswordCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await FindUserAsync(userId, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        user.SetPasswordHash(
            _passwordHasher.HashPassword(command.Password),
            command.MustChangePassword);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetSuccessAsync(userId, cancellationToken);
    }

    public async Task<UserMutationResult> AssignRoleAsync(
        Guid userId,
        SetUserRoleCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await FindUserWithRolesAsync(userId, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        var role = await _dbContext.Roles.SingleOrDefaultAsync(
            entity =>
                entity.Id == command.RoleId &&
                entity.IsActive &&
                !entity.IsDeleted,
            cancellationToken);

        if (role is null)
        {
            return UserMutationResult.Failure(
                "role_not_found",
                "The requested role was not found or is inactive.");
        }

        user.AssignRole(role.Id, DateTimeOffset.UtcNow, actorUserId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetSuccessAsync(userId, cancellationToken);
    }

    public async Task<UserMutationResult> RemoveRoleAsync(
        Guid userId,
        SetUserRoleCommand command,
        Guid actorUserId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var user = await FindUserWithRolesAsync(userId, cancellationToken);
        if (user is null)
        {
            return UserNotFound();
        }

        var isAdministratorRole = await _dbContext.Roles
            .AsNoTracking()
            .AnyAsync(
                role =>
                    role.Id == command.RoleId &&
                    role.Name == AdministratorRoleName,
                cancellationToken);

        if (isAdministratorRole &&
            await IsLastActiveAdministratorAsync(user, cancellationToken))
        {
            return UserMutationResult.Failure(
                "last_administrator",
                "The administrator role cannot be removed from the last active administrator.");
        }

        user.RemoveRole(command.RoleId);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return await GetSuccessAsync(userId, cancellationToken);
    }

    private Task<User?> FindUserAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        _dbContext.Users.SingleOrDefaultAsync(
            user => user.Id == userId && !user.IsDeleted,
            cancellationToken);

    private Task<User?> FindUserWithRolesAsync(
        Guid userId,
        CancellationToken cancellationToken) =>
        _dbContext.Users
            .Include(user => user.UserRoles)
            .SingleOrDefaultAsync(
                user => user.Id == userId && !user.IsDeleted,
                cancellationToken);

    private async Task<bool> IsLastActiveAdministratorAsync(
        User user,
        CancellationToken cancellationToken)
    {
        var administratorRoleId = await _dbContext.Roles
            .Where(role =>
                role.Name == AdministratorRoleName &&
                !role.IsDeleted)
            .Select(role => role.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (administratorRoleId == Guid.Empty ||
            !user.HasRole(administratorRoleId))
        {
            return false;
        }

        var count = await (
            from candidate in _dbContext.Users
            join userRole in _dbContext.UserRoles
                on candidate.Id equals userRole.UserId
            where
                userRole.RoleId == administratorRoleId &&
                candidate.IsActive &&
                !candidate.IsDeleted
            select candidate.Id)
            .Distinct()
            .CountAsync(cancellationToken);

        return count <= 1;
    }

    private async Task<UserMutationResult> GetSuccessAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var user = await _reader.GetUserAsync(userId, cancellationToken);

        return user is null
            ? UserNotFound()
            : UserMutationResult.Success(user);
    }

    private static UserMutationResult UserNotFound() =>
        UserMutationResult.Failure(
            "user_not_found",
            "The requested user was not found.");
}
