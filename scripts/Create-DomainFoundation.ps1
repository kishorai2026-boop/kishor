$ErrorActionPreference = "Stop"

$domainRoot = Join-Path $PSScriptRoot "..\backend\src\Noviq.Rtg.Domain"
$domainRoot = [System.IO.Path]::GetFullPath($domainRoot)

function Write-SourceFile {
    param(
        [Parameter(Mandatory = $true)]
        [string]$RelativePath,

        [Parameter(Mandatory = $true)]
        [string]$Content
    )

    $targetPath = Join-Path $domainRoot $RelativePath
    $directory = Split-Path $targetPath -Parent

    New-Item -ItemType Directory -Path $directory -Force | Out-Null

    [System.IO.File]::WriteAllText(
        $targetPath,
        $Content.TrimStart(),
        [System.Text.UTF8Encoding]::new($false)
    )

    Write-Host "Created: $targetPath"
}

Write-SourceFile "Common\Entity.cs" @'
namespace Noviq.Rtg.Domain.Common;

/// <summary>
/// Base type for persistent domain entities.
/// </summary>
public abstract class Entity
{
    protected Entity()
    {
        Id = Guid.NewGuid();
    }

    protected Entity(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException(
                "Entity identifier cannot be empty.",
                nameof(id));
        }

        Id = id;
    }

    public Guid Id { get; private set; }

    public override bool Equals(object? obj)
    {
        if (obj is not Entity other)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return GetType() == other.GetType() &&
               Id != Guid.Empty &&
               Id == other.Id;
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(GetType(), Id);
    }

    public static bool operator ==(Entity? left, Entity? right)
    {
        return Equals(left, right);
    }

    public static bool operator !=(Entity? left, Entity? right)
    {
        return !Equals(left, right);
    }
}
'@

Write-SourceFile "Common\AuditableEntity.cs" @'
namespace Noviq.Rtg.Domain.Common;

/// <summary>
/// Base type for entities that require creation, update and soft-delete metadata.
/// Timestamps are stored as UTC DateTimeOffset values.
/// </summary>
public abstract class AuditableEntity : Entity
{
    protected AuditableEntity()
    {
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    protected AuditableEntity(Guid id)
        : base(id)
    {
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Guid? CreatedByUserId { get; private set; }

    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public Guid? UpdatedByUserId { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public Guid? DeletedByUserId { get; private set; }

    public void SetCreationAudit(
        DateTimeOffset createdAtUtc,
        Guid? createdByUserId)
    {
        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        CreatedAtUtc = createdAtUtc;
        CreatedByUserId = NormalizeUserId(createdByUserId);
    }

    public void MarkUpdated(
        DateTimeOffset updatedAtUtc,
        Guid? updatedByUserId)
    {
        EnsureUtc(updatedAtUtc, nameof(updatedAtUtc));

        if (updatedAtUtc < CreatedAtUtc)
        {
            throw new DomainException(
                "Updated timestamp cannot be earlier than the creation timestamp.");
        }

        UpdatedAtUtc = updatedAtUtc;
        UpdatedByUserId = NormalizeUserId(updatedByUserId);
    }

    public void SoftDelete(
        DateTimeOffset deletedAtUtc,
        Guid? deletedByUserId)
    {
        EnsureUtc(deletedAtUtc, nameof(deletedAtUtc));

        if (deletedAtUtc < CreatedAtUtc)
        {
            throw new DomainException(
                "Deleted timestamp cannot be earlier than the creation timestamp.");
        }

        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedAtUtc = deletedAtUtc;
        DeletedByUserId = NormalizeUserId(deletedByUserId);

        MarkUpdated(deletedAtUtc, deletedByUserId);
    }

    public void Restore(
        DateTimeOffset restoredAtUtc,
        Guid? restoredByUserId)
    {
        EnsureUtc(restoredAtUtc, nameof(restoredAtUtc));

        if (!IsDeleted)
        {
            return;
        }

        IsDeleted = false;
        DeletedAtUtc = null;
        DeletedByUserId = null;

        MarkUpdated(restoredAtUtc, restoredByUserId);
    }

    private static Guid? NormalizeUserId(Guid? userId)
    {
        return userId == Guid.Empty ? null : userId;
    }

    private static void EnsureUtc(
        DateTimeOffset value,
        string parameterName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Audit timestamps must use the UTC offset.",
                parameterName);
        }
    }
}
'@

Write-SourceFile "Common\DomainException.cs" @'
namespace Noviq.Rtg.Domain.Common;

/// <summary>
/// Represents a violation of a business or domain rule.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message)
        : base(ValidateMessage(message))
    {
    }

