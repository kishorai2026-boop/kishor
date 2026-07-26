namespace Noviq.Rtg.Domain.Graphics;

/// <summary>
/// Represents the operational state of a graphics layer.
/// </summary>
public enum LayerState
{
    Empty = 0,
    Loaded = 1,
    OnAir = 2,
    Updating = 3,
    Clearing = 4,
    Error = 5
}