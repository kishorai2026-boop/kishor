using Noviq.Rtg.Domain.Common;

namespace Noviq.Rtg.Domain.Users;

/// <summary>
/// Join entity between a user and a role.
/// </summary>
public sealed class UserRole : Entity
{
    private UserRole()
    {
    }

    public UserRole(
        Guid userId,
        Guid roleId,
        DateTimeOffset assignedAtUtc,
        Guid? assignedByUserId)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException(
                "User identifier cannot be empty.",
                nameof(userId));
        }

        if (roleId == Guid.Empty)
        {
            throw new ArgumentException(
                "Role identifier cannot be empty.",
                nameof(roleId));
        }

        if (assignedAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Assigned timestamp must use the UTC offset.",
                nameof(assignedAtUtc));
        }

        UserId = userId;
        RoleId = roleId;
        AssignedAtUtc = assignedAtUtc;
        AssignedByUserId =
            assignedByUserId == Guid.Empty
                ? null
                : assignedByUserId;
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }

    public DateTimeOffset AssignedAtUtc { get; private set; }

    public Guid? AssignedByUserId { get; private set; }
}