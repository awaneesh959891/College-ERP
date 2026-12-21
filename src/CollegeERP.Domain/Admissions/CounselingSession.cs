using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class CounselingSession : AuditableEntity<Guid>, ITenantEntity
{
    private CounselingSession() { }

    public Guid TenantId { get; private set; }
    public Guid AdmissionCycleId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public DateOnly SessionDate { get; private set; }
    public string StartTime { get; private set; } = "10:00";
    public string EndTime { get; private set; } = "16:00";
    public string VenueOrMeetingLink { get; private set; } = string.Empty;
    public string CounselorName { get; private set; } = string.Empty;
    public int MaxSlots { get; private set; }
    public int BookedSlots { get; private set; }
    public CounselingSessionStatus Status { get; private set; }
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static CounselingSession Create(
        Guid tenantId,
        Guid admissionCycleId,
        string title,
        DateOnly sessionDate,
        string startTime,
        string endTime,
        string venueOrMeetingLink,
        string counselorName,
        int maxSlots,
        CounselingSessionStatus status,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        AdmissionCycleId = admissionCycleId,
        Title = title.Trim(),
        SessionDate = sessionDate,
        StartTime = startTime.Trim(),
        EndTime = endTime.Trim(),
        VenueOrMeetingLink = venueOrMeetingLink.Trim(),
        CounselorName = counselorName.Trim(),
        MaxSlots = Math.Max(1, maxSlots),
        BookedSlots = 0,
        Status = status,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public void Update(
        string title,
        DateOnly sessionDate,
        string startTime,
        string endTime,
        string venueOrMeetingLink,
        string counselorName,
        int maxSlots,
        CounselingSessionStatus status,
        string? notes)
    {
        Title = title.Trim();
        SessionDate = sessionDate;
        StartTime = startTime.Trim();
        EndTime = endTime.Trim();
        VenueOrMeetingLink = venueOrMeetingLink.Trim();
        CounselorName = counselorName.Trim();
        MaxSlots = Math.Max(Math.Max(1, BookedSlots), maxSlots);
        Status = status;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public int ReserveNextSlot()
    {
        BookedSlots++;
        if (BookedSlots >= MaxSlots && Status == CounselingSessionStatus.Open)
        {
            Status = CounselingSessionStatus.Full;
        }

        return BookedSlots;
    }
}
