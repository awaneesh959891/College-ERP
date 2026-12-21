namespace CollegeERP.Domain.Common;

public interface ISoftDeletable
{
    bool IsDeleted { get; }
    DateTimeOffset? DeletedAtUtc { get; }
    string? DeletedBy { get; }
    void SoftDelete(DateTimeOffset deletedAtUtc, string? deletedBy);
    void Restore();
}
