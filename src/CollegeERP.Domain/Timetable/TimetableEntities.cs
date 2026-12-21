using CollegeERP.Domain.Common;
using CollegeERP.Domain.Faculty;

namespace CollegeERP.Domain.Timetable;

public sealed class TimetableSchedule : AuditableEntity<Guid>, ITenantEntity
{
    private TimetableSchedule() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public Guid AcademicYearId { get; private set; }
    public Guid SemesterId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? SectionId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public int CurrentVersionNumber { get; private set; } = 1;
    public TimetableStatus Status { get; private set; } = TimetableStatus.Draft;
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public string? PublishedBy { get; private set; }
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TimetableSchedule Create(
        Guid tenantId,
        string code,
        string title,
        Guid academicYearId,
        Guid semesterId,
        Guid courseId,
        Guid? branchId,
        Guid? sectionId,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        CourseId = courseId,
        BranchId = branchId,
        SectionId = sectionId,
        EffectiveFrom = effectiveFrom,
        EffectiveTo = effectiveTo,
        CurrentVersionNumber = 1,
        Status = TimetableStatus.Draft,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public void UpdateMetadata(
        string title,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        string? notes)
    {
        Title = title.Trim();
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void Publish(string publishedBy, DateTimeOffset now)
    {
        Status = TimetableStatus.Published;
        PublishedBy = publishedBy.Trim();
        PublishedAtUtc = now;
    }

    public int CreateNewDraftVersion()
    {
        CurrentVersionNumber += 1;
        Status = TimetableStatus.Draft;
        return CurrentVersionNumber;
    }

    public void Archive() => Status = TimetableStatus.Archived;
}

public sealed class TimetableEntry : AuditableEntity<Guid>, ITenantEntity
{
    private TimetableEntry() { }

    public Guid TenantId { get; private set; }
    public Guid TimetableScheduleId { get; private set; }
    public int VersionNumber { get; private set; } = 1;
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public TimetableSlotKind SlotKind { get; private set; } = TimetableSlotKind.Lecture;
    public Guid? SubjectId { get; private set; }
    public string SubjectName { get; private set; } = string.Empty;
    public Guid? FacultyMemberId { get; private set; }
    public Guid? ClassroomId { get; private set; }
    public string? RoomLabel { get; private set; }
    public bool IsLabSession { get; private set; }
    public string? LabBatchLabel { get; private set; }
    public string? Notes { get; private set; }

    public decimal DurationHours =>
        Math.Max(0.5m, Math.Round((decimal)(EndTime - StartTime).TotalMinutes / 60m, 2));

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TimetableEntry Create(
        Guid tenantId,
        Guid timetableScheduleId,
        int versionNumber,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        TimetableSlotKind slotKind,
        Guid? subjectId,
        string subjectName,
        Guid? facultyMemberId,
        Guid? classroomId,
        string? roomLabel,
        bool isLabSession,
        string? labBatchLabel,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TimetableScheduleId = timetableScheduleId,
        VersionNumber = Math.Max(1, versionNumber),
        DayOfWeek = dayOfWeek,
        StartTime = startTime,
        EndTime = endTime,
        SlotKind = slotKind,
        SubjectId = subjectId,
        SubjectName = subjectName.Trim(),
        FacultyMemberId = facultyMemberId,
        ClassroomId = classroomId,
        RoomLabel = string.IsNullOrWhiteSpace(roomLabel) ? null : roomLabel.Trim(),
        IsLabSession = isLabSession || slotKind is TimetableSlotKind.Lab or TimetableSlotKind.Practical,
        LabBatchLabel = string.IsNullOrWhiteSpace(labBatchLabel) ? null : labBatchLabel.Trim(),
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public void Update(
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        TimetableSlotKind slotKind,
        Guid? subjectId,
        string subjectName,
        Guid? facultyMemberId,
        Guid? classroomId,
        string? roomLabel,
        bool isLabSession,
        string? labBatchLabel,
        string? notes)
    {
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
        SlotKind = slotKind;
        SubjectId = subjectId;
        SubjectName = subjectName.Trim();
        FacultyMemberId = facultyMemberId;
        ClassroomId = classroomId;
        RoomLabel = string.IsNullOrWhiteSpace(roomLabel) ? null : roomLabel.Trim();
        IsLabSession = isLabSession || slotKind is TimetableSlotKind.Lab or TimetableSlotKind.Practical;
        LabBatchLabel = string.IsNullOrWhiteSpace(labBatchLabel) ? null : labBatchLabel.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}

public sealed class TimetableVersionSnapshot : AuditableEntity<Guid>, ITenantEntity
{
    private TimetableVersionSnapshot() { }

    public Guid TenantId { get; private set; }
    public Guid TimetableScheduleId { get; private set; }
    public int VersionNumber { get; private set; }
    public TimetableStatus StatusAtSnapshot { get; private set; }
    public string SummaryNotes { get; private set; } = string.Empty;
    public string SnapshotJson { get; private set; } = "[]";
    public int SlotCount { get; private set; }
    public string CapturedBy { get; private set; } = string.Empty;
    public DateTimeOffset CapturedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TimetableVersionSnapshot Create(
        Guid tenantId,
        Guid timetableScheduleId,
        int versionNumber,
        TimetableStatus statusAtSnapshot,
        string summaryNotes,
        string snapshotJson,
        int slotCount,
        string capturedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TimetableScheduleId = timetableScheduleId,
        VersionNumber = versionNumber,
        StatusAtSnapshot = statusAtSnapshot,
        SummaryNotes = summaryNotes.Trim(),
        SnapshotJson = string.IsNullOrWhiteSpace(snapshotJson) ? "[]" : snapshotJson,
        SlotCount = Math.Max(0, slotCount),
        CapturedBy = capturedBy.Trim(),
        CapturedAtUtc = now
    };
}

public sealed class TimetableChangeLog : AuditableEntity<Guid>, ITenantEntity
{
    private TimetableChangeLog() { }

    public Guid TenantId { get; private set; }
    public Guid TimetableScheduleId { get; private set; }
    public Guid? TimetableEntryId { get; private set; }
    public int VersionNumber { get; private set; }
    public TimetableChangeType ChangeType { get; private set; }
    public string Summary { get; private set; } = string.Empty;
    public string? PreviousDetails { get; private set; }
    public string? NewDetails { get; private set; }
    public string ChangedBy { get; private set; } = string.Empty;
    public DateTimeOffset ChangedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TimetableChangeLog Create(
        Guid tenantId,
        Guid timetableScheduleId,
        Guid? timetableEntryId,
        int versionNumber,
        TimetableChangeType changeType,
        string summary,
        string? previousDetails,
        string? newDetails,
        string changedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TimetableScheduleId = timetableScheduleId,
        TimetableEntryId = timetableEntryId,
        VersionNumber = versionNumber,
        ChangeType = changeType,
        Summary = summary.Trim(),
        PreviousDetails = string.IsNullOrWhiteSpace(previousDetails) ? null : previousDetails.Trim(),
        NewDetails = string.IsNullOrWhiteSpace(newDetails) ? null : newDetails.Trim(),
        ChangedBy = changedBy.Trim(),
        ChangedAtUtc = now
    };
}

public sealed class FacultyAvailabilitySlot : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyAvailabilitySlot() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public bool IsAvailable { get; private set; } = true;
    public string? PreferenceNote { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyAvailabilitySlot Create(
        Guid tenantId,
        Guid facultyMemberId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        bool isAvailable,
        string? preferenceNote) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        DayOfWeek = dayOfWeek,
        StartTime = startTime,
        EndTime = endTime,
        IsAvailable = isAvailable,
        PreferenceNote = string.IsNullOrWhiteSpace(preferenceNote) ? null : preferenceNote.Trim()
    };

    public void Update(bool isAvailable, string? preferenceNote)
    {
        IsAvailable = isAvailable;
        PreferenceNote = string.IsNullOrWhiteSpace(preferenceNote) ? null : preferenceNote.Trim();
    }
}

public sealed class TimetableSubstitution : AuditableEntity<Guid>, ITenantEntity
{
    private TimetableSubstitution() { }

    public Guid TenantId { get; private set; }
    public Guid TimetableScheduleId { get; private set; }
    public Guid TimetableEntryId { get; private set; }
    public DateOnly SubstitutionDate { get; private set; }
    public Guid OriginalFacultyId { get; private set; }
    public Guid SubstituteFacultyId { get; private set; }
    public Guid? OverrideClassroomId { get; private set; }
    public string? OverrideRoomLabel { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public SubstitutionStatus Status { get; private set; } = SubstitutionStatus.Assigned;
    public Guid? LinkedFacultySubstitutionId { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TimetableSubstitution Create(
        Guid tenantId,
        Guid timetableScheduleId,
        Guid timetableEntryId,
        DateOnly substitutionDate,
        Guid originalFacultyId,
        Guid substituteFacultyId,
        Guid? overrideClassroomId,
        string? overrideRoomLabel,
        string reason,
        Guid? linkedFacultySubstitutionId = null) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TimetableScheduleId = timetableScheduleId,
        TimetableEntryId = timetableEntryId,
        SubstitutionDate = substitutionDate,
        OriginalFacultyId = originalFacultyId,
        SubstituteFacultyId = substituteFacultyId,
        OverrideClassroomId = overrideClassroomId,
        OverrideRoomLabel = string.IsNullOrWhiteSpace(overrideRoomLabel) ? null : overrideRoomLabel.Trim(),
        Reason = reason.Trim(),
        Status = SubstitutionStatus.Assigned,
        LinkedFacultySubstitutionId = linkedFacultySubstitutionId
    };

    public void UpdateStatus(SubstitutionStatus status) => Status = status;
}
