namespace Noviq.Rtg.Application.UserManagement;

public sealed record UserDetails(
    Guid Id,
    string UserName,
    string DisplayName,
    string? Email,
    bool IsActive,
    bool IsDeleted,
    bool MustChangePassword,
    int FailedLoginCount,
    DateTimeOffset? LockedUntilUtc,
    DateTimeOffset? LastLoginAtUtc,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    IReadOnlyList<string> Roles);
