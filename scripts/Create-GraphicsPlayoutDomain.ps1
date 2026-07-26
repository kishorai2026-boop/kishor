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

Write-SourceFile "Graphics\BusType.cs" @'
namespace Noviq.Rtg.Domain.Graphics;

/// <summary>
/// Identifies the logical output bus where a graphics layer is rendered.
/// </summary>
public enum BusType
{
    Program = 0,
    Preview = 1,
    Aux = 2
}
'@

Write-SourceFile "Graphics\LayerState.cs" @'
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
'@

Write-SourceFile "Graphics\TemplateVersion.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Graphics;

/// <summary>
/// Immutable published or draft revision of a graphics template.
/// </summary>
public sealed class TemplateVersion : Entity
{
    private TemplateVersion()
    {
        Markup = string.Empty;
        SchemaJson = string.Empty;
    }

    internal TemplateVersion(
        Guid graphicsTemplateId,
        int versionNumber,
        string markup,
        string schemaJson,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? changeNote)
    {
        if (graphicsTemplateId == Guid.Empty)
        {
            throw new ArgumentException(
                "Graphics template identifier cannot be empty.",
                nameof(graphicsTemplateId));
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

        GraphicsTemplateId = graphicsTemplateId;
        VersionNumber = versionNumber;
        Markup = NormalizeRequiredText(
            markup,
            nameof(markup),
            1_000_000);

        SchemaJson = NormalizeRequiredText(
            schemaJson,
            nameof(schemaJson),
            250_000);

        CreatedAtUtc = createdAtUtc;
        CreatedByUserId = createdByUserId;
        ChangeNote = NormalizeOptionalText(changeNote, 1_000);
    }

    public Guid GraphicsTemplateId { get; private set; }

    public int VersionNumber { get; private set; }

    public string Markup { get; private set; }

    public string SchemaJson { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public string? ChangeNote { get; private set; }

    public bool IsPublished { get; private set; }

    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public Guid? PublishedByUserId { get; private set; }

    internal void Publish(
        DateTimeOffset publishedAtUtc,
        Guid publishedByUserId)
    {
        EnsureUtc(publishedAtUtc, nameof(publishedAtUtc));

        if (publishedByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Publisher identifier cannot be empty.",
                nameof(publishedByUserId));
        }

        if (IsPublished)
        {
            return;
        }

        PublishedAtUtc = publishedAtUtc;
        PublishedByUserId = publishedByUserId;
        IsPublished = true;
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

Write-SourceFile "Graphics\GraphicsTemplate.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Graphics;

/// <summary>
/// Aggregate root for a versioned real-time graphics template.
/// </summary>
public sealed class GraphicsTemplate : AuditableEntity
{
    private readonly List<TemplateVersion> _versions = [];

    private GraphicsTemplate()
    {
        Name = string.Empty;
        EngineKey = string.Empty;
    }

    public GraphicsTemplate(
        string name,
        string engineKey,
        string markup,
        string schemaJson,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? description = null)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Creator identifier cannot be empty.",
                nameof(createdByUserId));
        }

        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        Name = NormalizeRequiredText(name, nameof(name), 200);
        EngineKey = NormalizeEngineKey(engineKey);
        Description = NormalizeOptionalText(description, 2_000);
        IsActive = true;

        AddVersion(
            markup,
            schemaJson,
            createdAtUtc,
            createdByUserId,
            "Initial template version");
    }

    public string Name { get; private set; }

    public string EngineKey { get; private set; }

    public string? Description { get; private set; }

    public bool IsActive { get; private set; }

    public int CurrentVersionNumber { get; private set; }

    public int? PublishedVersionNumber { get; private set; }

    public IReadOnlyCollection<TemplateVersion> Versions =>
        _versions
            .OrderBy(version => version.VersionNumber)
            .ToList()
            .AsReadOnly();

    public TemplateVersion CurrentVersion =>
        _versions.Single(
            version =>
                version.VersionNumber == CurrentVersionNumber);

    public TemplateVersion? PublishedVersion =>
        PublishedVersionNumber.HasValue
            ? _versions.Single(
                version =>
                    version.VersionNumber ==
                    PublishedVersionNumber.Value)
            : null;

