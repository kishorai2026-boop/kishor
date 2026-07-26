using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Channels;

/// <summary>
/// Immutable value object describing a broadcast video format.
/// </summary>
public sealed record VideoFormat
{
    private VideoFormat()
    {
        Name = string.Empty;
    }

    public VideoFormat(
        string name,
        int width,
        int height,
        int frameRateNumerator,
        int frameRateDenominator,
        bool interlaced,
        bool dropFrame = false)
    {
        Name = NormalizeName(name);

        if (width <= 0 || width > 16_384)
        {
            throw new ArgumentOutOfRangeException(
                nameof(width),
                "Video width must be between 1 and 16,384 pixels.");
        }

        if (height <= 0 || height > 8_640)
        {
            throw new ArgumentOutOfRangeException(
                nameof(height),
                "Video height must be between 1 and 8,640 pixels.");
        }

        if (frameRateNumerator <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(frameRateNumerator),
                "Frame-rate numerator must be greater than zero.");
        }

        if (frameRateDenominator <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(frameRateDenominator),
                "Frame-rate denominator must be greater than zero.");
        }

        var framesPerSecond =
            (double)frameRateNumerator / frameRateDenominator;

        if (framesPerSecond > 240)
        {
            throw new DomainException(
                "Frame rate cannot exceed 240 frames per second.");
        }

        if (dropFrame &&
            !IsDropFrameCompatible(
                frameRateNumerator,
                frameRateDenominator))
        {
            throw new DomainException(
                "Drop-frame timecode is supported only for 29.97 or 59.94 fps formats.");
        }

        Width = width;
        Height = height;
        FrameRateNumerator = frameRateNumerator;
        FrameRateDenominator = frameRateDenominator;
        Interlaced = interlaced;
        DropFrame = dropFrame;
    }

    public string Name { get; init; }

    public int Width { get; init; }

    public int Height { get; init; }

    public int FrameRateNumerator { get; init; }

    public int FrameRateDenominator { get; init; }

    public bool Interlaced { get; init; }

    public bool DropFrame { get; init; }

    public double FramesPerSecond =>
        (double)FrameRateNumerator / FrameRateDenominator;

    private static bool IsDropFrameCompatible(
        int numerator,
        int denominator)
    {
        return denominator == 1_001 &&
               numerator is 30_000 or 60_000;
    }

    private static string NormalizeName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "Video format name cannot be empty.",
                nameof(value));
        }

        var normalized = value.Trim();

        if (normalized.Length > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                "Video format name cannot exceed 100 characters.");
        }

        return normalized;
    }
}