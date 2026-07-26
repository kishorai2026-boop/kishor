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