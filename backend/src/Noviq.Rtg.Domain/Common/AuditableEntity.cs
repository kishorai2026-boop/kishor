namespace Noviq.Rtg.Domain.Common;

/// <summary>
/// Base type for entities that require creation, update and soft-delete metadata.
/// Timestamps are stored as UTC DateTimeOffset values.
/// </summary>
public abstract class AuditableEntity : Entity
{
    protected AuditableEntity()
    {
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    protected AuditableEntity(Guid id)
        : base(id)
    {
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public Guid? CreatedByUserId { get; private set; }

    public DateTimeOffset? UpdatedAtUtc { get; private set; }

    public Guid? UpdatedByUserId { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public Guid? DeletedByUserId { get; private set; }

    public void SetCreationAudit(
        DateTimeOffset createdAtUtc,
        Guid? createdByUserId)
    {
        EnsureUtc(createdAtUtc, nameof(createdAtUtc));

        CreatedAtUtc = createdAtUtc;
        CreatedByUserId = NormalizeUserId(createdByUserId);
    }

    public void MarkUpdated(
        DateTimeOffset updatedAtUtc,
        Guid? updatedByUserId)
    {
        EnsureUtc(updatedAtUtc, nameof(updatedAtUtc));

        if (updatedAtUtc < CreatedAtUtc)
        {
            throw new DomainException(
                "Updated timestamp cannot be earlier than the creation timestamp.");
        }

        UpdatedAtUtc = updatedAtUtc;
        UpdatedByUserId = NormalizeUserId(updatedByUserId);
    }

    public void SoftDelete(
        DateTimeOffset deletedAtUtc,
        Guid? deletedByUserId)
    {
        EnsureUtc(deletedAtUtc, nameof(deletedAtUtc));

        if (deletedAtUtc < CreatedAtUtc)
        {
            throw new DomainException(
                "Deleted timestamp cannot be earlier than the creation timestamp.");
        }

        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedAtUtc = deletedAtUtc;
        DeletedByUserId = NormalizeUserId(deletedByUserId);

        MarkUpdated(deletedAtUtc, deletedByUserId);
    }

    public void Restore(
        DateTimeOffset restoredAtUtc,
        Guid? restoredByUserId)
    {
        EnsureUtc(restoredAtUtc, nameof(restoredAtUtc));

        if (!IsDeleted)
        {
            return;
        }

        IsDeleted = false;
        DeletedAtUtc = null;
        DeletedByUserId = null;

        MarkUpdated(restoredAtUtc, restoredByUserId);
    }

    private static Guid? NormalizeUserId(Guid? userId)
    {
        return userId == Guid.Empty ? null : userId;
    }

    private static void EnsureUtc(
        DateTimeOffset value,
        string parameterName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException(
                "Audit timestamps must use the UTC offset.",
                parameterName);
        }
    }
}