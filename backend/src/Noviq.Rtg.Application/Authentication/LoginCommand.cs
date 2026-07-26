namespace Noviq.Rtg.Application.Authentication;

public sealed record LoginCommand(
    string UserName,
    string Password);