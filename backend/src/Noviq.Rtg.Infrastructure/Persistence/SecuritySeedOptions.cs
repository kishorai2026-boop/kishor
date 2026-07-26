namespace Noviq.Rtg.Infrastructure.Persistence;

public sealed class SecuritySeedOptions
{
    public const string SectionName = "SecuritySeed";

    public bool Enabled { get; init; }
    public string AdminUserName { get; init; } = "admin";
    public string AdminDisplayName { get; init; } = "System Administrator";
    public string? AdminEmail { get; init; }
    public string AdminPassword { get; init; } = string.Empty;
}