    public void UpdateDetails(
        string name,
        string? description)
    {
        Name = NormalizeRequiredText(name, nameof(name), 200);
        Description = NormalizeOptionalText(description, 2_000);
    }

    public TemplateVersion CreateVersion(
        string markup,
        string schemaJson,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? changeNote = null)
    {
        return AddVersion(
            markup,
            schemaJson,
            createdAtUtc,
            createdByUserId,
            changeNote);
    }

    public void PublishVersion(
        int versionNumber,
        DateTimeOffset publishedAtUtc,
        Guid publishedByUserId)
    {
        var version = _versions.SingleOrDefault(
            item => item.VersionNumber == versionNumber);

        if (version is null)
        {
            throw new DomainException(
                "Template version was not found.");
        }

        version.Publish(
            publishedAtUtc,
            publishedByUserId);

        PublishedVersionNumber = versionNumber;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private TemplateVersion AddVersion(
        string markup,
        string schemaJson,
        DateTimeOffset createdAtUtc,
        Guid createdByUserId,
        string? changeNote)
    {
        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException(
                "Creator identifier cannot be empty.",
                nameof(createdByUserId));
        }

        var versionNumber = _versions.Count + 1;

        var version = new TemplateVersion(
            Id,
            versionNumber,
            markup,
            schemaJson,
            createdAtUtc,
            createdByUserId,
            changeNote);

        _versions.Add(version);
        CurrentVersionNumber = versionNumber;

        return version;
    }

