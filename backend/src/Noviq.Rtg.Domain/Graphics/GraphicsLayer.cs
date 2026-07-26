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