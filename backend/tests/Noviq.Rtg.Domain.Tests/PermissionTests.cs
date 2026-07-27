using Noviq.Rtg.Domain.Common;
using Noviq.Rtg.Domain.Users;

namespace Noviq.Rtg.Domain.Tests;

public sealed class PermissionTests
{
    [Fact]
    public void Constructor_NormalizesName()
    {
        var permission = new Permission(
            " Users.Read ",
            "Read users");

        Assert.Equal("users.read", permission.Name);
    }

    [Theory]
    [InlineData("users read")]
    [InlineData("users/read")]
    [InlineData("users:read")]
    public void Constructor_RejectsInvalidName(
        string name)
    {
        Assert.Throws<DomainException>(
            () => new Permission(name, "Invalid"));
    }

    [Fact]
    public void UpdateDetails_TrimsValues()
    {
        var permission = new Permission(
            "users.read",
            "Read users");

        permission.UpdateDetails(
            " Updated display ",
            " Updated description ");

        Assert.Equal(
            "Updated display",
            permission.DisplayName);

        Assert.Equal(
            "Updated description",
            permission.Description);
    }
}
