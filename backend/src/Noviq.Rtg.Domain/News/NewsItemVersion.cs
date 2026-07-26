using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.News;

/// <summary>
/// Immutable editorial content revision belonging to a news item.
/// </summary>
public sealed class NewsItemVersion : Entity
{
    private NewsItemVersion()
    {
        Headline = string.Empty;
        Body = string.Empty;
    }

    internal NewsItemVersion(
        Guid newsItemId,
        int versionNumber,
        string headline,
        string body,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? changeNote)
    {
        if (newsItemId == Guid.Empty)
        {
            throw new ArgumentException(
                "News item identifier cannot be empty.",
                nameof(newsItemId));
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

        NewsItemId = newsItemId;
        VersionNumber = versionNumber;
        Headline = NormalizeRequiredText(
            headline,
            nameof(headline),
            300);

        Body = NormalizeRequiredText(
            body,
            nameof(body),
            100_000);

        CreatedAtUtc = createdAtUtc;
        CreatedByUserId = createdByUserId;
        ChangeNote = NormalizeOptionalText(changeNote, 1_000);
    }

    public Guid NewsItemId { get; private set; }

    public int VersionNumber { get; private set; }

    public string Headline { get; private set; }

    public string Body { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public string? ChangeNote { get; private set; }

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