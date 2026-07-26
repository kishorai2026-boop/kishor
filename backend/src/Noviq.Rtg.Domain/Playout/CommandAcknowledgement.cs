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