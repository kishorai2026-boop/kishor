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