    private static string NormalizeEngineKey(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            150).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '.' and not '-' and not '_')
            {
                throw new DomainException(
                    "Engine key may contain only letters, digits, dots, hyphens and underscores.");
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

Write-SourceFile "Graphics\GraphicsLayer.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Graphics;

/// <summary>
/// Represents one logical graphics layer on a renderer channel.
/// </summary>
public sealed class GraphicsLayer : AuditableEntity
{
    private GraphicsLayer()
    {
        Name = string.Empty;
        DataJson = "{}";
    }

    public GraphicsLayer(
        Guid channelId,
        int layerNumber,
        string name,
        BusType busType)
    {
        if (channelId == Guid.Empty)
        {
            throw new ArgumentException(
                "Channel identifier cannot be empty.",
                nameof(channelId));
        }

        if (layerNumber < 0 || layerNumber > 999)
        {
            throw new ArgumentOutOfRangeException(
                nameof(layerNumber),
                "Layer number must be between 0 and 999.");
        }

        ChannelId = channelId;
        LayerNumber = layerNumber;
        Name = NormalizeRequiredText(name, nameof(name), 150);
        BusType = busType;
        State = LayerState.Empty;
        DataJson = "{}";
    }

    public Guid ChannelId { get; private set; }

    public int LayerNumber { get; private set; }

    public string Name { get; private set; }

    public BusType BusType { get; private set; }

    public LayerState State { get; private set; }

    public Guid? LoadedTemplateId { get; private set; }

    public int? LoadedTemplateVersion { get; private set; }

    public string DataJson { get; private set; }

    public string? LastError { get; private set; }

    public long Revision { get; private set; }

    public DateTimeOffset? LastStateChangeUtc { get; private set; }

    public void Load(
        Guid templateId,
        int templateVersion,
        string dataJson,
        DateTimeOffset changedAtUtc)
    {
        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        if (templateId == Guid.Empty)
        {
            throw new ArgumentException(
                "Template identifier cannot be empty.",
                nameof(templateId));
        }

        if (templateVersion <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(templateVersion),
                "Template version must be greater than zero.");
        }

        LoadedTemplateId = templateId;
        LoadedTemplateVersion = templateVersion;
        DataJson = NormalizeJson(dataJson);
        State = LayerState.Loaded;
        LastError = null;

        AdvanceRevision(changedAtUtc);
    }

    public void TakeOnAir(DateTimeOffset changedAtUtc)
    {
        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        if (State != LayerState.Loaded)
        {
            throw new DomainException(
                "Only a loaded graphics layer can be taken on air.");
        }

        State = LayerState.OnAir;
        AdvanceRevision(changedAtUtc);
    }

    public void UpdateData(
        string dataJson,
        DateTimeOffset changedAtUtc)
    {
        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        if (State is LayerState.Empty or LayerState.Error)
        {
            throw new DomainException(
                "An empty or failed graphics layer cannot be updated.");
        }

        DataJson = NormalizeJson(dataJson);
        State = LayerState.Updating;

        AdvanceRevision(changedAtUtc);
    }

    public void ConfirmUpdated(DateTimeOffset changedAtUtc)
    {
        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        if (State != LayerState.Updating)
        {
            throw new DomainException(
                "Layer is not waiting for an update confirmation.");
        }

        State = LayerState.OnAir;
        AdvanceRevision(changedAtUtc);
    }

    public void BeginClear(DateTimeOffset changedAtUtc)
    {
        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        if (State == LayerState.Empty)
        {
            return;
        }

        State = LayerState.Clearing;
        AdvanceRevision(changedAtUtc);
    }

    public void ConfirmCleared(DateTimeOffset changedAtUtc)
    {
        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        LoadedTemplateId = null;
        LoadedTemplateVersion = null;
        DataJson = "{}";
        LastError = null;
        State = LayerState.Empty;

        AdvanceRevision(changedAtUtc);
    }

    public void MarkError(
        string error,
        DateTimeOffset changedAtUtc)
    {
        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        LastError = NormalizeRequiredText(
            error,
            nameof(error),
            4_000);

        State = LayerState.Error;
        AdvanceRevision(changedAtUtc);
    }

    private void AdvanceRevision(DateTimeOffset changedAtUtc)
    {
        Revision++;
        LastStateChangeUtc = changedAtUtc;
    }

    private static string NormalizeJson(string value)
    {
        return NormalizeRequiredText(
            value,
            nameof(value),
            500_000);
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

Write-SourceFile "Playout\PlayoutCommand.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Playout;

/// <summary>
/// Durable command issued to a renderer or playout node.
/// </summary>
public sealed class PlayoutCommand : AuditableEntity
{
    private PlayoutCommand()
    {
        CommandType = string.Empty;
        PayloadJson = "{}";
        CorrelationId = string.Empty;
    }

    public PlayoutCommand(
        Guid channelId,
        Guid rendererNodeId,
        string commandType,
        string payloadJson,
        string correlationId,
        DateTimeOffset createdAtUtc,
        Guid? issuedByUserId = null)
    {
        if (channelId == Guid.Empty)
        {
            throw new ArgumentException(
                "Channel identifier cannot be empty.",
                nameof(channelId));
        }

        if (rendererNodeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Renderer node identifier cannot be empty.",
                nameof(rendererNodeId));
        }

        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        ChannelId = channelId;
        RendererNodeId = rendererNodeId;
        CommandType = NormalizeRequiredText(
            commandType,
            nameof(commandType),
            150);

        PayloadJson = NormalizeRequiredText(
            payloadJson,
            nameof(payloadJson),
            500_000);

        CorrelationId = NormalizeRequiredText(
            correlationId,
            nameof(correlationId),
            150);

        IssuedByUserId =
            issuedByUserId == Guid.Empty
                ? null
                : issuedByUserId;

        Status = PlayoutCommandStatus.Pending;
        CreatedCommandAtUtc = createdAtUtc;
    }

    public Guid ChannelId { get; private set; }

    public Guid RendererNodeId { get; private set; }

    public string CommandType { get; private set; }

    public string PayloadJson { get; private set; }

    public string CorrelationId { get; private set; }

    public Guid? IssuedByUserId { get; private set; }

    public PlayoutCommandStatus Status { get; private set; }

    public DateTimeOffset CreatedCommandAtUtc { get; private set; }

    public DateTimeOffset? DispatchedAtUtc { get; private set; }

    public int DispatchAttemptCount { get; private set; }

    public string? LastDispatchError { get; private set; }

    public void MarkDispatched(DateTimeOffset dispatchedAtUtc)
    {
        EnsureUtc(dispatchedAtUtc, nameof(dispatchedAtUtc));

        if (Status is PlayoutCommandStatus.Acknowledged or
            PlayoutCommandStatus.Failed)
        {
            throw new DomainException(
                "A completed playout command cannot be dispatched again.");
        }

        Status = PlayoutCommandStatus.Dispatched;
        DispatchedAtUtc = dispatchedAtUtc;
        DispatchAttemptCount++;
        LastDispatchError = null;
    }

    public void RecordDispatchFailure(
        string error,
        DateTimeOffset attemptedAtUtc)
    {
        EnsureUtc(attemptedAtUtc, nameof(attemptedAtUtc));

        if (Status is PlayoutCommandStatus.Acknowledged or
            PlayoutCommandStatus.Failed)
        {
            throw new DomainException(
                "A completed playout command cannot be retried.");
        }

        Status = PlayoutCommandStatus.Pending;
        DispatchAttemptCount++;
        LastDispatchError = NormalizeRequiredText(
            error,
            nameof(error),
            4_000);
    }

    public void MarkAcknowledged()
    {
        if (Status != PlayoutCommandStatus.Dispatched)
        {
            throw new DomainException(
                "Only a dispatched command can be acknowledged.");
        }

        Status = PlayoutCommandStatus.Acknowledged;
    }

    public void MarkFailed(string error)
    {
        LastDispatchError = NormalizeRequiredText(
            error,
            nameof(error),
            4_000);

        Status = PlayoutCommandStatus.Failed;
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

public enum PlayoutCommandStatus
{
    Pending = 0,
    Dispatched = 1,
    Acknowledged = 2,
    Failed = 3
}
'@

Write-SourceFile "Playout\CommandAcknowledgement.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Playout;

/// <summary>
/// Records the renderer response to a dispatched playout command.
/// </summary>
public sealed class CommandAcknowledgement : Entity
{
    private CommandAcknowledgement()
    {
        CorrelationId = string.Empty;
    }

    public CommandAcknowledgement(
        Guid playoutCommandId,
        Guid rendererNodeId,
        string correlationId,
        bool succeeded,
        DateTimeOffset acknowledgedAtUtc,
        string? message = null)
    {
        if (playoutCommandId == Guid.Empty)
        {
            throw new ArgumentException(
                "Playout command identifier cannot be empty.",
                nameof(playoutCommandId));
        }

        if (rendererNodeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Renderer node identifier cannot be empty.",
                nameof(rendererNodeId));
        }

        EnsureUtc(acknowledgedAtUtc, nameof(acknowledgedAtUtc));

        PlayoutCommandId = playoutCommandId;
        RendererNodeId = rendererNodeId;
        CorrelationId = NormalizeRequiredText(
            correlationId,
            nameof(correlationId),
            150);

        Succeeded = succeeded;
        AcknowledgedAtUtc = acknowledgedAtUtc;
        Message = NormalizeOptionalText(message, 4_000);
    }

    public Guid PlayoutCommandId { get; private set; }

    public Guid RendererNodeId { get; private set; }

    public string CorrelationId { get; private set; }

    public bool Succeeded { get; private set; }

    public DateTimeOffset AcknowledgedAtUtc { get; private set; }

    public string? Message { get; private set; }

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

Write-SourceFile "Playout\DesiredChannelState.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Playout;

/// <summary>
/// Server-authoritative state that a renderer channel is expected to reach.
/// </summary>
public sealed class DesiredChannelState : AuditableEntity
{
    private DesiredChannelState()
    {
        StateJson = "{}";
    }

    public DesiredChannelState(
        Guid channelId,
        string stateJson,
        long revision,
        DateTimeOffset changedAtUtc,
        Guid? changedByUserId)
    {
        if (channelId == Guid.Empty)
        {
            throw new ArgumentException(
                "Channel identifier cannot be empty.",
                nameof(channelId));
        }

        if (revision < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(revision),
                "Revision cannot be negative.");
        }

        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        ChannelId = channelId;
        StateJson = NormalizeStateJson(stateJson);
        Revision = revision;
        ChangedAtUtc = changedAtUtc;
        ChangedByUserId =
            changedByUserId == Guid.Empty
                ? null
                : changedByUserId;
    }

    public Guid ChannelId { get; private set; }

    public string StateJson { get; private set; }

    public long Revision { get; private set; }

    public DateTimeOffset ChangedAtUtc { get; private set; }

    public Guid? ChangedByUserId { get; private set; }

    public void Replace(
        string stateJson,
        long expectedRevision,
        DateTimeOffset changedAtUtc,
        Guid? changedByUserId)
    {
        EnsureUtc(changedAtUtc, nameof(changedAtUtc));

        if (expectedRevision != Revision)
        {
            throw new DomainException(
                "Desired channel state revision conflict.");
        }

        StateJson = NormalizeStateJson(stateJson);
        Revision++;
        ChangedAtUtc = changedAtUtc;
        ChangedByUserId =
            changedByUserId == Guid.Empty
                ? null
                : changedByUserId;
    }

    private static string NormalizeStateJson(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "State JSON cannot be empty.",
                nameof(value));
        }

        var normalized = value.Trim();

        if (normalized.Length > 2_000_000)
        {
            throw new DomainException(
                "Desired channel state cannot exceed 2,000,000 characters.");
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
}
'@

Write-SourceFile "Playout\ActualChannelState.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Playout;

/// <summary>
/// Last channel state reported by a renderer node.
/// </summary>
public sealed class ActualChannelState : AuditableEntity
{
    private ActualChannelState()
    {
        StateJson = "{}";
    }

    public ActualChannelState(
        Guid channelId,
        Guid rendererNodeId,
        string stateJson,
        long revision,
        DateTimeOffset reportedAtUtc)
    {
        if (channelId == Guid.Empty)
        {
            throw new ArgumentException(
                "Channel identifier cannot be empty.",
                nameof(channelId));
        }

        if (rendererNodeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Renderer node identifier cannot be empty.",
                nameof(rendererNodeId));
        }

        if (revision < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(revision),
                "Revision cannot be negative.");
        }

        EnsureUtc(reportedAtUtc, nameof(reportedAtUtc));

        ChannelId = channelId;
        RendererNodeId = rendererNodeId;
        StateJson = NormalizeStateJson(stateJson);
        Revision = revision;
        ReportedAtUtc = reportedAtUtc;
    }

    public Guid ChannelId { get; private set; }

    public Guid RendererNodeId { get; private set; }

    public string StateJson { get; private set; }

    public long Revision { get; private set; }

    public DateTimeOffset ReportedAtUtc { get; private set; }

    public bool IsSynchronizedWith(long desiredRevision)
    {
        return Revision == desiredRevision;
    }

    public void ApplyReport(
        Guid rendererNodeId,
        string stateJson,
        long revision,
        DateTimeOffset reportedAtUtc)
    {
        if (rendererNodeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Renderer node identifier cannot be empty.",
                nameof(rendererNodeId));
        }

        if (revision < Revision)
        {
            throw new DomainException(
                "An older renderer state revision cannot replace a newer revision.");
        }

        EnsureUtc(reportedAtUtc, nameof(reportedAtUtc));

        RendererNodeId = rendererNodeId;
        StateJson = NormalizeStateJson(stateJson);
        Revision = revision;
        ReportedAtUtc = reportedAtUtc;
    }

    private static string NormalizeStateJson(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException(
                "State JSON cannot be empty.",
                nameof(value));
        }

        var normalized = value.Trim();

        if (normalized.Length > 2_000_000)
        {
            throw new DomainException(
                "Actual channel state cannot exceed 2,000,000 characters.");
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
}
'@

