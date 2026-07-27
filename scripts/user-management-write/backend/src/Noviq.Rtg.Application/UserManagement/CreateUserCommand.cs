namespace Noviq.Rtg.Application.UserManagement;

public sealed record CreateUserCommand(
    string UserName,
    string DisplayName,
    string Password,
    string? Email,
    IReadOnlyCollection<Guid>? RoleIds);
