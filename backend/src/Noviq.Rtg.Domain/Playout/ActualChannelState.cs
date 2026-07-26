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