Write-SourceFile "Playout\RendererNode.cs" @'
using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Playout;

/// <summary>
/// Represents a registered renderer process capable of executing playout commands.
/// </summary>
public sealed class RendererNode : AuditableEntity
{
    private RendererNode()
    {
        Name = string.Empty;
        MachineName = string.Empty;
        InstanceKey = string.Empty;
        CapabilitiesJson = "{}";
    }

    public RendererNode(
        string name,
        string machineName,
        string instanceKey,
        string capabilitiesJson)
    {
        Name = NormalizeRequiredText(name, nameof(name), 150);
        MachineName = NormalizeRequiredText(
            machineName,
            nameof(machineName),
            255);

        InstanceKey = NormalizeInstanceKey(instanceKey);
        CapabilitiesJson = NormalizeRequiredText(
            capabilitiesJson,
            nameof(capabilitiesJson),
            250_000);

        Status = RendererNodeStatus.Offline;
        IsEnabled = true;
    }

    public string Name { get; private set; }

    public string MachineName { get; private set; }

    public string InstanceKey { get; private set; }

    public string CapabilitiesJson { get; private set; }

    public RendererNodeStatus Status { get; private set; }

    public bool IsEnabled { get; private set; }

    public DateTimeOffset? ConnectedAtUtc { get; private set; }

