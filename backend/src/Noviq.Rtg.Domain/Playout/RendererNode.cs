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