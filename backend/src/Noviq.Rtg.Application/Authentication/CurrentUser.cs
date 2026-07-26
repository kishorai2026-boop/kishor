namespace Noviq.Rtg.Application.Authentication;

public sealed record CurrentUser(
    Guid Id,
    string UserName,
    string DisplayName,
    string? Email,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions);