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