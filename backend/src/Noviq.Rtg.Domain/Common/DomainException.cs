namespace Noviq.Rtg.Domain.Common;

/// <summary>
/// Represents a violation of a business or domain rule.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message)
        : base(ValidateMessage(message))
    {
    }

    public DomainException(
        string message,
        Exception innerException)
        : base(ValidateMessage(message), innerException)
    {
    }

    private static string ValidateMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException(
                "Domain exception message cannot be empty.",
                nameof(message));
        }

        return message.Trim();
    }
}