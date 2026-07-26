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