    public DomainException(
        string message,
        Exception innerException)
        : base(ValidateMessage(message), innerException)
    {
    }

    private static string ValidateMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException(
                "Domain exception message cannot be empty.",
                nameof(message));
        }

        return message.Trim();
    }
}
'@

Write-SourceFile "Users\Permission.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Users;

/// <summary>
/// Represents a fine-grained action that can be granted to a role.
/// </summary>
public sealed class Permission : Entity
{
    private Permission()
    {
        Name = string.Empty;
        DisplayName = string.Empty;
    }

    public Permission(
        string name,
        string displayName,
        string? description = null)
    {
        Name = NormalizeName(name);
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Description = NormalizeOptionalText(description, 500);
    }

    public string Name { get; private set; }

    public string DisplayName { get; private set; }

    public string? Description { get; private set; }

    public void UpdateDetails(
        string displayName,
        string? description)
    {
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Description = NormalizeOptionalText(description, 500);
    }

    private static string NormalizeName(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            150).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '.' and not '-' and not '_')
            {
                throw new DomainException(
                    "Permission name may contain only letters, digits, dots, hyphens and underscores.");
            }
        }

        return normalized;
    }

    private static string NormalizeRequiredText(
        string value,
        string parameterName,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Value cannot be empty.",
                parameterName);
        }

        var normalized = value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? NormalizeOptionalText(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw new DomainException(
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }
}
'@

Write-SourceFile "Users\Role.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Users;

/// <summary>
/// Represents a named collection of permissions.
/// </summary>
public sealed class Role : AuditableEntity
{
    private readonly List<RolePermission> _rolePermissions = [];

    private Role()
    {
        Name = string.Empty;
        DisplayName = string.Empty;
    }

    public Role(
        string name,
        string displayName,
        string? description = null,
        bool isSystemRole = false)
    {
        Name = NormalizeName(name);
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Description = NormalizeOptionalText(description, 500);
        IsSystemRole = isSystemRole;
        IsActive = true;
    }

    public string Name { get; private set; }

    public string DisplayName { get; private set; }

    public string? Description { get; private set; }

    public bool IsSystemRole { get; private set; }

    public bool IsActive { get; private set; }

    public IReadOnlyCollection<RolePermission> RolePermissions =>
        _rolePermissions.AsReadOnly();

    public void UpdateDetails(
        string displayName,
        string? description)
    {
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Description = NormalizeOptionalText(description, 500);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        if (IsSystemRole)
        {
            throw new DomainException(
                "A system role cannot be deactivated.");
        }

        IsActive = false;
    }

    public void AddPermission(
        Guid permissionId,
        DateTimeOffset grantedAtUtc,
        Guid? grantedByUserId)
    {
        if (permissionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Permission identifier cannot be empty.",
                nameof(permissionId));
        }

        if (_rolePermissions.Any(
                item => item.PermissionId == permissionId))
        {
            return;
        }

        _rolePermissions.Add(
            new RolePermission(
                Id,
                permissionId,
                grantedAtUtc,
                grantedByUserId));
    }

    public void RemovePermission(Guid permissionId)
    {
        var rolePermission = _rolePermissions.FirstOrDefault(
            item => item.PermissionId == permissionId);

        if (rolePermission is not null)
        {
            _rolePermissions.Remove(rolePermission);
        }
    }

    public bool HasPermission(Guid permissionId)
    {
        return _rolePermissions.Any(
            item => item.PermissionId == permissionId);
    }

    private static string NormalizeName(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            100).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '-' and not '_')
            {
                throw new DomainException(
                    "Role name may contain only letters, digits, hyphens and underscores.");
            }
        }

        return normalized;
    }

    private static string NormalizeRequiredText(
        string value,
        string parameterName,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Value cannot be empty.",
                parameterName);
        }

        var normalized = value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static string? NormalizeOptionalText(
        string? value,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw new DomainException(
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }
}
'@

