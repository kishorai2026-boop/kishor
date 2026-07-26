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

Write-SourceFile "Channels\OutputType.cs" @'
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
'@

Write-SourceFile "Channels\VideoFormat.cs" @'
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
'@

Write-SourceFile "Channels\OutputProfile.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Channels;

/// <summary>
/// Describes one configured output destination for a channel.
/// </summary>
public sealed class OutputProfile : AuditableEntity
{
    private OutputProfile()
    {
        Name = string.Empty;
        VideoFormat = null!;
        ConfigurationJson = "{}";
    }

    public OutputProfile(
        Guid channelId,
        string name,
        OutputType outputType,
        VideoFormat videoFormat,
        string configurationJson,
        bool isPrimary = false)
    {
        if (channelId == Guid.Empty)
        {
            throw new ArgumentException(
                "Channel identifier cannot be empty.",
                nameof(channelId));
        }

        ChannelId = channelId;
        Name = NormalizeRequiredText(name, nameof(name), 150);
        OutputType = outputType;
        VideoFormat = videoFormat ??
                      throw new ArgumentNullException(
                          nameof(videoFormat));

        ConfigurationJson = NormalizeJson(configurationJson);
        IsPrimary = isPrimary;
        IsEnabled = true;
    }

    public Guid ChannelId { get; private set; }

    public string Name { get; private set; }

    public OutputType OutputType { get; private set; }

    public VideoFormat VideoFormat { get; private set; }

    public string ConfigurationJson { get; private set; }

    public bool IsPrimary { get; private set; }

    public bool IsEnabled { get; private set; }

    public void Update(
        string name,
        OutputType outputType,
        VideoFormat videoFormat,
        string configurationJson)
    {
        Name = NormalizeRequiredText(name, nameof(name), 150);
        OutputType = outputType;
        VideoFormat = videoFormat ??
                      throw new ArgumentNullException(
                          nameof(videoFormat));

        ConfigurationJson = NormalizeJson(configurationJson);
    }

    internal void MarkPrimary()
    {
        IsPrimary = true;
    }

    internal void ClearPrimary()
    {
        IsPrimary = false;
    }

    public void Enable()
    {
        IsEnabled = true;
    }

    public void Disable()
    {
        IsEnabled = false;
        IsPrimary = false;
    }

    private static string NormalizeJson(string value)
    {
        return NormalizeRequiredText(
            value,
            nameof(value),
            250_000);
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

Write-SourceFile "Channels\Channel.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Channels;

/// <summary>
/// Aggregate root representing a logical broadcast graphics channel.
/// </summary>
public sealed class Channel : AuditableEntity
{
    private readonly List<OutputProfile> _outputProfiles = [];

    private Channel()
    {
        Name = string.Empty;
        Key = string.Empty;
    }

    public Channel(
        string name,
        string key,
        string? description = null)
    {
        Name = NormalizeRequiredText(name, nameof(name), 150);
        Key = NormalizeKey(key);
        Description = NormalizeOptionalText(description, 2_000);
        IsEnabled = true;
    }

    public string Name { get; private set; }

    public string Key { get; private set; }

    public string? Description { get; private set; }

    public bool IsEnabled { get; private set; }

    public Guid? AssignedRendererNodeId { get; private set; }

    public IReadOnlyCollection<OutputProfile> OutputProfiles =>
        _outputProfiles.AsReadOnly();

    public OutputProfile? PrimaryOutput =>
        _outputProfiles.SingleOrDefault(
            profile => profile.IsPrimary);

    public void UpdateDetails(
        string name,
        string? description)
    {
        Name = NormalizeRequiredText(name, nameof(name), 150);
        Description = NormalizeOptionalText(description, 2_000);
    }

    public OutputProfile AddOutputProfile(
        string name,
        OutputType outputType,
        VideoFormat videoFormat,
        string configurationJson,
        bool makePrimary = false)
    {
        if (_outputProfiles.Any(
                profile =>
                    string.Equals(
                        profile.Name,
                        name.Trim(),
                        StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                "An output profile with the same name already exists.");
        }

        if (_outputProfiles.Count == 0)
        {
            makePrimary = true;
        }

        if (makePrimary)
        {
            ClearPrimaryOutput();
        }

        var profile = new OutputProfile(
            Id,
            name,
            outputType,
            videoFormat,
            configurationJson,
            makePrimary);

        _outputProfiles.Add(profile);

        return profile;
    }

    public void RemoveOutputProfile(Guid outputProfileId)
    {
        var profile = GetOutputProfile(outputProfileId);
        var wasPrimary = profile.IsPrimary;

        _outputProfiles.Remove(profile);

        if (wasPrimary)
        {
            var replacement = _outputProfiles
                .FirstOrDefault(candidate => candidate.IsEnabled);

            replacement?.MarkPrimary();
        }
    }

    public void SetPrimaryOutput(Guid outputProfileId)
    {
        var profile = GetOutputProfile(outputProfileId);

        if (!profile.IsEnabled)
        {
            throw new DomainException(
                "A disabled output profile cannot be made primary.");
        }

        ClearPrimaryOutput();
        profile.MarkPrimary();
    }

    public void AssignRenderer(Guid rendererNodeId)
    {
        if (rendererNodeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Renderer node identifier cannot be empty.",
                nameof(rendererNodeId));
        }

        AssignedRendererNodeId = rendererNodeId;
    }

    public void UnassignRenderer()
    {
        AssignedRendererNodeId = null;
    }

    public void Enable()
    {
        IsEnabled = true;
    }

    public void Disable()
    {
        IsEnabled = false;
    }

    private OutputProfile GetOutputProfile(Guid outputProfileId)
    {
        if (outputProfileId == Guid.Empty)
        {
            throw new ArgumentException(
                "Output profile identifier cannot be empty.",
                nameof(outputProfileId));
        }

        return _outputProfiles.SingleOrDefault(
                   profile => profile.Id == outputProfileId)
               ?? throw new DomainException(
                   "Output profile was not found.");
    }

    private void ClearPrimaryOutput()
    {
        foreach (var profile in _outputProfiles)
        {
            profile.ClearPrimary();
        }
    }

    private static string NormalizeKey(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            100).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '.' and not '-' and not '_')
            {
                throw new DomainException(
                    "Channel key may contain only letters, digits, dots, hyphens and underscores.");
            }
        }

