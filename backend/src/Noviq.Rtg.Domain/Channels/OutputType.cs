namespace Noviq.Rtg.Domain.Channels;

/// <summary>
/// Identifies the physical or network destination used by a channel output.
/// </summary>
public enum OutputType
{
    None = 0,
    Ndi = 1,
    Sdi = 2,
    DeckLink = 3,
    Rtmp = 4,
    Srt = 5,
    File = 6,
    Preview = 7
}