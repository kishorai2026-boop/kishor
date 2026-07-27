namespace Noviq.Rtg.Application.UserManagement;

public sealed record UserMutationResult(
    bool Succeeded,
    UserDetails? User,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static UserMutationResult Success(UserDetails user) =>
        new(true, user, null, null);

    public static UserMutationResult Failure(
        string errorCode,
        string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}
