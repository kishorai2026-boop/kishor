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