using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class SeatAllocation : AuditableEntity<Guid>, ITenantEntity
{
    private SeatAllocation() { }

    public Guid TenantId { get; private set; }
    public Guid AdmissionCycleId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public ReservationCategory AllocatedCategory { get; private set; }
    public int MeritRankSnapshot { get; private set; }
    public int? WaitlistPosition { get; private set; }
    public SeatAllocationStatus Status { get; private set; }
    public DateTimeOffset AllocatedAtUtc { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static SeatAllocation CreateAllocated(
        Guid tenantId,
        Guid admissionCycleId,
        Guid applicationId,
        Guid courseId,
        Guid? branchId,
        ReservationCategory allocatedCategory,
        int meritRankSnapshot,
        DateTimeOffset now,
        DateTimeOffset? expiresAtUtc,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AdmissionCycleId = admissionCycleId,
        ApplicationId = applicationId,
        CourseId = courseId,
        BranchId = branchId,
        AllocatedCategory = allocatedCategory,
        MeritRankSnapshot = meritRankSnapshot,
        WaitlistPosition = null,
        Status = SeatAllocationStatus.Allocated,
        AllocatedAtUtc = now,
        ExpiresAtUtc = expiresAtUtc,
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public static SeatAllocation CreateWaitlisted(
        Guid tenantId,
        Guid admissionCycleId,
        Guid applicationId,
        Guid courseId,
        Guid? branchId,
        ReservationCategory requestedCategory,
        int meritRankSnapshot,
        int waitlistPosition,
        DateTimeOffset now,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AdmissionCycleId = admissionCycleId,
        ApplicationId = applicationId,
        CourseId = courseId,
        BranchId = branchId,
        AllocatedCategory = requestedCategory,
        MeritRankSnapshot = meritRankSnapshot,
        WaitlistPosition = waitlistPosition,
        Status = SeatAllocationStatus.Waitlisted,
        AllocatedAtUtc = now,
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public void PromoteFromWaitlist(DateTimeOffset now, DateTimeOffset? expiresAtUtc, string? remarks)
    {
        Status = SeatAllocationStatus.Promoted;
        WaitlistPosition = null;
        AllocatedAtUtc = now;
        ExpiresAtUtc = expiresAtUtc;
        if (!string.IsNullOrWhiteSpace(remarks))
        {
            Remarks = remarks.Trim();
        }
    }

    public void Confirm()
    {
        Status = SeatAllocationStatus.Confirmed;
    }

    public void Revoke(string? reason)
    {
        Status = SeatAllocationStatus.Revoked;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            Remarks = reason.Trim();
        }
    }
}
