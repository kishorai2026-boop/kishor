using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Rundowns;

/// <summary>
/// Represents one ordered editorial or playout item inside a rundown.
/// </summary>
public sealed class RundownItem : AuditableEntity
{
    private RundownItem()
    {
        Slug = string.Empty;
    }

    internal RundownItem(
        Guid rundownId,
        int position,
        string slug,
        Guid? newsItemId,
        Guid? graphicsTemplateId,
        TimeSpan? plannedDuration,
        string? notes)
    {
        if (rundownId == Guid.Empty)
        {
            throw new ArgumentException(
                "Rundown identifier cannot be empty.",
                nameof(rundownId));
        }

        RundownId = rundownId;
        Position = ValidatePosition(position);
        Slug = NormalizeRequiredText(slug, nameof(slug), 200);
        NewsItemId = NormalizeIdentifier(newsItemId);
        GraphicsTemplateId = NormalizeIdentifier(graphicsTemplateId);
        PlannedDuration = ValidateDuration(plannedDuration);
        Notes = NormalizeOptionalText(notes, 2_000);
    }

    public Guid RundownId { get; private set; }

    public int Position { get; private set; }

    public string Slug { get; private set; }

    public Guid? NewsItemId { get; private set; }

    public Guid? GraphicsTemplateId { get; private set; }

    public TimeSpan? PlannedDuration { get; private set; }

    public string? Notes { get; private set; }

    public bool IsSkipped { get; private set; }

    public void Update(
        string slug,
        Guid? newsItemId,
        Guid? graphicsTemplateId,
        TimeSpan? plannedDuration,
        string? notes)
    {
        Slug = NormalizeRequiredText(slug, nameof(slug), 200);
        NewsItemId = NormalizeIdentifier(newsItemId);
        GraphicsTemplateId = NormalizeIdentifier(graphicsTemplateId);
        PlannedDuration = ValidateDuration(plannedDuration);
        Notes = NormalizeOptionalText(notes, 2_000);
    }

    public void SetPosition(int position)
    {
        Position = ValidatePosition(position);
    }

    public void Skip()
    {
        IsSkipped = true;
    }

    public void Restore()
    {
        IsSkipped = false;
    }

    private static int ValidatePosition(int position)
    {
        if (position <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(position),
                "Rundown item position must be greater than zero.");
        }

        return position;
    }

    private static TimeSpan? ValidateDuration(TimeSpan? duration)
    {
        if (!duration.HasValue)
        {
            return null;
        }

        if (duration.Value <= TimeSpan.Zero)
        {
            throw new DomainException(
                "Planned duration must be greater than zero.");
        }

        if (duration.Value > TimeSpan.FromHours(24))
        {
            throw new DomainException(
                "Planned duration cannot exceed 24 hours.");
        }

        return duration;
    }

    private static Guid? NormalizeIdentifier(Guid? value)
    {
        return value == Guid.Empty ? null : value;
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