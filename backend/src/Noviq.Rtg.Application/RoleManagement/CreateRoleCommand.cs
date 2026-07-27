namespace Noviq.Rtg.Application.RoleManagement;

public sealed record CreateRoleCommand(
    string Name,
    string DisplayName,
    string? Description,
    IReadOnlyCollection<Guid>? PermissionIds);
