using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Rundowns;

/// <summary>
/// Aggregate root for an ordered broadcast rundown.
/// </summary>
public sealed class Rundown : AuditableEntity
{
    private readonly List<RundownItem> _items = [];

    private Rundown()
    {
        Title = string.Empty;
    }

    public Rundown(
        string title,
        DateTimeOffset scheduledStartUtc,
        string? description = null)
    {
        EnsureUtc(scheduledStartUtc, nameof(scheduledStartUtc));

        Title = NormalizeRequiredText(title, nameof(title), 200);
        Description = NormalizeOptionalText(description, 2_000);
        ScheduledStartUtc = scheduledStartUtc;
        Status = RundownStatus.Draft;
    }

    public string Title { get; private set; }

    public string? Description { get; private set; }

    public DateTimeOffset ScheduledStartUtc { get; private set; }

    public DateTimeOffset? ActualStartUtc { get; private set; }

    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public RundownStatus Status { get; private set; }

    public IReadOnlyCollection<RundownItem> Items =>
        _items
            .OrderBy(item => item.Position)
            .ToList()
            .AsReadOnly();

    public TimeSpan TotalPlannedDuration =>
        _items
            .Where(item => !item.IsSkipped)
            .Aggregate(
                TimeSpan.Zero,
                (total, item) =>
                    total + (item.PlannedDuration ?? TimeSpan.Zero));

    public void UpdateDetails(
        string title,
        string? description,
        DateTimeOffset scheduledStartUtc)
    {
        EnsureEditable();

        EnsureUtc(scheduledStartUtc, nameof(scheduledStartUtc));

        Title = NormalizeRequiredText(title, nameof(title), 200);
        Description = NormalizeOptionalText(description, 2_000);
        ScheduledStartUtc = scheduledStartUtc;
    }

    public RundownItem AddItem(
        string slug,
        Guid? newsItemId = null,
        Guid? graphicsTemplateId = null,
        TimeSpan? plannedDuration = null,
        string? notes = null)
    {
        EnsureEditable();

        var nextPosition =
            _items.Count == 0
                ? 1
                : _items.Max(item => item.Position) + 1;

        var item = new RundownItem(
            Id,
            nextPosition,
            slug,
            newsItemId,
            graphicsTemplateId,
            plannedDuration,
            notes);

        _items.Add(item);

        return item;
    }

    public void RemoveItem(Guid rundownItemId)
    {
        EnsureEditable();

        var item = GetItem(rundownItemId);

        _items.Remove(item);
        NormalizePositions();
    }

    public void MoveItem(
        Guid rundownItemId,
        int targetPosition)
    {
        EnsureEditable();

        if (targetPosition <= 0 ||
            targetPosition > _items.Count)
        {
            throw new ArgumentOutOfRangeException(
                nameof(targetPosition),
                "Target position is outside the rundown item range.");
        }

        var orderedItems = _items
            .OrderBy(item => item.Position)
            .ToList();

        var item = orderedItems.SingleOrDefault(
            candidate => candidate.Id == rundownItemId);

        if (item is null)
        {
            throw new DomainException(
                "Rundown item was not found.");
        }

        orderedItems.Remove(item);
        orderedItems.Insert(targetPosition - 1, item);

        for (var index = 0; index < orderedItems.Count; index++)
        {
            orderedItems[index].SetPosition(index + 1);
        }
    }

    public void MarkReady()
    {
        if (Status != RundownStatus.Draft)
        {
            throw new DomainException(
                "Only a draft rundown can be marked ready.");
        }

        if (_items.Count == 0)
        {
            throw new DomainException(
                "A rundown must contain at least one item before it can be marked ready.");
        }

        Status = RundownStatus.Ready;
    }

    public void ReturnToDraft()
    {
        if (Status != RundownStatus.Ready)
        {
            throw new DomainException(
                "Only a ready rundown can be returned to draft.");
        }

        Status = RundownStatus.Draft;
    }

    public void StartOnAir(DateTimeOffset actualStartUtc)
    {
        EnsureUtc(actualStartUtc, nameof(actualStartUtc));

        if (Status != RundownStatus.Ready)
        {
            throw new DomainException(
                "Only a ready rundown can be taken on air.");
        }

        Status = RundownStatus.OnAir;
        ActualStartUtc = actualStartUtc;
    }

    public void Complete(DateTimeOffset completedAtUtc)
    {
        EnsureUtc(completedAtUtc, nameof(completedAtUtc));

        if (Status != RundownStatus.OnAir)
        {
            throw new DomainException(
                "Only an on-air rundown can be completed.");
        }

        if (ActualStartUtc.HasValue &&
            completedAtUtc < ActualStartUtc.Value)
        {
            throw new DomainException(
                "Completion time cannot be earlier than the actual start time.");
        }

        Status = RundownStatus.Completed;
        CompletedAtUtc = completedAtUtc;
    }

    public void Archive()
    {
        if (Status is not RundownStatus.Completed and
            not RundownStatus.Draft)
        {
            throw new DomainException(
                "Only a completed or draft rundown can be archived.");
        }

        Status = RundownStatus.Archived;
    }

    private RundownItem GetItem(Guid rundownItemId)
    {
        if (rundownItemId == Guid.Empty)
        {
            throw new ArgumentException(
                "Rundown item identifier cannot be empty.",
                nameof(rundownItemId));
        }

        return _items.SingleOrDefault(
                   item => item.Id == rundownItemId)
               ?? throw new DomainException(
                   "Rundown item was not found.");
    }

    private void NormalizePositions()
    {
        var orderedItems = _items
            .OrderBy(item => item.Position)
            .ToList();

        for (var index = 0; index < orderedItems.Count; index++)
        {
            orderedItems[index].SetPosition(index + 1);
        }
    }

    private void EnsureEditable()
    {
        if (Status is RundownStatus.OnAir or
            RundownStatus.Completed or
            RundownStatus.Archived)
        {
            throw new DomainException(
                $"A rundown in '{Status}' status cannot be edited.");
        }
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