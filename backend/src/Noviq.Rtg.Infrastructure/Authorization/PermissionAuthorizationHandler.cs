using Microsoft.AspNetCore.Authorization;

namespace Noviq.Rtg.Infrastructure.Authorization;

public sealed class PermissionAuthorizationHandler
    : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);

        if (context.User.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        var hasPermission = context.User.Claims.Any(
            claim =>
                string.Equals(
                    claim.Type,
                    PermissionPolicy.PermissionClaimType,
                    StringComparison.Ordinal) &&
                string.Equals(
                    claim.Value,
                    requirement.Permission,
                    StringComparison.Ordinal));

        if (hasPermission)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}