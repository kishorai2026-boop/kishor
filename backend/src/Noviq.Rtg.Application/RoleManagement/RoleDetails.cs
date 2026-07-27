namespace Noviq.Rtg.Application.RoleManagement;

public sealed record RoleDetails(
    Guid Id,
    string Name,
    string DisplayName,
    string? Description,
    bool IsSystemRole,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    IReadOnlyList<PermissionListItem> Permissions);
