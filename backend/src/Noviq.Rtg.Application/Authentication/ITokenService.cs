namespace Noviq.Rtg.Application.Authentication;

public interface ITokenService
{
    TokenResult CreateAccessToken(CurrentUser user);
}

public sealed record TokenResult(
    string AccessToken,
    DateTimeOffset ExpiresAtUtc);