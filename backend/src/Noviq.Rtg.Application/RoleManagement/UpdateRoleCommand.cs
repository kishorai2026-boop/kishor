namespace Noviq.Rtg.Application.RoleManagement;

public sealed record UpdateRoleCommand(
    string DisplayName,
    string? Description);
