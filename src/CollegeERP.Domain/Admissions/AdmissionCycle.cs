using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class AdmissionCycle : AuditableEntity<Guid>, ITenantEntity
{
    private AdmissionCycle() { }

    public Guid TenantId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string AnnouncementSummary { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal ApplicationFeeAmount { get; private set; }
    public decimal AdmissionFeeAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public decimal DefaultMinimumPercentage { get; private set; }
    public bool RequiresEntranceExam { get; private set; }
    public bool RequiresCounseling { get; private set; }
    public string WorkflowStagesJson { get; private set; } = "[]";
    public string StudentIdPrefix { get; private set; } = "STU";
    public int StudentIdSequence { get; private set; }
    public bool IsPublished { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AdmissionCycle Create(
        Guid tenantId,
        Guid academicYearId,
        string code,
        string title,
        string announcementSummary,
        DateOnly startDate,
        DateOnly endDate,
        decimal applicationFeeAmount,
        decimal admissionFeeAmount,
        string currencyCode,
        decimal defaultMinimumPercentage,
        bool requiresEntranceExam,
        bool requiresCounseling,
        string workflowStagesJson,
        string studentIdPrefix,
        bool isPublished,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AcademicYearId = academicYearId,
        Code = code.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        AnnouncementSummary = announcementSummary.Trim(),
        StartDate = startDate,
        EndDate = endDate,
        ApplicationFeeAmount = Math.Max(0m, applicationFeeAmount),
        AdmissionFeeAmount = Math.Max(0m, admissionFeeAmount),
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        DefaultMinimumPercentage = Math.Clamp(defaultMinimumPercentage, 0m, 100m),
        RequiresEntranceExam = requiresEntranceExam,
        RequiresCounseling = requiresCounseling,
        WorkflowStagesJson = string.IsNullOrWhiteSpace(workflowStagesJson) ? "[]" : workflowStagesJson,
        StudentIdPrefix = string.IsNullOrWhiteSpace(studentIdPrefix) ? "STU" : studentIdPrefix.Trim().ToUpperInvariant(),
        StudentIdSequence = 0,
        IsPublished = isPublished,
        IsActive = isActive
    };

    public void Update(
        Guid academicYearId,
        string title,
        string announcementSummary,
        DateOnly startDate,
        DateOnly endDate,
        decimal applicationFeeAmount,
        decimal admissionFeeAmount,
        string currencyCode,
        decimal defaultMinimumPercentage,
        bool requiresEntranceExam,
        bool requiresCounseling,
        string workflowStagesJson,
        string studentIdPrefix,
        bool isPublished,
        bool isActive)
    {
        AcademicYearId = academicYearId;
        Title = title.Trim();
        AnnouncementSummary = announcementSummary.Trim();
        StartDate = startDate;
        EndDate = endDate;
        ApplicationFeeAmount = Math.Max(0m, applicationFeeAmount);
        AdmissionFeeAmount = Math.Max(0m, admissionFeeAmount);
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant();
        DefaultMinimumPercentage = Math.Clamp(defaultMinimumPercentage, 0m, 100m);
        RequiresEntranceExam = requiresEntranceExam;
        RequiresCounseling = requiresCounseling;
        WorkflowStagesJson = string.IsNullOrWhiteSpace(workflowStagesJson) ? "[]" : workflowStagesJson;
        StudentIdPrefix = string.IsNullOrWhiteSpace(studentIdPrefix) ? "STU" : studentIdPrefix.Trim().ToUpperInvariant();
        IsPublished = isPublished;
        IsActive = isActive;
    }

    public string GenerateNextStudentId(int admissionYear)
    {
        StudentIdSequence++;
        return $"{StudentIdPrefix}-{admissionYear}-{StudentIdSequence:D5}";
    }
}
