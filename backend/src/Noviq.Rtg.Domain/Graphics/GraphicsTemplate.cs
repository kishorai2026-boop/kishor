using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Graphics;

/// <summary>
/// Aggregate root for a versioned real-time graphics template.
/// </summary>
public sealed class GraphicsTemplate : AuditableEntity
{
    private readonly List<TemplateVersion> _versions = [];

    private GraphicsTemplate()
    {
        Name = string.Empty;
        EngineKey = string.Empty;
    }

    public GraphicsTemplate(
        string name,
        string engineKey,
        string markup,
        string schemaJson,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? description = null)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Creator identifier cannot be empty.",
                nameof(createdByUserId));
        }

        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        Name = NormalizeRequiredText(name, nameof(name), 200);
        EngineKey = NormalizeEngineKey(engineKey);
        Description = NormalizeOptionalText(description, 2_000);
        IsActive = true;

        AddVersion(
            markup,
            schemaJson,
            createdAtUtc,
            createdByUserId,
            "Initial template version");
    }

    public string Name { get; private set; }

    public string EngineKey { get; private set; }

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    public int CurrentVersionNumber { get; private set; }

    public int? PublishedVersionNumber { get; private set; }

    public IReadOnlyCollection<TemplateVersion> Versions =>
        _versions
            .OrderBy(version => version.VersionNumber)
            .ToList()
            .AsReadOnly();

    public TemplateVersion CurrentVersion =>
        _versions.Single(
            version =>
                version.VersionNumber == CurrentVersionNumber);

    public TemplateVersion? PublishedVersion =>
        PublishedVersionNumber.HasValue
            ? _versions.Single(
                version =>
                    version.VersionNumber ==
                    PublishedVersionNumber.Value)
            : null;

    public void UpdateDetails(
        string name,
        string? description)
    {
        Name = NormalizeRequiredText(name, nameof(name), 200);
        Description = NormalizeOptionalText(description, 2_000);
    }

    public TemplateVersion CreateVersion(
        string markup,
        string schemaJson,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? changeNote = null)
    {
        return AddVersion(
            markup,
            schemaJson,
            createdAtUtc,
            createdByUserId,
            changeNote);
    }

    public void PublishVersion(
        int versionNumber,
        DateTimeOffset publishedAtUtc,
        Guid publishedByUserId)
    {
        var version = _versions.SingleOrDefault(
            item => item.VersionNumber == versionNumber);

        if (version is null)
        {
            throw new DomainException(
                "Template version was not found.");
        }

        version.Publish(
            publishedAtUtc,
            publishedByUserId);

        PublishedVersionNumber = versionNumber;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private TemplateVersion AddVersion(
        string markup,
        string schemaJson,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? changeNote)
    {
        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Creator identifier cannot be empty.",
                nameof(createdByUserId));
        }

        var versionNumber = _versions.Count + 1;

        var version = new TemplateVersion(
            Id,
            versionNumber,
            markup,
            schemaJson,
            createdAtUtc,
            createdByUserId,
            changeNote);

        _versions.Add(version);
        CurrentVersionNumber = versionNumber;

        return version;
    }

    private static string NormalizeEngineKey(string value)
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
                    "Engine key may contain only letters, digits, dots, hyphens and underscores.");
            }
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