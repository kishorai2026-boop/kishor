using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Noviq.Rtg.Application.Authentication;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class SecuritySeeder
{
    private static readonly string[] PermissionNames =
    [
        "users.read",
        "users.manage",
        "roles.read",
        "roles.manage",
        "rundowns.read",
        "rundowns.manage",
        "news.read",
        "news.manage",
        "graphics.read",
        "graphics.manage",
        "playout.read",
        "playout.control",
        "channels.read",
        "channels.manage",
        "media.read",
        "media.manage",
        "audit.read",
        "system.admin"
    ];

    private readonly RtgDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly SecuritySeedOptions _options;
    private readonly ILogger<SecuritySeeder> _logger;

    public SecuritySeeder(
        RtgDbContext dbContext,
        IPasswordHasher passwordHasher,
        IOptions<SecuritySeedOptions> options,
        ILogger<SecuritySeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SeedAsync(
        CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "Security seeding is disabled.");

            return;
        }

        if (string.IsNullOrWhiteSpace(
                _options.AdminUserName))
        {
            throw new InvalidOperationException(
                "SecuritySeed:AdminUserName is required when seeding is enabled.");
        }

        if (string.IsNullOrWhiteSpace(
                _options.AdminDisplayName))
        {
            throw new InvalidOperationException(
                "SecuritySeed:AdminDisplayName is required when seeding is enabled.");
        }

        if (string.IsNullOrWhiteSpace(
                _options.AdminPassword))
        {
            throw new InvalidOperationException(
                "SecuritySeed:AdminPassword is required when seeding is enabled.");
        }

        var executionStrategy =
            _dbContext.Database.CreateExecutionStrategy();

        await executionStrategy.ExecuteAsync(
            async () =>
            {
                await using var transaction =
                    await _dbContext.Database
                        .BeginTransactionAsync(
                            cancellationToken);

                await SeedCoreAsync(
                    cancellationToken);

                await transaction.CommitAsync(
                    cancellationToken);
            });

        _logger.LogInformation(
            "Security seeding completed.");
    }

    private async Task SeedCoreAsync(
        CancellationToken cancellationToken)
    {
        var permissions =
            await SeedPermissionsAsync(
                cancellationToken);

        var administratorRole =
            await SeedAdministratorRoleAsync(
                cancellationToken);

        await AssignPermissionsAsync(
            administratorRole,
            permissions,
            cancellationToken);

        var administratorUser =
            await SeedAdministratorUserAsync(
                cancellationToken);

        await AssignAdministratorRoleAsync(
            administratorUser,
            administratorRole,
            cancellationToken);

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    private async Task<List<Permission>>
        SeedPermissionsAsync(
            CancellationToken cancellationToken)
    {
        var permissions = new List<Permission>();

        foreach (var name in PermissionNames)
        {
            var permission =
                await _dbContext.Permissions
                    .SingleOrDefaultAsync(
                        entity =>
                            entity.Name == name,
                        cancellationToken);

            if (permission is null)
            {
                permission = new Permission(
                    name,
                    name,
                    $"Permission for {name}.");

                _dbContext.Permissions.Add(
                    permission);
            }

            permissions.Add(permission);
        }

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return permissions;
    }

    private async Task<Role>
        SeedAdministratorRoleAsync(
            CancellationToken cancellationToken)
    {
        var role =
            await _dbContext.Roles
                .SingleOrDefaultAsync(
                    entity =>
                        entity.Name == "administrator",
                    cancellationToken);

        if (role is not null)
        {
            return role;
        }

        role = new Role(
            "administrator",
            "Administrator",
            "Full system administration role.",
            isSystemRole: true);

        _dbContext.Roles.Add(role);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        return role;
    }

    private async Task AssignPermissionsAsync(
        Role role,
        IReadOnlyCollection<Permission> permissions,
        CancellationToken cancellationToken)
    {
        var assignedPermissionIds =
            await _dbContext.RolePermissions
                .Where(
                    entity =>
                        entity.RoleId == role.Id)
                .Select(
                    entity =>
                        entity.PermissionId)
                .ToHashSetAsync(
                    cancellationToken);

        foreach (var permission in permissions)
        {
            if (assignedPermissionIds.Contains(
                    permission.Id))
            {
                continue;
            }

            _dbContext.RolePermissions.Add(
                new RolePermission(
                    role.Id,
                    permission.Id,
                    DateTimeOffset.UtcNow,
                    null));
        }

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }

    private async Task<User>
        SeedAdministratorUserAsync(
            CancellationToken cancellationToken)
    {
        var normalizedUserName =
            _options.AdminUserName
                .Trim()
                .ToUpperInvariant();

        var user =
            await _dbContext.Users
                .SingleOrDefaultAsync(
                    entity =>
                        entity.NormalizedUserName ==
                        normalizedUserName,
                    cancellationToken);

        var passwordHash =
            _passwordHasher.HashPassword(
                _options.AdminPassword);

        if (user is null)
        {
            user = new User(
                _options.AdminUserName,
                _options.AdminDisplayName,
                passwordHash,
                _options.AdminEmail);

            _dbContext.Users.Add(user);

            await _dbContext.SaveChangesAsync(
                cancellationToken);

            _logger.LogInformation(
                "Created development administrator user '{UserName}'.",
                _options.AdminUserName);

            return user;
        }

        user.SetPasswordHash(
            passwordHash,
            mustChangePassword: true);

        await _dbContext.SaveChangesAsync(
            cancellationToken);

        _logger.LogInformation(
            "Reset password for existing development administrator user '{UserName}'.",
            user.UserName);

        return user;
    }

    private async Task AssignAdministratorRoleAsync(
        User user,
        Role role,
        CancellationToken cancellationToken)
    {
        var assigned =
            await _dbContext.UserRoles
                .AnyAsync(
                    entity =>
                        entity.UserId == user.Id &&
                        entity.RoleId == role.Id,
                    cancellationToken);

        if (assigned)
        {
            return;
        }

        _dbContext.UserRoles.Add(
            new UserRole(
                user.Id,
                role.Id,
                DateTimeOffset.UtcNow,
                null));

        await _dbContext.SaveChangesAsync(
            cancellationToken);
    }
}