using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Users;

/// <summary>
/// Join entity between a role and a permission.
/// </summary>
public sealed class RolePermission : Entity
{
    private RolePermission()
    {
    }

    public RolePermission(
        Guid roleId,
        Guid permissionId,
        DateTimeOffset grantedAtUtc,
        Guid? grantedByUserId)
    {
        if (roleId == Guid.Empty)
        {
            throw new ArgumentException(
                "Role identifier cannot be empty.",
                nameof(roleId));
        }

        if (permissionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Permission identifier cannot be empty.",
                nameof(permissionId));
        }

        if (grantedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Granted timestamp must use the UTC offset.",
                nameof(grantedAtUtc));
        }

        RoleId = roleId;
        PermissionId = permissionId;
        GrantedAtUtc = grantedAtUtc;
        GrantedByUserId =
            grantedByUserId == Guid.Empty
                ? null
                : grantedByUserId;
    }

    public Guid RoleId { get; private set; }

    public Guid PermissionId { get; private set; }

    public DateTimeOffset GrantedAtUtc { get; private set; }

    public Guid? GrantedByUserId { get; private set; }
}