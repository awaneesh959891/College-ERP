using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Timetable;

namespace CollegeERP.Application.Timetable.Dtos;

public sealed record TimetableScheduleFilterRequest(
    Guid? CollegeId = null,
    Guid? AcademicYearId = null,
    Guid? SemesterId = null,
    Guid? CourseId = null,
    Guid? SectionId = null,
    TimetableStatus? Status = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record TimetableScheduleListItemDto(
    Guid Id,
    Guid TenantId,
    string Code,
    string Title,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid SemesterId,
    string SemesterName,
    Guid CourseId,
    string CourseName,
    Guid? BranchId,
    string? BranchName,
    Guid? SectionId,
    string? SectionName,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int CurrentVersionNumber,
    TimetableStatus Status,
    int EntryCount,
    decimal TotalWeeklyHours,
    DateTimeOffset? PublishedAtUtc,
    string? PublishedBy);

public sealed record TimetableEntryDto(
    Guid Id,
    Guid TimetableScheduleId,
    int VersionNumber,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal DurationHours,
    TimetableSlotKind SlotKind,
    Guid? SubjectId,
    string? SubjectCode,
    string SubjectName,
    Guid? FacultyMemberId,
    string? FacultyName,
    Guid? ClassroomId,
    string? ClassroomName,
    string? RoomLabel,
    bool IsLabSession,
    string? LabBatchLabel,
    string? Notes);

public sealed record TimetableVersionSnapshotDto(
    Guid Id,
    int VersionNumber,
    TimetableStatus StatusAtSnapshot,
    string SummaryNotes,
    int SlotCount,
    string CapturedBy,
    DateTimeOffset CapturedAtUtc);

public sealed record TimetableChangeLogDto(
    Guid Id,
    Guid TimetableScheduleId,
    Guid? TimetableEntryId,
    int VersionNumber,
    TimetableChangeType ChangeType,
    string Summary,
    string? PreviousDetails,
    string? NewDetails,
    string ChangedBy,
    DateTimeOffset ChangedAtUtc);

public sealed record TimetableSubstitutionDto(
    Guid Id,
    Guid TimetableScheduleId,
    string ScheduleTitle,
    Guid TimetableEntryId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string SubjectName,
    DateOnly SubstitutionDate,
    Guid OriginalFacultyId,
    string OriginalFacultyName,
    Guid SubstituteFacultyId,
    string SubstituteFacultyName,
    Guid? OverrideClassroomId,
    string? OverrideRoomLabel,
    string Reason,
    SubstitutionStatus Status);

public sealed record TimetableScheduleDetailDto(
    Guid Id,
    Guid TenantId,
    string Code,
    string Title,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid SemesterId,
    string SemesterName,
    Guid CourseId,
    string CourseName,
    Guid? BranchId,
    string? BranchName,
    Guid? SectionId,
    string? SectionName,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int CurrentVersionNumber,
    TimetableStatus Status,
    DateTimeOffset? PublishedAtUtc,
    string? PublishedBy,
    string? Notes,
    IReadOnlyList<TimetableEntryDto> Entries,
    IReadOnlyList<TimetableVersionSnapshotDto> Versions,
    IReadOnlyList<TimetableChangeLogDto> ChangeLogs,
    IReadOnlyList<TimetableSubstitutionDto> Substitutions);

public sealed record CreateTimetableScheduleRequest(
    Guid? CollegeId,
    string? Code,
    string Title,
    Guid AcademicYearId,
    Guid SemesterId,
    Guid CourseId,
    Guid? BranchId,
    Guid? SectionId,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string? Notes);

public sealed record UpdateTimetableScheduleRequest(
    Guid? CollegeId,
    string Title,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    string? Notes);

public sealed record UpsertTimetableEntryRequest(
    Guid? CollegeId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    TimetableSlotKind SlotKind,
    Guid? SubjectId,
    string SubjectName,
    Guid? FacultyMemberId,
    Guid? ClassroomId,
    string? RoomLabel,
    bool IsLabSession,
    string? LabBatchLabel,
    string? Notes);

public sealed record TimetableConflictDto(
    string Severity,
    string ConflictType,
    string Message,
    string? ConflictingEntityName);

public sealed record CheckTimetableConflictsRequest(
    Guid? CollegeId,
    Guid TimetableScheduleId,
    Guid? ExcludeEntryId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    TimetableSlotKind SlotKind,
    Guid? FacultyMemberId,
    Guid? ClassroomId,
    bool IsLabSession);

public sealed record PublishTimetableRequest(
    Guid? CollegeId,
    string? SummaryNotes,
    bool SyncToPortals = true);

public sealed record CreateNewTimetableVersionRequest(
    Guid? CollegeId,
    string? SummaryNotes);

public sealed record FacultyAvailabilitySlotDto(
    Guid Id,
    Guid FacultyMemberId,
    string FacultyName,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool IsAvailable,
    string? PreferenceNote);

public sealed record UpsertFacultyAvailabilityRequest(
    Guid? CollegeId,
    Guid FacultyMemberId,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool IsAvailable,
    string? PreferenceNote);

public sealed record CreateTimetableSubstitutionRequest(
    Guid? CollegeId,
    Guid TimetableScheduleId,
    Guid TimetableEntryId,
    DateOnly SubstitutionDate,
    Guid SubstituteFacultyId,
    Guid? OverrideClassroomId,
    string? OverrideRoomLabel,
    string Reason);

public sealed record RoomAvailabilityDto(
    Guid ClassroomId,
    string BuildingName,
    string RoomNumber,
    string RoomName,
    string RoomType,
    int SeatingCapacity,
    bool IsLabCapable,
    bool IsAvailableForSlot,
    string? OccupiedBySummary);

public sealed record ResolvedTimetableViewDto(
    string ViewType,
    Guid TargetId,
    string TargetName,
    IReadOnlyList<TimetableEntryDto> Entries,
    IReadOnlyList<TimetableSubstitutionDto> UpcomingSubstitutions);
