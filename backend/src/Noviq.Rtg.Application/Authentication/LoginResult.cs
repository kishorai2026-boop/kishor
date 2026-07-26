namespace Noviq.Rtg.Application.Authentication;

public sealed record LoginResult(
    bool Succeeded,
    string? AccessToken,
    DateTimeOffset? ExpiresAtUtc,
    CurrentUser? User,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static LoginResult Success(
        string accessToken,
        DateTimeOffset expiresAtUtc,
        CurrentUser user) =>
        new(true, accessToken, expiresAtUtc, user, null, null);

    public static LoginResult Failure(
        string errorCode,
        string errorMessage) =>
        new(false, null, null, null, errorCode, errorMessage);
}