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