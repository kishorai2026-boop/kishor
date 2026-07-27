using Noviq.Rtg.Domain.Common;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Domain.Tests;

public sealed class RoleTests
{
    [Fact]
    public void SystemRole_CannotBeDeactivated()
    {
        var role = new Role(
            "administrator",
            "Administrator",
            isSystemRole: true);

        Assert.Throws<DomainException>(
            role.Deactivate);
    }

    [Fact]
    public void AddPermission_IsIdempotent()
    {
        var role = new Role(
            "operator",
            "Operator");

        var permissionId = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;

        role.AddPermission(
            permissionId,
            now,
            null);

        role.AddPermission(
            permissionId,
            now,
            null);

        Assert.Single(role.RolePermissions);
        Assert.True(role.HasPermission(permissionId));
    }

    [Fact]
    public void RemovePermission_RemovesAssignment()
    {
        var role = new Role(
            "operator",
            "Operator");

        var permissionId = Guid.NewGuid();

        role.AddPermission(
            permissionId,
            DateTimeOffset.UtcNow,
            null);

        role.RemovePermission(permissionId);

        Assert.False(role.HasPermission(permissionId));
    }
}
