using Microsoft.AspNetCore.Authorization;

namespace Noviq.Rtg.Infrastructure.Authorization;

public sealed record PermissionRequirement(
    string Permission)
    : IAuthorizationRequirement;