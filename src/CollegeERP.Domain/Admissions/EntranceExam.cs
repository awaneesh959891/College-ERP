using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class EntranceExam : AuditableEntity<Guid>, ITenantEntity
{
    private EntranceExam() { }

    public Guid TenantId { get; private set; }
    public Guid AdmissionCycleId { get; private set; }
    public Guid? CourseId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public DateOnly ExamDate { get; private set; }
    public string StartTime { get; private set; } = "10:00";
    public int DurationMinutes { get; private set; }
    public string Venue { get; private set; } = string.Empty;
    public decimal MaxMarks { get; private set; }
    public decimal PassingMarks { get; private set; }
    public decimal WeightagePercentage { get; private set; }
    public EntranceExamStatus Status { get; private set; }
    public string? Instructions { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static EntranceExam Create(
        Guid tenantId,
        Guid admissionCycleId,
        Guid? courseId,
        string code,
        string title,
        DateOnly examDate,
        string startTime,
        int durationMinutes,
        string venue,
        decimal maxMarks,
        decimal passingMarks,
        decimal weightagePercentage,
        EntranceExamStatus status,
        string? instructions) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AdmissionCycleId = admissionCycleId,
        CourseId = courseId,
        Code = code.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        ExamDate = examDate,
        StartTime = startTime.Trim(),
        DurationMinutes = Math.Clamp(durationMinutes, 15, 480),
        Venue = venue.Trim(),
        MaxMarks = Math.Max(1m, maxMarks),
        PassingMarks = Math.Clamp(passingMarks, 0m, Math.Max(1m, maxMarks)),
        WeightagePercentage = Math.Clamp(weightagePercentage, 0m, 100m),
        Status = status,
        Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim()
    };

    public void Update(
        Guid? courseId,
        string title,
        DateOnly examDate,
        string startTime,
        int durationMinutes,
        string venue,
        decimal maxMarks,
        decimal passingMarks,
        decimal weightagePercentage,
        EntranceExamStatus status,
        string? instructions)
    {
        CourseId = courseId;
        Title = title.Trim();
        ExamDate = examDate;
        StartTime = startTime.Trim();
        DurationMinutes = Math.Clamp(durationMinutes, 15, 480);
        Venue = venue.Trim();
        MaxMarks = Math.Max(1m, maxMarks);
        PassingMarks = Math.Clamp(passingMarks, 0m, Math.Max(1m, maxMarks));
        WeightagePercentage = Math.Clamp(weightagePercentage, 0m, 100m);
        Status = status;
        Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim();
    }
}
