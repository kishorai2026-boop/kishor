using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Graphics;

/// <summary>
/// Immutable published or draft revision of a graphics template.
/// </summary>
public sealed class TemplateVersion : Entity
{
    private TemplateVersion()
    {
        Markup = string.Empty;
        SchemaJson = string.Empty;
    }

    internal TemplateVersion(
        Guid graphicsTemplateId,
        int versionNumber,
        string markup,
        string schemaJson,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? changeNote)
    {
        if (graphicsTemplateId == Guid.Empty)
        {
            throw new ArgumentException(
                "Graphics template identifier cannot be empty.",
                nameof(graphicsTemplateId));
        }

        if (versionNumber <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(versionNumber),
                "Version number must be greater than zero.");
        }

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Creator identifier cannot be empty.",
                nameof(createdByUserId));
        }

        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        GraphicsTemplateId = graphicsTemplateId;
        VersionNumber = versionNumber;
        Markup = NormalizeRequiredText(
            markup,
            nameof(markup),
            1_000_000);

        SchemaJson = NormalizeRequiredText(
            schemaJson,
            nameof(schemaJson),
            250_000);

        CreatedAtUtc = createdAtUtc;
        CreatedByUserId = createdByUserId;
        ChangeNote = NormalizeOptionalText(changeNote, 1_000);
    }

    public Guid GraphicsTemplateId { get; private set; }

    public int VersionNumber { get; private set; }

    public string Markup { get; private set; }

    public string SchemaJson { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public string? ChangeNote { get; private set; }

    public bool IsPublished { get; private set; }

    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public Guid? PublishedByUserId { get; private set; }

    internal void Publish(
        DateTimeOffset publishedAtUtc,
        Guid publishedByUserId)
    {
        EnsureUtc(publishedAtUtc, nameof(publishedAtUtc));

        if (publishedByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Publisher identifier cannot be empty.",
                nameof(publishedByUserId));
        }

        if (IsPublished)
        {
            return;
        }

        PublishedAtUtc = publishedAtUtc;
        PublishedByUserId = publishedByUserId;
        IsPublished = true;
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