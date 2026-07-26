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