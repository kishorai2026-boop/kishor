namespace Noviq.Rtg.Application.RoleManagement;

public sealed record PermissionListItem(
    Guid Id,
    string Name,
    string DisplayName,
    string? Description);
