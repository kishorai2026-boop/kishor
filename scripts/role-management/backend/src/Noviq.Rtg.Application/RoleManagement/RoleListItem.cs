namespace Noviq.Rtg.Application.RoleManagement;

public sealed record RoleListItem(
    Guid Id,
    string Name,
    string DisplayName,
    string? Description,
    bool IsSystemRole,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    int PermissionCount);
