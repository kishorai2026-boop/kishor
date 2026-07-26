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