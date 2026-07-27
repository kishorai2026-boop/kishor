namespace Noviq.Rtg.Application.UserManagement;

public sealed record UserListItem(
    Guid Id,
    string UserName,
    string DisplayName,
    string? Email,
    bool IsActive,
    bool IsLocked,
    DateTimeOffset? LockedUntilUtc,
    DateTimeOffset? LastLoginAtUtc,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<string> Roles);
