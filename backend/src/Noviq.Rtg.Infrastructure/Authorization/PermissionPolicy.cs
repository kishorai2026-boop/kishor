namespace Noviq.Rtg.Infrastructure.Authorization;

public static class PermissionPolicy
{
    public const string Prefix = "permission:";
    public const string PermissionClaimType = "permission";

    public static string For(
        string permission)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            permission);

        return string.Concat(
            Prefix,
            permission.Trim());
    }

    public static bool TryGetPermission(
        string policyName,
        out string permission)
    {
        permission = string.Empty;

        if (string.IsNullOrWhiteSpace(policyName) ||
            !policyName.StartsWith(
                Prefix,
                StringComparison.Ordinal))
        {
            return false;
        }

        permission = policyName[Prefix.Length..]
            .Trim();

        return permission.Length > 0;
    }
}