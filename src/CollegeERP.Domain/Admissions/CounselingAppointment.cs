using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class CounselingAppointment : AuditableEntity<Guid>, ITenantEntity
{
    private CounselingAppointment() { }

    public Guid TenantId { get; private set; }
    public Guid CounselingSessionId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public int SlotNumber { get; private set; }
    public bool Attended { get; private set; }
    public string? CounselorNotes { get; private set; }
    public DateTimeOffset ScheduledAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static CounselingAppointment Create(
        Guid tenantId,
        Guid counselingSessionId,
        Guid applicationId,
        int slotNumber,
        string? counselorNotes,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CounselingSessionId = counselingSessionId,
        ApplicationId = applicationId,
        SlotNumber = slotNumber,
        Attended = false,
        CounselorNotes = string.IsNullOrWhiteSpace(counselorNotes) ? null : counselorNotes.Trim(),
        ScheduledAtUtc = now
    };

    public void MarkAttendance(bool attended, string? notes)
    {
        Attended = attended;
        CounselorNotes = string.IsNullOrWhiteSpace(notes) ? CounselorNotes : notes.Trim();
    }
}
