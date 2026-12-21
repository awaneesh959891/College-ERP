using CollegeERP.Domain.Administration;

namespace CollegeERP.Application.Administration.Dtos;

public sealed record DepartmentDto(
    Guid Id,
    Guid? CampusId,
    string? CampusName,
    string Code,
    string Name,
    string? ShortName,
    string? HeadOfDepartmentName,
    string? Email,
    string? PhoneNumber,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertDepartmentRequest(
    Guid? CollegeId,
    Guid? CampusId,
    string Code,
    string Name,
    string? ShortName,
    string? HeadOfDepartmentName,
    string? Email,
    string? PhoneNumber,
    string? Description,
    bool IsActive = true);

public sealed record AcademicProgramDto(
    Guid Id,
    Guid DepartmentId,
    string DepartmentName,
    string Code,
    string Name,
    DegreeLevel DegreeLevel,
    int DurationYears,
    int TotalSemesters,
    int TotalCredits,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertAcademicProgramRequest(
    Guid? CollegeId,
    Guid DepartmentId,
    string Code,
    string Name,
    DegreeLevel DegreeLevel,
    int DurationYears,
    int TotalSemesters,
    int TotalCredits,
    string? Description,
    bool IsActive = true);

public sealed record CourseDto(
    Guid Id,
    Guid ProgramId,
    string ProgramName,
    string Code,
    string Name,
    string? Description,
    CourseDeliveryMode DeliveryMode,
    int IntakeCapacity,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertCourseRequest(
    Guid? CollegeId,
    Guid ProgramId,
    string Code,
    string Name,
    string? Description,
    CourseDeliveryMode DeliveryMode,
    int IntakeCapacity,
    bool IsActive = true);

public sealed record BranchDto(
    Guid Id,
    Guid CourseId,
    string CourseName,
    Guid? DepartmentId,
    string? DepartmentName,
    string Code,
    string Name,
    string? SpecializationArea,
    int IntakeCapacity,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertBranchRequest(
    Guid? CollegeId,
    Guid CourseId,
    Guid? DepartmentId,
    string Code,
    string Name,
    string? SpecializationArea,
    int IntakeCapacity,
    bool IsActive = true);

public sealed record SubjectDto(
    Guid Id,
    Guid DepartmentId,
    string DepartmentName,
    Guid? BranchId,
    string? BranchName,
    int SemesterNumber,
    string Code,
    string Name,
    SubjectType SubjectType,
    decimal Credits,
    int MaxMarks,
    int PassingMarks,
    int WeeklyHours,
    bool IsElective,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertSubjectRequest(
    Guid? CollegeId,
    Guid DepartmentId,
    Guid? BranchId,
    int SemesterNumber,
    string Code,
    string Name,
    SubjectType SubjectType,
    decimal Credits,
    int MaxMarks,
    int PassingMarks,
    int WeeklyHours,
    bool IsElective,
    bool IsActive = true);

public sealed record SectionDto(
    Guid Id,
    Guid BranchId,
    string BranchName,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid? SemesterId,
    string? SemesterName,
    string Code,
    string Name,
    int MaxStrength,
    string? ClassAdvisorName,
    Guid? DefaultClassroomId,
    string? DefaultClassroomName,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertSectionRequest(
    Guid? CollegeId,
    Guid BranchId,
    Guid AcademicYearId,
    Guid? SemesterId,
    string Code,
    string Name,
    int MaxStrength,
    string? ClassAdvisorName,
    Guid? DefaultClassroomId,
    bool IsActive = true);
