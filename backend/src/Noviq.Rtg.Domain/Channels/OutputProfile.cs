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