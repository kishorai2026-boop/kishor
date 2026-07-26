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