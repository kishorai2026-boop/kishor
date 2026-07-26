using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Channels;

/// <summary>
/// Aggregate root representing a logical broadcast graphics channel.
/// </summary>
public sealed class Channel : AuditableEntity
{
    private readonly List<OutputProfile> _outputProfiles = [];

    private Channel()
    {
        Name = string.Empty;
        Key = string.Empty;
    }

    public Channel(
        string name,
        string key,
        string? description = null)
    {
        Name = NormalizeRequiredText(name, nameof(name), 150);
        Key = NormalizeKey(key);
        Description = NormalizeOptionalText(description, 2_000);
        IsEnabled = true;
    }

    public string Name { get; private set; }

    public string Key { get; private set; }

    public string? Description { get; private set; }

    public bool IsEnabled { get; private set; }

    public Guid? AssignedRendererNodeId { get; private set; }

    public IReadOnlyCollection<OutputProfile> OutputProfiles =>
        _outputProfiles.AsReadOnly();

    public OutputProfile? PrimaryOutput =>
        _outputProfiles.SingleOrDefault(
            profile => profile.IsPrimary);

    public void UpdateDetails(
        string name,
        string? description)
    {
        Name = NormalizeRequiredText(name, nameof(name), 150);
        Description = NormalizeOptionalText(description, 2_000);
    }

    public OutputProfile AddOutputProfile(
        string name,
        OutputType outputType,
        VideoFormat videoFormat,
        string configurationJson,
        bool makePrimary = false)
    {
        if (_outputProfiles.Any(
                profile =>
                    string.Equals(
                        profile.Name,
                        name.Trim(),
                        StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException(
                "An output profile with the same name already exists.");
        }

        if (_outputProfiles.Count == 0)
        {
            makePrimary = true;
        }

        if (makePrimary)
        {
            ClearPrimaryOutput();
        }

        var profile = new OutputProfile(
            Id,
            name,
            outputType,
            videoFormat,
            configurationJson,
            makePrimary);

        _outputProfiles.Add(profile);

        return profile;
    }

    public void RemoveOutputProfile(Guid outputProfileId)
    {
        var profile = GetOutputProfile(outputProfileId);
        var wasPrimary = profile.IsPrimary;

        _outputProfiles.Remove(profile);

        if (wasPrimary)
        {
            var replacement = _outputProfiles
                .FirstOrDefault(candidate => candidate.IsEnabled);

            replacement?.MarkPrimary();
        }
    }

    public void SetPrimaryOutput(Guid outputProfileId)
    {
        var profile = GetOutputProfile(outputProfileId);

        if (!profile.IsEnabled)
        {
            throw new DomainException(
                "A disabled output profile cannot be made primary.");
        }

        ClearPrimaryOutput();
        profile.MarkPrimary();
    }

    public void AssignRenderer(Guid rendererNodeId)
    {
        if (rendererNodeId == Guid.Empty)
        {
            throw new ArgumentException(
                "Renderer node identifier cannot be empty.",
                nameof(rendererNodeId));
        }

        AssignedRendererNodeId = rendererNodeId;
    }

    public void UnassignRenderer()
    {
        AssignedRendererNodeId = null;
    }

    public void Enable()
    {
        IsEnabled = true;
    }

    public void Disable()
    {
        IsEnabled = false;
    }

    private OutputProfile GetOutputProfile(Guid outputProfileId)
    {
        if (outputProfileId == Guid.Empty)
        {
            throw new ArgumentException(
                "Output profile identifier cannot be empty.",
                nameof(outputProfileId));
        }

        return _outputProfiles.SingleOrDefault(
                   profile => profile.Id == outputProfileId)
               ?? throw new DomainException(
                   "Output profile was not found.");
    }

    private void ClearPrimaryOutput()
    {
        foreach (var profile in _outputProfiles)
        {
            profile.ClearPrimary();
        }
    }

    private static string NormalizeKey(string value)
    {
        var normalized = NormalizeRequiredText(
            value,
            nameof(value),
            100).ToLowerInvariant();

        foreach (var character in normalized)
        {
            if (!char.IsLetterOrDigit(character) &&
                character is not '.' and not '-' and not '_')
            {
                throw new DomainException(
                    "Channel key may contain only letters, digits, dots, hyphens and underscores.");
            }
        }

        return normalized;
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