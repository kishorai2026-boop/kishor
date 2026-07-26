using Microsoft.EntityFrameworkCore;
using Noviq.Rtg.Application.Authentication;
using Noviq.Rtg.Infrastructure.Persistence;

namespace Noviq.Rtg.Infrastructure.Authentication;

public sealed class AuthenticationService
{
    private const int MaximumFailedLoginAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly RtgDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;

    public AuthenticationService(
        RtgDbContext dbContext,
        IPasswordHasher passwordHasher,
        ITokenService tokenService)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
    }

    public async Task<LoginResult> LoginAsync(
        LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.UserName) ||
            string.IsNullOrWhiteSpace(command.Password))
        {
            return LoginResult.Failure(
                "invalid_credentials",
                "User name and password are required.");
        }

        var normalizedUserName =
            command.UserName.Trim().ToUpperInvariant();

        var user = await _dbContext.Users
            .SingleOrDefaultAsync(
                candidate =>
                    candidate.NormalizedUserName == normalizedUserName,
                cancellationToken);

        if (user is null || user.IsDeleted || !user.IsActive)
        {
            return LoginResult.Failure(
                "invalid_credentials",
                "The supplied credentials are invalid.");
        }

        var now = DateTimeOffset.UtcNow;

        if (user.LockedUntilUtc.HasValue &&
            user.LockedUntilUtc.Value > now)
        {
            return LoginResult.Failure(
                "account_locked",
                "The account is temporarily locked.");
        }

        if (!_passwordHasher.VerifyPassword(
                command.Password,
                user.PasswordHash))
        {
            user.RecordFailedLogin(
    now,
    MaximumFailedLoginAttempts,
    LockoutDuration);

            await _dbContext.SaveChangesAsync(cancellationToken);

            return LoginResult.Failure(
                "invalid_credentials",
                "The supplied credentials are invalid.");
        }

        user.RecordSuccessfulLogin(now);

        var roles = await (
            from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            where userRole.UserId == user.Id &&
                  role.IsActive &&
                  !role.IsDeleted
            select role.Name)
            .Distinct()
            .OrderBy(value => value)
            .ToArrayAsync(cancellationToken);

        var permissions = await (
            from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles
                on userRole.RoleId equals role.Id
            join rolePermission in _dbContext.RolePermissions
                on role.Id equals rolePermission.RoleId
            join permission in _dbContext.Permissions
                on rolePermission.PermissionId equals permission.Id
            where userRole.UserId == user.Id &&
                  role.IsActive &&
                  !role.IsDeleted
            select permission.Name)
            .Distinct()
            .OrderBy(value => value)
            .ToArrayAsync(cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        var currentUser = new CurrentUser(
            user.Id,
            user.UserName,
            user.DisplayName,
            user.Email,
            roles,
            permissions);

        var token = _tokenService.CreateAccessToken(currentUser);

        return LoginResult.Success(
            token.AccessToken,
            token.ExpiresAtUtc,
            currentUser);
    }
}