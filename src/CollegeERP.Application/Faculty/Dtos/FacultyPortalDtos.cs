using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Students;

namespace CollegeERP.Application.Faculty.Dtos;

public sealed record FacultyPortalOverviewDto(
    Guid FacultyMemberId,
    string EmployeeCode,
    string FullName,
    string Email,
    string PhoneNumber,
    string CollegeName,
    string? PrimaryDepartmentName,
    FacultyDesignation Designation,
    EmploymentType EmploymentType,
    string? OfficeLocation,
    FacultyStatus Status,
    int TodaysClassesCount,
    int AssignedSubjectsCount,
    int AssignedClassesCount,
    int TotalAssignedStudentsCount,
    decimal AllocatedWeeklyHours,
    decimal MaxWeeklyHours,
    int UpcomingExamDutiesCount,
    int PendingLeaveRequestsCount,
    int ActiveSubstitutionsCount,
    int UnreadAnnouncementsCount);

public sealed record FacultyCalendarItemDto(
    Guid Id,
    string Title,
    string Category,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? Description,
    bool IsHoliday);

public sealed record FacultyStudentListItemDto(
    Guid StudentId,
    Guid? CourseRegistrationId,
    string StudentIdNumber,
    string? RollNumber,
    string FullName,
    string Email,
    string CourseName,
    string? SectionName,
    decimal? CurrentAttendancePercentage,
    decimal? InternalMarks,
    decimal? ExternalMarks,
    decimal? TotalMarks,
    string? LetterGrade,
    decimal? GradePoints,
    RegistrationStatus RegistrationStatus);

public sealed record FacultyClassAttendanceItemCommand(
    Guid StudentId,
    StudentSessionAttendanceStatus Status,
    string? Remarks);

public sealed record SubmitClassAttendanceRequest(
    Guid? CollegeId,
    Guid AcademicYearId,
    Guid SemesterId,
    Guid SubjectId,
    Guid? SectionId,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string TopicCovered,
    IReadOnlyList<FacultyClassAttendanceItemCommand> Entries);

public sealed record ClassAttendanceSessionDto(
    Guid Id,
    Guid FacultyMemberId,
    Guid SubjectId,
    string SubjectName,
    Guid SemesterId,
    string SemesterName,
    Guid? SectionId,
    string? SectionName,
    DateOnly SessionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string TopicCovered,
    int PresentCount,
    int AbsentCount,
    int LateCount);

public sealed record CreateClassAssignmentRequest(
    Guid? CollegeId,
    Guid SemesterId,
    Guid SubjectId,
    Guid? SectionId,
    string SubjectName,
    string Title,
    string Description,
    DateTimeOffset DueAtUtc,
    decimal MaxScore);

public sealed record FacultyStudentAssignmentDto(
    Guid AssignmentId,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string SubjectName,
    string Title,
    DateTimeOffset DueAtUtc,
    decimal MaxScore,
    AssignmentSubmissionStatus Status,
    DateTimeOffset? SubmittedAtUtc,
    string? SubmissionNotes,
    decimal? Score,
    string? Feedback);

public sealed record BatchMarksEntryItemCommand(
    Guid CourseRegistrationId,
    RegistrationStatus Status,
    decimal? InternalMarks,
    decimal? ExternalMarks,
    string? LetterGrade,
    decimal? GradePoints);

public sealed record BatchMarksEntryRequest(
    Guid? CollegeId,
    IReadOnlyList<BatchMarksEntryItemCommand> Items);

public sealed record FacultySelfProfileUpdateRequest(
    string PhoneNumber,
    string? AlternatePhone,
    string AddressLine1,
    string City,
    string State,
    string Country,
    string? PostalCode,
    string? OfficeLocation,
    string? Specialization);

public sealed record FacultyPortalDashboardDto(
    bool HasLinkedFacultyProfile,
    string? EmptyStateMessage,
    FacultyPortalOverviewDto? Overview,
    FacultyDetailDto? Profile,
    IReadOnlyList<FacultyTimetableSlotDto> TodaysClasses,
    IReadOnlyList<FacultyTimetableSlotDto> WeeklyTimetable,
    IReadOnlyList<FacultySubjectAllocationDto> AssignedSubjects,
    IReadOnlyList<FacultyClassAllocationDto> AssignedClasses,
    IReadOnlyList<FacultyExamResponsibilityDto> ExamResponsibilities,
    IReadOnlyList<FacultyLeaveRequestDto> LeaveRequests,
    IReadOnlyList<FacultySubstitutionDto> Substitutions,
    IReadOnlyList<FacultyAnnouncementDto> Notifications,
    IReadOnlyList<FacultyCalendarItemDto> AcademicCalendar);