Write-SourceFile "Users\RolePermission.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Users;

/// <summary>
/// Join entity between a role and a permission.
/// </summary>
public sealed class RolePermission : Entity
{
    private RolePermission()
    {
    }

    public RolePermission(
        Guid roleId,
        Guid permissionId,
        DateTimeOffset grantedAtUtc,
        Guid? grantedByUserId)
    {
        if (roleId == Guid.Empty)
        {
            throw new ArgumentException(
                "Role identifier cannot be empty.",
                nameof(roleId));
        }

        if (permissionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Permission identifier cannot be empty.",
                nameof(permissionId));
        }

        if (grantedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Granted timestamp must use the UTC offset.",
                nameof(grantedAtUtc));
        }

        RoleId = roleId;
        PermissionId = permissionId;
        GrantedAtUtc = grantedAtUtc;
        GrantedByUserId =
            grantedByUserId == Guid.Empty
                ? null
                : grantedByUserId;
    }

    public Guid RoleId { get; private set; }

    public Guid PermissionId { get; private set; }

    public DateTimeOffset GrantedAtUtc { get; private set; }

    public Guid? GrantedByUserId { get; private set; }
}
'@

Write-SourceFile "Users\UserRole.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Users;

/// <summary>
/// Join entity between a user and a role.
/// </summary>
public sealed class UserRole : Entity
{
    private UserRole()
    {
    }

    public UserRole(
        Guid userId,
        Guid roleId,
        DateTimeOffset assignedAtUtc,
        Guid? assignedByUserId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "User identifier cannot be empty.",
                nameof(userId));
        }

        if (roleId == Guid.Empty)
        {
            throw new ArgumentException(
                "Role identifier cannot be empty.",
                nameof(roleId));
        }

        if (assignedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Assigned timestamp must use the UTC offset.",
                nameof(assignedAtUtc));
        }

        UserId = userId;
        RoleId = roleId;
        AssignedAtUtc = assignedAtUtc;
        AssignedByUserId =
            assignedByUserId == Guid.Empty
                ? null
                : assignedByUserId;
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }

    public DateTimeOffset AssignedAtUtc { get; private set; }

    public Guid? AssignedByUserId { get; private set; }
}
'@

Write-SourceFile "Users\User.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Users;

/// <summary>
/// Represents an authenticated RTG operator or administrator.
/// Password hashing is performed outside the domain entity.
/// </summary>
public sealed class User : AuditableEntity
{
    private readonly List<UserRole> _userRoles = [];

   private User()
{
    UserName = string.Empty;
    NormalizedUserName = string.Empty;
    DisplayName = string.Empty;
    PasswordHash = string.Empty;
    SecurityStamp = string.Empty;
}

    public User(
        string userName,
        string displayName,
        string passwordHash,
        string? email = null)
    {
        UserName = NormalizeUserName(userName);
        NormalizedUserName = UserName.ToUpperInvariant();

        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        PasswordHash = NormalizePasswordHash(passwordHash);
        Email = NormalizeEmail(email);

        IsActive = true;
        MustChangePassword = true;
        SecurityStamp = Guid.NewGuid().ToString("N");
    }

    public string UserName { get; private set; }

    public string NormalizedUserName { get; private set; }

    public string DisplayName { get; private set; }

    public string? Email { get; private set; }

    public string PasswordHash { get; private set; }

    public string SecurityStamp { get; private set; }

    public bool IsActive { get; private set; }

    public bool MustChangePassword { get; private set; }

    public int FailedLoginCount { get; private set; }

    public DateTimeOffset? LockedUntilUtc { get; private set; }

    public DateTimeOffset? LastLoginAtUtc { get; private set; }

    public IReadOnlyCollection<UserRole> UserRoles =>
        _userRoles.AsReadOnly();

    public bool IsLocked(DateTimeOffset nowUtc)
    {
        EnsureUtc(nowUtc, nameof(nowUtc));

        return LockedUntilUtc.HasValue &&
               LockedUntilUtc.Value > nowUtc;
    }

    public void UpdateProfile(
        string displayName,
        string? email)
    {
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Email = NormalizeEmail(email);
    }

    public void ChangeUserName(string userName)
    {
        UserName = NormalizeUserName(userName);
        NormalizedUserName = UserName.ToUpperInvariant();
        RotateSecurityStamp();
    }

