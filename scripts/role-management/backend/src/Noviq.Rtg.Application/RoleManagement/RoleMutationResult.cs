namespace Noviq.Rtg.Application.RoleManagement;

public sealed record RoleMutationResult(
    bool Succeeded,
    RoleDetails? Role,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static RoleMutationResult Success(
        RoleDetails role) =>
        new(true, role, null, null);

    public static RoleMutationResult Failure(
        string errorCode,
        string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}
