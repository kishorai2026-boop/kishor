using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Media;

/// <summary>
/// Represents an image, video, audio file or other managed media resource.
/// </summary>
public sealed class MediaAsset : AuditableEntity
{
    private MediaAsset()
    {
        FileName = string.Empty;
        StorageKey = string.Empty;
        ContentType = string.Empty;
        ChecksumSha256 = string.Empty;
    }

    public MediaAsset(
        string fileName,
        string storageKey,
        string contentType,
        long sizeBytes,
        string checksumSha256,
        Guid uploadedByUserId,
        DateTimeOffset uploadedAtUtc,
        int? width = null,
        int? height = null,
        TimeSpan? duration = null)
    {
        if (uploadedByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Uploader identifier cannot be empty.",
                nameof(uploadedByUserId));
        }

        EnsureUtc(uploadedAtUtc, nameof(uploadedAtUtc));

        FileName = NormalizeRequiredText(
            fileName,
            nameof(fileName),
            255);

        StorageKey = NormalizeRequiredText(
            storageKey,
            nameof(storageKey),
            1_000);

        ContentType = NormalizeRequiredText(
            contentType,
            nameof(contentType),
            255).ToLowerInvariant();

        if (sizeBytes < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sizeBytes),
                "Media size cannot be negative.");
        }

        ChecksumSha256 = NormalizeChecksum(checksumSha256);
        Width = ValidateDimension(width, nameof(width));
        Height = ValidateDimension(height, nameof(height));
        Duration = ValidateDuration(duration);

        SizeBytes = sizeBytes;
        UploadedByUserId = uploadedByUserId;
        UploadedAtUtc = uploadedAtUtc;
        Status = MediaAssetStatus.Ready;
    }

    public string FileName { get; private set; }

    public string StorageKey { get; private set; }

    public string ContentType { get; private set; }

    public long SizeBytes { get; private set; }

    public string ChecksumSha256 { get; private set; }

    public int? Width { get; private set; }

    public int? Height { get; private set; }

    public TimeSpan? Duration { get; private set; }

    public Guid UploadedByUserId { get; private set; }

    public DateTimeOffset UploadedAtUtc { get; private set; }

    public MediaAssetStatus Status { get; private set; }

    public string? FailureReason { get; private set; }

    public void Rename(string fileName)
    {
        FileName = NormalizeRequiredText(
            fileName,
            nameof(fileName),
            255);
    }

    public void MarkProcessing()
    {
        Status = MediaAssetStatus.Processing;
        FailureReason = null;
    }

    public void MarkReady(
        int? width,
        int? height,
        TimeSpan? duration)
    {
        Width = ValidateDimension(width, nameof(width));
        Height = ValidateDimension(height, nameof(height));
        Duration = ValidateDuration(duration);

        Status = MediaAssetStatus.Ready;
        FailureReason = null;
    }

    public void MarkFailed(string failureReason)
    {
        FailureReason = NormalizeRequiredText(
            failureReason,
            nameof(failureReason),
            4_000);

        Status = MediaAssetStatus.Failed;
    }

    public void Archive()
    {
        Status = MediaAssetStatus.Archived;
    }

    private static string NormalizeChecksum(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            64).ToLowerInvariant();

        if (normalized.Length != 64 ||
            normalized.Any(
                character =>
                    !char.IsDigit(character) &&
                    character is < 'a' or > 'f'))
        {
            throw new DomainException(
                "SHA-256 checksum must contain exactly 64 hexadecimal characters.");
        }

        return normalized;
    }

    private static int? ValidateDimension(
        int? value,
        string parameterName)
    {
        if (!value.HasValue)
        {
            return null;
        }

        if (value.Value <= 0 || value.Value > 32_768)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                "Media dimension must be between 1 and 32,768 pixels.");
        }

        return value;
    }

    private static TimeSpan? ValidateDuration(TimeSpan? value)
    {
        if (!value.HasValue)
        {
            return null;
        }

        if (value.Value <= TimeSpan.Zero)
        {
            throw new DomainException(
                "Media duration must be greater than zero.");
        }

        return value;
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

public enum MediaAssetStatus
{
    Processing = 0,
    Ready = 1,
    Failed = 2,
    Archived = 3
}