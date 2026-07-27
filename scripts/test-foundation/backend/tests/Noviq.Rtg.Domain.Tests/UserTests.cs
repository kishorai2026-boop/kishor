using Noviq.Rtg.Domain.Common;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Domain.Tests;

public sealed class UserTests
{
    [Fact]
    public void Constructor_NormalizesIdentityFields()
    {
        var user = new User(
            "operator.one",
            "Operator One",
            "test-password-hash",
            " OPERATOR@EXAMPLE.COM ");

        Assert.Equal(
            "OPERATOR.ONE",
            user.NormalizedUserName);

        Assert.Equal(
            "operator@example.com",
            user.Email);

        Assert.True(user.IsActive);
        Assert.True(user.MustChangePassword);
    }

    [Fact]
    public void InvalidEmail_IsRejected()
    {
        Assert.Throws<DomainException>(
            () => new User(
                "operator",
                "Operator",
                "hash",
                "not-an-email"));
    }

    [Fact]
    public void FailedLogins_LockAccountAtThreshold()
    {
        var user = new User(
            "operator",
            "Operator",
            "hash");

        var now = DateTimeOffset.UtcNow;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            user.RecordFailedLogin(
                now,
                maximumAttempts: 5,
                lockoutDuration:
                    TimeSpan.FromMinutes(15));
        }

        Assert.True(user.IsLocked(now));
        Assert.Equal(0, user.FailedLoginCount);
    }

    [Fact]
    public void AssignRole_IsIdempotent()
    {
        var user = new User(
            "operator",
            "Operator",
            "hash");

        var roleId = Guid.NewGuid();
        var stamp = user.SecurityStamp;

        user.AssignRole(
            roleId,
            DateTimeOffset.UtcNow,
            null);

        var changedStamp = user.SecurityStamp;

        user.AssignRole(
            roleId,
            DateTimeOffset.UtcNow,
            null);

        Assert.NotEqual(stamp, changedStamp);
        Assert.Equal(changedStamp, user.SecurityStamp);
        Assert.Single(user.UserRoles);
    }
}
