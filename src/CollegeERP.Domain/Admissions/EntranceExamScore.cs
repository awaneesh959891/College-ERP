using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class EntranceExamScore : AuditableEntity<Guid>, ITenantEntity
{
    private EntranceExamScore() { }

    public Guid TenantId { get; private set; }
    public Guid EntranceExamId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public string HallTicketNumber { get; private set; } = string.Empty;
    public decimal MarksObtained { get; private set; }
    public decimal Percentage { get; private set; }
    public bool IsPresent { get; private set; }
    public bool IsQualified { get; private set; }
    public string? Remarks { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static EntranceExamScore Record(
        Guid tenantId,
        Guid entranceExamId,
        Guid applicationId,
        string hallTicketNumber,
        decimal marksObtained,
        decimal maxMarks,
        decimal passingMarks,
        bool isPresent,
        string? remarks,
        DateTimeOffset now)
    {
        var clampedMarks = isPresent ? Math.Clamp(marksObtained, 0m, Math.Max(1m, maxMarks)) : 0m;
        var percentage = Math.Round((clampedMarks / Math.Max(1m, maxMarks)) * 100m, 2);

        return new EntranceExamScore
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            EntranceExamId = entranceExamId,
            ApplicationId = applicationId,
            HallTicketNumber = hallTicketNumber.Trim().ToUpperInvariant(),
            MarksObtained = clampedMarks,
            Percentage = percentage,
            IsPresent = isPresent,
            IsQualified = isPresent && clampedMarks >= passingMarks,
            Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(),
            RecordedAtUtc = now
        };
    }

    public void UpdateScore(
        string hallTicketNumber,
        decimal marksObtained,
        decimal maxMarks,
        decimal passingMarks,
        bool isPresent,
        string? remarks,
        DateTimeOffset now)
    {
        HallTicketNumber = hallTicketNumber.Trim().ToUpperInvariant();
        MarksObtained = isPresent ? Math.Clamp(marksObtained, 0m, Math.Max(1m, maxMarks)) : 0m;
        Percentage = Math.Round((MarksObtained / Math.Max(1m, maxMarks)) * 100m, 2);
        IsPresent = isPresent;
        IsQualified = isPresent && MarksObtained >= passingMarks;
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        RecordedAtUtc = now;
    }
}
