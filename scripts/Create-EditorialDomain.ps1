$ErrorActionPreference = "Stop"

$domainRoot = Join-Path `
    $PSScriptRoot `
    "..\backend\src\Noviq.Rtg.Domain"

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

    New-Item `
        -ItemType Directory `
        -Path $directory `
        -Force | Out-Null

    [System.IO.File]::WriteAllText(
        $targetPath,
        $Content.TrimStart(),
        [System.Text.UTF8Encoding]::new($false)
    )

    Write-Host "Created: $targetPath"
}

Write-SourceFile "Rundowns\RundownStatus.cs" @'
namespace Noviq.Rtg.Domain.Rundowns;

/// <summary>
/// Represents the operational lifecycle of a broadcast rundown.
/// </summary>
public enum RundownStatus
{
    Draft = 0,
    Ready = 1,
    OnAir = 2,
    Completed = 3,
    Archived = 4
}
'@

Write-SourceFile "Rundowns\RundownItem.cs" @'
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
'@

Write-SourceFile "Rundowns\Rundown.cs" @'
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
'@

Write-SourceFile "News\NewsStatus.cs" @'
namespace Noviq.Rtg.Domain.News;

/// <summary>
/// Represents the editorial approval lifecycle of a news item.
/// </summary>
public enum NewsStatus
{
    Draft = 0,
    InReview = 1,
    Approved = 2,
    Published = 3,
    Archived = 4
}
'@

Write-SourceFile "News\NewsPriority.cs" @'
namespace Noviq.Rtg.Domain.News;

/// <summary>
/// Represents the editorial urgency of a news item.
/// </summary>
public enum NewsPriority
{
    Low = 0,
    Normal = 1,
    High = 2,
    Urgent = 3
}
'@

Write-SourceFile "News\NewsItemVersion.cs" @'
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
'@

Write-SourceFile "News\NewsItem.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.News;

/// <summary>
/// Aggregate root for a versioned and approval-controlled news story.
/// </summary>
public sealed class NewsItem : AuditableEntity
{
    private readonly List<NewsItemVersion> _versions = [];

    private NewsItem()
    {
        Slug = string.Empty;
    }

    public NewsItem(
        string slug,
        string headline,
        string body,
        NewsPriority priority,
        Guid authorUserId,
        DateTimeOffset createdAtUtc)
    {
        if (authorUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Author identifier cannot be empty.",
                nameof(authorUserId));
        }

        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        Slug = NormalizeRequiredText(slug, nameof(slug), 200);
        Priority = priority;
        AuthorUserId = authorUserId;
        Status = NewsStatus.Draft;

        AddVersion(
            headline,
            body,
            createdAtUtc,
            authorUserId,
            "Initial version");
    }

    public string Slug { get; private set; }

    public NewsPriority Priority { get; private set; }

    public NewsStatus Status { get; private set; }

    public Guid AuthorUserId { get; private set; }

    public Guid? AssignedEditorUserId { get; private set; }

    public Guid? ApprovedByUserId { get; private set; }

    public DateTimeOffset? ApprovedAtUtc { get; private set; }

    public Guid? PublishedByUserId { get; private set; }

    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public int CurrentVersionNumber { get; private set; }

    public IReadOnlyCollection<NewsItemVersion> Versions =>
        _versions
            .OrderBy(version => version.VersionNumber)
            .ToList()
            .AsReadOnly();

    public NewsItemVersion CurrentVersion =>
        _versions.Single(
            version =>
                version.VersionNumber == CurrentVersionNumber);

    public void UpdateContent(
        string headline,
        string body,
        DateTimeOffset updatedAtUtc,
        Guid updatedByUserId,
        string? changeNote = null)
    {
        EnsureUtc(updatedAtUtc, nameof(updatedAtUtc));

        if (updatedByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Editor identifier cannot be empty.",
                nameof(updatedByUserId));
        }

        if (Status == NewsStatus.Archived)
        {
            throw new DomainException(
                "An archived news item cannot be edited.");
        }

        AddVersion(
            headline,
            body,
            updatedAtUtc,
            updatedByUserId,
            changeNote);

        if (Status is NewsStatus.Approved or NewsStatus.Published)
        {
            Status = NewsStatus.Draft;
            ApprovedByUserId = null;
            ApprovedAtUtc = null;
            PublishedByUserId = null;
            PublishedAtUtc = null;
        }
        else if (Status == NewsStatus.InReview)
        {
            Status = NewsStatus.Draft;
        }
    }

    public void UpdateSlug(string slug)
    {
        EnsureNotArchived();

        Slug = NormalizeRequiredText(
            slug,
            nameof(slug),
            200);
    }

    public void ChangePriority(NewsPriority priority)
    {
        EnsureNotArchived();
        Priority = priority;
    }

    public void AssignEditor(Guid editorUserId)
    {
        EnsureNotArchived();

        if (editorUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Editor identifier cannot be empty.",
                nameof(editorUserId));
        }

        AssignedEditorUserId = editorUserId;
    }

    public void SubmitForReview()
    {
        if (Status != NewsStatus.Draft)
        {
            throw new DomainException(
                "Only a draft news item can be submitted for review.");
        }

        if (AssignedEditorUserId is null)
        {
            throw new DomainException(
                "An editor must be assigned before review.");
        }

        Status = NewsStatus.InReview;
    }

    public void ReturnToDraft()
    {
        if (Status != NewsStatus.InReview)
        {
            throw new DomainException(
                "Only an item in review can be returned to draft.");
        }

        Status = NewsStatus.Draft;
    }

    public void Approve(
        Guid approvedByUserId,
        DateTimeOffset approvedAtUtc)
    {
        EnsureUtc(approvedAtUtc, nameof(approvedAtUtc));

        if (approvedByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Approver identifier cannot be empty.",
                nameof(approvedByUserId));
        }

        if (Status != NewsStatus.InReview)
        {
            throw new DomainException(
                "Only an item in review can be approved.");
        }

        Status = NewsStatus.Approved;
        ApprovedByUserId = approvedByUserId;
        ApprovedAtUtc = approvedAtUtc;
    }

    public void Publish(
        Guid publishedByUserId,
        DateTimeOffset publishedAtUtc)
    {
        EnsureUtc(publishedAtUtc, nameof(publishedAtUtc));

        if (publishedByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Publisher identifier cannot be empty.",
                nameof(publishedByUserId));
        }

        if (Status != NewsStatus.Approved)
        {
            throw new DomainException(
                "Only an approved news item can be published.");
        }

        if (ApprovedAtUtc.HasValue &&
            publishedAtUtc < ApprovedAtUtc.Value)
        {
            throw new DomainException(
                "Publication time cannot be earlier than approval time.");
        }

        Status = NewsStatus.Published;
        PublishedByUserId = publishedByUserId;
        PublishedAtUtc = publishedAtUtc;
    }

    public void Archive()
    {
        if (Status == NewsStatus.Archived)
        {
            return;
        }

        Status = NewsStatus.Archived;
    }

    private void AddVersion(
        string headline,
        string body,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? changeNote)
    {
        var versionNumber = _versions.Count + 1;

        var version = new NewsItemVersion(
            Id,
            versionNumber,
            headline,
            body,
            createdAtUtc,
            createdByUserId,
            changeNote);

        _versions.Add(version);
        CurrentVersionNumber = versionNumber;
    }

    private void EnsureNotArchived()
    {
        if (Status == NewsStatus.Archived)
        {
            throw new DomainException(
                "An archived news item cannot be modified.");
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
}
'@

Write-Host ""
Write-Host "Editorial domain files created successfully."
Write-Host "Root: $domainRoot"