    public DateTimeOffset? LastHeartbeatUtc { get; private set; }

    public DateTimeOffset? DisconnectedAtUtc { get; private set; }

    public string? LastError { get; private set; }

    public void RegisterConnection(
        DateTimeOffset connectedAtUtc,
        string capabilitiesJson)
    {
        EnsureUtc(connectedAtUtc, nameof(connectedAtUtc));

        if (!IsEnabled)
        {
            throw new DomainException(
                "A disabled renderer node cannot connect.");
        }

        CapabilitiesJson = NormalizeRequiredText(
            capabilitiesJson,
            nameof(capabilitiesJson),
            250_000);

        Status = RendererNodeStatus.Online;
        ConnectedAtUtc = connectedAtUtc;
        LastHeartbeatUtc = connectedAtUtc;
        DisconnectedAtUtc = null;
        LastError = null;
    }

    public void RecordHeartbeat(DateTimeOffset heartbeatUtc)
    {
        EnsureUtc(heartbeatUtc, nameof(heartbeatUtc));

        if (Status == RendererNodeStatus.Offline)
        {
            throw new DomainException(
                "An offline renderer node cannot report a heartbeat.");
        }

        LastHeartbeatUtc = heartbeatUtc;
        Status = RendererNodeStatus.Online;
    }