        return normalized;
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

Write-SourceFile "Media\MediaAsset.cs" @'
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
'@

Write-SourceFile "Media\Reporter.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Media;

/// <summary>
/// Represents an editorial reporter or correspondent profile.
/// </summary>
public sealed class Reporter : AuditableEntity
{
    private Reporter()
    {
        DisplayName = string.Empty;
        Slug = string.Empty;
    }

    public Reporter(
        string displayName,
        string slug,
        string? designation = null,
        string? biography = null,
        Guid? portraitMediaAssetId = null)
    {
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Slug = NormalizeSlug(slug);
        Designation = NormalizeOptionalText(designation, 150);
        Biography = NormalizeOptionalText(biography, 5_000);
        PortraitMediaAssetId =
            portraitMediaAssetId == Guid.Empty
                ? null
                : portraitMediaAssetId;

        IsActive = true;
    }

    public string DisplayName { get; private set; }

    public string Slug { get; private set; }

    public string? Designation { get; private set; }

    public string? Biography { get; private set; }

    public Guid? PortraitMediaAssetId { get; private set; }

    public bool IsActive { get; private set; }

    public void UpdateProfile(
        string displayName,
        string? designation,
        string? biography)
    {
        DisplayName = NormalizeRequiredText(
            displayName,
            nameof(displayName),
            150);

        Designation = NormalizeOptionalText(designation, 150);
        Biography = NormalizeOptionalText(biography, 5_000);
    }

    public void SetPortrait(Guid? portraitMediaAssetId)
    {
        PortraitMediaAssetId =
            portraitMediaAssetId == Guid.Empty
                ? null
                : portraitMediaAssetId;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static string NormalizeSlug(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            150).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '-' and not '_')
            {
                throw new DomainException(
                    "Reporter slug may contain only letters, digits, hyphens and underscores.");
            }
        }

        return normalized;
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

Write-SourceFile "Audit\AuditEvent.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Audit;

/// <summary>
/// Immutable record of a security, editorial or playout operation.
/// </summary>
public sealed class AuditEvent : Entity
{
    private AuditEvent()
    {
        EventType = string.Empty;
        EntityType = string.Empty;
        DataJson = "{}";
        CorrelationId = string.Empty;
    }

    public AuditEvent(
        string eventType,
        string entityType,
        Guid? entityId,
        string dataJson,
        DateTimeOffset occurredAtUtc,
        Guid? actorUserId = null,
        string? actorName = null,
        string? correlationId = null,
        string? sourceIpAddress = null)
    {
        EnsureUtc(occurredAtUtc, nameof(occurredAtUtc));

        EventType = NormalizeKey(
            eventType,
            nameof(eventType),
            150);

        EntityType = NormalizeKey(
            entityType,
            nameof(entityType),
            150);

        EntityId = entityId == Guid.Empty ? null : entityId;
        DataJson = NormalizeRequiredText(
            dataJson,
            nameof(dataJson),
            1_000_000);

        OccurredAtUtc = occurredAtUtc;
        ActorUserId =
            actorUserId == Guid.Empty
                ? null
                : actorUserId;

        ActorName = NormalizeOptionalText(actorName, 250);

        CorrelationId = string.IsNullOrWhiteSpace(correlationId)
            ? Guid.NewGuid().ToString("N")
            : NormalizeRequiredText(
                correlationId,
                nameof(correlationId),
                150);

        SourceIpAddress =
            NormalizeOptionalText(sourceIpAddress, 64);
    }

    public string EventType { get; private set; }

    public string EntityType { get; private set; }

    public Guid? EntityId { get; private set; }

    public string DataJson { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public Guid? ActorUserId { get; private set; }

    public string? ActorName { get; private set; }

    public string CorrelationId { get; private set; }

    public string? SourceIpAddress { get; private set; }

    private static string NormalizeKey(
        string value,
        string parameterName,
        int maximumLength)
    {
        var normalized = NormalizeRequiredText(
            value,
            parameterName,
            maximumLength).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '.' and not '-' and not '_')
            {
                throw new DomainException(
                    $"{parameterName} may contain only letters, digits, dots, hyphens and underscores.");
            }
        }

        return normalized;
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

Write-Host ""
Write-Host "Channels, media and audit domain files created successfully."
Write-Host "Root: $domainRoot"