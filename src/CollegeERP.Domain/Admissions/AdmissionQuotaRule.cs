using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class AdmissionQuotaRule : AuditableEntity<Guid>, ITenantEntity
{
    private AdmissionQuotaRule() { }

    public Guid TenantId { get; private set; }
    public Guid AdmissionCycleId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public ReservationCategory Category { get; private set; }
    public int TotalSeats { get; private set; }
    public decimal ReservedPercentage { get; private set; }
    public decimal MinimumQualificationPercentage { get; private set; }
    public decimal MinimumEntranceScore { get; private set; }
    public int? MaxAgeYears { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AdmissionQuotaRule Create(
        Guid tenantId,
        Guid admissionCycleId,
        Guid courseId,
        Guid? branchId,
        ReservationCategory category,
        int totalSeats,
        decimal reservedPercentage,
        decimal minimumQualificationPercentage,
        decimal minimumEntranceScore,
        int? maxAgeYears,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AdmissionCycleId = admissionCycleId,
        CourseId = courseId,
        BranchId = branchId,
        Category = category,
        TotalSeats = Math.Max(0, totalSeats),
        ReservedPercentage = Math.Clamp(reservedPercentage, 0m, 100m),
        MinimumQualificationPercentage = Math.Clamp(minimumQualificationPercentage, 0m, 100m),
        MinimumEntranceScore = Math.Max(0m, minimumEntranceScore),
        MaxAgeYears = maxAgeYears.HasValue ? Math.Max(14, maxAgeYears.Value) : null,
        IsActive = isActive
    };

    public void Update(
        Guid courseId,
        Guid? branchId,
        ReservationCategory category,
        int totalSeats,
        decimal reservedPercentage,
        decimal minimumQualificationPercentage,
        decimal minimumEntranceScore,
        int? maxAgeYears,
        bool isActive)
    {
        CourseId = courseId;
        BranchId = branchId;
        Category = category;
        TotalSeats = Math.Max(0, totalSeats);
        ReservedPercentage = Math.Clamp(reservedPercentage, 0m, 100m);
        MinimumQualificationPercentage = Math.Clamp(minimumQualificationPercentage, 0m, 100m);
        MinimumEntranceScore = Math.Max(0m, minimumEntranceScore);
        MaxAgeYears = maxAgeYears.HasValue ? Math.Max(14, maxAgeYears.Value) : null;
        IsActive = isActive;
    }
}