    public void MarkDegraded(
        string error,
        DateTimeOffset detectedAtUtc)
    {
        EnsureUtc(detectedAtUtc, nameof(detectedAtUtc));

        LastError = NormalizeRequiredText(
            error,
            nameof(error),
            4_000);

        LastHeartbeatUtc = detectedAtUtc;
        Status = RendererNodeStatus.Degraded;
    }

    public void Disconnect(DateTimeOffset disconnectedAtUtc)
    {
        EnsureUtc(disconnectedAtUtc, nameof(disconnectedAtUtc));

        Status = RendererNodeStatus.Offline;
        DisconnectedAtUtc = disconnectedAtUtc;
    }

    public bool IsHeartbeatExpired(
        DateTimeOffset nowUtc,
        TimeSpan timeout)
    {
        EnsureUtc(nowUtc, nameof(nowUtc));

        if (timeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(
                nameof(timeout),
                "Heartbeat timeout must be greater than zero.");
        }

        return !LastHeartbeatUtc.HasValue ||
               nowUtc - LastHeartbeatUtc.Value > timeout;
    }

    public void Enable()
    {
        IsEnabled = true;
    }

    public void Disable(DateTimeOffset disabledAtUtc)
    {
        EnsureUtc(disabledAtUtc, nameof(disabledAtUtc));

        IsEnabled = false;
        Status = RendererNodeStatus.Offline;
        DisconnectedAtUtc = disabledAtUtc;
    }

    private static string NormalizeInstanceKey(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            200).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '.' and not '-' and not '_')
            {
                throw new DomainException(
                    "Instance key may contain only letters, digits, dots, hyphens and underscores.");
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
}

public enum RendererNodeStatus
{
    Offline = 0,
    Online = 1,
    Degraded = 2
}
'@

Write-Host ""
Write-Host "Graphics and playout domain files created successfully."
Write-Host "Root: $domainRoot"