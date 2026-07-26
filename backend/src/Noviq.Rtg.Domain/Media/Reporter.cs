using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Media;

/// <summary>
/// Represents an editorial reporter or correspondent profile.
/// </summary>
public sealed class Reporter : AuditableEntity
{
    private Reporter()
    {
        DisplayName = string.Empty;
        Slug = string.Empty;
    }

    public Reporter(
        string displayName,
        string slug,
        string? designation = null,
        string? biography = null,
        Guid? portraitMediaAssetId = null)
    {
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Slug = NormalizeSlug(slug);
        Designation = NormalizeOptionalText(designation, 150);
        Biography = NormalizeOptionalText(biography, 5_000);
        PortraitMediaAssetId =
            portraitMediaAssetId == Guid.Empty
                ? null
                : portraitMediaAssetId;

        IsActive = true;
    }

    public string DisplayName { get; private set; }

    public string Slug { get; private set; }

    public string? Designation { get; private set; }

    public string? Biography { get; private set; }

    public Guid? PortraitMediaAssetId { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdateProfile(
        string displayName,
        string? designation,
        string? biography)
    {
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Designation = NormalizeOptionalText(designation, 150);
        Biography = NormalizeOptionalText(biography, 5_000);
    }

    public void SetPortrait(Guid? portraitMediaAssetId)
    {
        PortraitMediaAssetId =
            portraitMediaAssetId == Guid.Empty
                ? null
                : portraitMediaAssetId;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static string NormalizeSlug(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            150).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '-' and not '_')
            {
                throw new DomainException(
                    "Reporter slug may contain only letters, digits, hyphens and underscores.");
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