    public void SetPasswordHash(
        string passwordHash,
        bool mustChangePassword)
    {
        PasswordHash = NormalizePasswordHash(passwordHash);
        MustChangePassword = mustChangePassword;

        FailedLoginCount = 0;
        LockedUntilUtc = null;

        RotateSecurityStamp();
    }

    public void ConfirmPasswordChanged()
    {
        MustChangePassword = false;
    }

    public void RecordSuccessfulLogin(DateTimeOffset loggedInAtUtc)
    {
        EnsureUtc(loggedInAtUtc, nameof(loggedInAtUtc));

        LastLoginAtUtc = loggedInAtUtc;
        FailedLoginCount = 0;
        LockedUntilUtc = null;
    }

    public void RecordFailedLogin(
        DateTimeOffset attemptedAtUtc,
        int maximumAttempts,
        TimeSpan lockoutDuration)
    {
        EnsureUtc(attemptedAtUtc, nameof(attemptedAtUtc));

        if (maximumAttempts <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maximumAttempts),
                "Maximum attempts must be greater than zero.");
        }

        if (lockoutDuration <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(lockoutDuration),
                "Lockout duration must be greater than zero.");
        }

        FailedLoginCount++;

        if (FailedLoginCount >= maximumAttempts)
        {
            LockedUntilUtc = attemptedAtUtc.Add(lockoutDuration);
            FailedLoginCount = 0;
        }
    }

    public void Unlock()
    {
        FailedLoginCount = 0;
        LockedUntilUtc = null;
        RotateSecurityStamp();
    }

    public void Activate()
    {
        IsActive = true;
        RotateSecurityStamp();
    }

    public void Deactivate()
    {
        IsActive = false;
        RotateSecurityStamp();
    }

    public void AssignRole(
        Guid roleId,
        DateTimeOffset assignedAtUtc,
        Guid? assignedByUserId)
    {
        if (roleId == Guid.Empty)
        {
            throw new ArgumentException(
                "Role identifier cannot be empty.",
                nameof(roleId));
        }

        if (_userRoles.Any(item => item.RoleId == roleId))
        {
            return;
        }

        _userRoles.Add(
            new UserRole(
                Id,
                roleId,
                assignedAtUtc,
                assignedByUserId));

        RotateSecurityStamp();
    }

    public void RemoveRole(Guid roleId)
    {
        var userRole = _userRoles.FirstOrDefault(
            item => item.RoleId == roleId);

        if (userRole is null)
        {
            return;
        }

        _userRoles.Remove(userRole);
        RotateSecurityStamp();
    }

    public bool HasRole(Guid roleId)
    {
        return _userRoles.Any(item => item.RoleId == roleId);
    }

    private void RotateSecurityStamp()
    {
        SecurityStamp = Guid.NewGuid().ToString("N");
    }

    private static string NormalizeUserName(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            100);

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '.' and not '-' and not '_')
            {
                throw new DomainException(
                    "Username may contain only letters, digits, dots, hyphens and underscores.");
            }
        }

        return normalized;
    }

    private static string NormalizePasswordHash(string value)
    {
        return NormalizeRequiredText(
            value,
            nameof(value),
            1_000);
    }

    private static string? NormalizeEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim().ToLowerInvariant();

        if (normalized.Length > 254)
        {
            throw new DomainException(
                "Email address cannot exceed 254 characters.");
        }

        var atIndex = normalized.IndexOf('@');

        if (atIndex <= 0 ||
            atIndex == normalized.Length - 1 ||
            normalized.LastIndexOf('@') != atIndex)
        {
            throw new DomainException(
                "Email address format is invalid.");
        }

        return normalized;
    }

    private static string NormalizeRequiredText(
        string value,
        string parameterName,
        int maximumLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Value cannot be empty.",
                parameterName);
        }

        var normalized = value.Trim();

        if (normalized.Length > maximumLength)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                $"Value cannot exceed {maximumLength} characters.");
        }

        return normalized;
    }

    private static void EnsureUtc(
        DateTimeOffset value,
        string parameterName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Timestamp must use the UTC offset.",
                parameterName);
        }
    }
}
'@

Write-Host ""
Write-Host "Domain foundation files created successfully."
Write-Host "Root: $domainRoot"