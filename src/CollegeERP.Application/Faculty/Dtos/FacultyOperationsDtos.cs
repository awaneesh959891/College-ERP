using CollegeERP.Domain.Faculty;

namespace CollegeERP.Application.Faculty.Dtos;

public sealed record FacultySubjectAllocationDto(
    Guid Id,
    Guid FacultyMemberId,
    string FacultyName,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid? SemesterId,
    string? SemesterName,
    Guid CourseId,
    string CourseName,
    Guid? BranchId,
    string? BranchName,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    Guid? SectionId,
    string? SectionName,
    decimal WeeklyHours,
    bool IsPrimaryInstructor,
    bool IsActive);

public sealed record CreateFacultySubjectAllocationRequest(
    Guid? CollegeId,
    Guid AcademicYearId,
    Guid? SemesterId,
    Guid CourseId,
    Guid? BranchId,
    Guid SubjectId,
    Guid? SectionId,
    decimal WeeklyHours,
    bool IsPrimaryInstructor);

public sealed record FacultyClassAllocationDto(
    Guid Id,
    Guid FacultyMemberId,
    string FacultyName,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid? SemesterId,
    string? SemesterName,
    Guid SectionId,
    string SectionName,
    string RoleLabel,
    bool IsClassAdvisor,
    bool IsActive);

public sealed record CreateFacultyClassAllocationRequest(
    Guid? CollegeId,
    Guid AcademicYearId,
    Guid? SemesterId,
    Guid SectionId,
    string RoleLabel,
    bool IsClassAdvisor);

public sealed record FacultyTimetableSlotDto(
    Guid Id,
    Guid FacultyMemberId,
    string FacultyName,
    Guid CourseId,
    string CourseName,
    Guid? BranchId,
    string? BranchName,
    Guid? SectionId,
    string? SectionName,
    Guid? SemesterId,
    string? SemesterName,
    Guid? SubjectId,
    string SubjectName,
    string? RoomLabel,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal DurationHours,
    string SessionType);

public sealed record CreateFacultyTimetableSlotRequest(
    Guid? CollegeId,
    Guid CourseId,
    Guid? BranchId,
    Guid? SectionId,
    Guid? SemesterId,
    Guid? SubjectId,
    string SubjectName,
    string? RoomLabel,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string SessionType);

public sealed record FacultyAttendanceRecordDto(
    Guid Id,
    Guid FacultyMemberId,
    string EmployeeCode,
    string FacultyName,
    DateOnly AttendanceDate,
    FacultyAttendanceStatus Status,
    TimeOnly? CheckInTime,
    TimeOnly? CheckOutTime,
    decimal HoursWorked,
    string? Remarks,
    string MarkedBy);

public sealed record FacultyAttendanceFilterRequest(
    Guid? CollegeId = null,
    Guid? FacultyMemberId = null,
    DateOnly? FromDate = null,
    DateOnly? ToDate = null,
    FacultyAttendanceStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 30);

public sealed record UpsertFacultyAttendanceRequest(
    Guid? CollegeId,
    Guid FacultyMemberId,
    DateOnly AttendanceDate,
    FacultyAttendanceStatus Status,
    TimeOnly? CheckInTime,
    TimeOnly? CheckOutTime,
    decimal HoursWorked,
    string? Remarks);

public sealed record FacultyLeaveRequestDto(
    Guid Id,
    Guid FacultyMemberId,
    string EmployeeCode,
    string FacultyName,
    string RequestNumber,
    FacultyLeaveType LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal TotalDays,
    string Reason,
    LeaveRequestStatus Status,
    string? ReviewerComments,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAtUtc);

public sealed record FacultyLeaveFilterRequest(
    Guid? CollegeId = null,
    Guid? FacultyMemberId = null,
    LeaveRequestStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record CreateFacultyLeaveRequestCommand(
    Guid? CollegeId,
    FacultyLeaveType LeaveType,
    DateOnly StartDate,
    DateOnly EndDate,
    string Reason);

public sealed record ReviewFacultyLeaveRequestCommand(
    Guid? CollegeId,
    bool Approve,
    string? Comments);

public sealed record FacultySubstitutionDto(
    Guid Id,
    Guid OriginalFacultyId,
    string OriginalFacultyName,
    Guid SubstituteFacultyId,
    string SubstituteFacultyName,
    Guid? LeaveRequestId,
    Guid? SubjectId,
    Guid? SectionId,
    string? SectionName,
    string SubjectName,
    DateOnly SubstitutionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? RoomLabel,
    string Reason,
    SubstitutionStatus Status,
    string? SubstituteNotes);

public sealed record CreateFacultySubstitutionRequest(
    Guid? CollegeId,
    Guid OriginalFacultyId,
    Guid SubstituteFacultyId,
    Guid? LeaveRequestId,
    Guid? SubjectId,
    Guid? SectionId,
    string SubjectName,
    DateOnly SubstitutionDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? RoomLabel,
    string Reason);

public sealed record RespondSubstitutionRequest(
    Guid? CollegeId,
    SubstitutionStatus Status,
    string? Notes);

public sealed record FacultyExamResponsibilityDto(
    Guid Id,
    Guid FacultyMemberId,
    string FacultyName,
    Guid? CourseId,
    Guid? SemesterId,
    Guid? SubjectId,
    string ExamName,
    string SubjectName,
    ExamDutyRole DutyRole,
    DateOnly ExamDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? HallOrRoom,
    string? Notes,
    bool IsCompleted);

public sealed record CreateFacultyExamResponsibilityRequest(
    Guid? CollegeId,
    Guid? CourseId,
    Guid? SemesterId,
    Guid? SubjectId,
    string ExamName,
    string SubjectName,
    ExamDutyRole DutyRole,
    DateOnly ExamDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? HallOrRoom,
    string? Notes);

public sealed record FacultyAnnouncementDto(
    Guid Id,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? TargetFacultyMemberId,
    string? TargetFacultyName,
    string Title,
    string MessageBody,
    string Category,
    string Priority,
    string PublishedBy,
    DateTimeOffset PublishedAtUtc,
    bool IsPinned,
    bool IsRead);

public sealed record CreateFacultyAnnouncementRequest(
    Guid? CollegeId,
    Guid? DepartmentId,
    Guid? TargetFacultyMemberId,
    string Title,
    string MessageBody,
    string Category,
    string Priority,
    bool IsPinned);

public sealed record FacultyPerformanceRecordDto(
    Guid Id,
    Guid FacultyMemberId,
    string FacultyName,
    Guid? AcademicYearId,
    string? AcademicYearName,
    PerformanceRecordType RecordType,
    string ReviewPeriodLabel,
    string Title,
    string Summary,
    decimal? Score,
    decimal? MaxScore,
    string? RatingLabel,
    PerformanceReviewStatus Status,
    string ReviewedBy,
    DateOnly RecordedDate);

public sealed record CreateFacultyPerformanceRecordRequest(
    Guid? CollegeId,
    Guid? AcademicYearId,
    PerformanceRecordType RecordType,
    string ReviewPeriodLabel,
    string Title,
    string Summary,
    decimal? Score,
    decimal? MaxScore,
    string? RatingLabel,
    PerformanceReviewStatus Status,
    DateOnly RecordedDate);
