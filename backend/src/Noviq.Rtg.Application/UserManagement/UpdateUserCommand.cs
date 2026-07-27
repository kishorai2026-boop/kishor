namespace Noviq.Rtg.Application.UserManagement;

public sealed record UpdateUserCommand(
    string DisplayName,
    string? Email);
