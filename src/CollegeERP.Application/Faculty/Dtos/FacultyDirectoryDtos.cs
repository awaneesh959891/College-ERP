using CollegeERP.Domain.Faculty;

namespace CollegeERP.Application.Faculty.Dtos;

public sealed record FacultyFilterRequest(
    Guid? CollegeId = null,
    FacultyStatus? Status = null,
    Guid? DepartmentId = null,
    FacultyDesignation? Designation = null,
    EmploymentType? EmploymentType = null,
    string? SearchTerm = null,
    string? SortBy = null,
    string SortDirection = "desc",
    int PageNumber = 1,
    int PageSize = 20);

public sealed record FacultyListItemDto(
    Guid Id,
    Guid TenantId,
    string EmployeeCode,
    string FullName,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    Guid? PrimaryDepartmentId,
    string? PrimaryDepartmentName,
    FacultyDesignation Designation,
    EmploymentType EmploymentType,
    string? Specialization,
    DateOnly JoiningDate,
    decimal MaxWeeklyHours,
    decimal AllocatedWeeklyHours,
    int AssignedSubjectsCount,
    int AssignedClassesCount,
    FacultyStatus Status,
    bool OnboardingCompleted,
    Guid? UserId);

public sealed record FacultyDetailDto(
    Guid Id,
    Guid TenantId,
    Guid? UserId,
    string? LinkedUserEmail,
    string EmployeeCode,
    string FirstName,
    string? MiddleName,
    string LastName,
    string FullName,
    string Email,
    string PhoneNumber,
    string? AlternatePhone,
    DateOnly? DateOfBirth,
    string Gender,
    string? PhotoUrl,
    string AddressLine1,
    string City,
    string State,
    string Country,
    string? PostalCode,
    Guid? CampusId,
    string? CampusName,
    Guid? PrimaryDepartmentId,
    string? PrimaryDepartmentName,
    FacultyDesignation Designation,
    EmploymentType EmploymentType,
    string? Specialization,
    DateOnly JoiningDate,
    DateOnly? ProbationEndDate,
    DateOnly? RelievingDate,
    decimal MaxWeeklyHours,
    decimal AllocatedWeeklyHours,
    string? OfficeLocation,
    FacultyStatus Status,
    bool OnboardingCompleted,
    string? StatusReason,
    IReadOnlyList<FacultyQualificationDto> Qualifications,
    IReadOnlyList<FacultyEmploymentHistoryDto> EmploymentHistories,
    IReadOnlyList<FacultyDepartmentAssignmentDto> DepartmentAssignments,
    IReadOnlyList<FacultyDocumentDto> Documents);

public sealed record CreateFacultyRequest(
    Guid? CollegeId,
    string? EmployeeCode,
    string FirstName,
    string? MiddleName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly? DateOfBirth,
    string? Gender,
    string AddressLine1,
    string City,
    string State,
    string Country,
    string? PostalCode,
    Guid? CampusId,
    Guid? PrimaryDepartmentId,
    FacultyDesignation Designation,
    EmploymentType EmploymentType,
    string? Specialization,
    DateOnly JoiningDate,
    DateOnly? ProbationEndDate,
    decimal MaxWeeklyHours,
    string? OfficeLocation,
    Guid? UserId,
    bool StartActive = false);

public sealed record UpdateFacultyProfileRequest(
    Guid? CollegeId,
    string FirstName,
    string? MiddleName,
    string LastName,
    string PhoneNumber,
    string? AlternatePhone,
    DateOnly? DateOfBirth,
    string Gender,
    string AddressLine1,
    string City,
    string State,
    string Country,
    string? PostalCode,
    string? Specialization,
    string? OfficeLocation,
    string? PhotoUrl);

public sealed record UpdateFacultyEmploymentRequest(
    Guid? CollegeId,
    Guid? CampusId,
    Guid? PrimaryDepartmentId,
    FacultyDesignation Designation,
    EmploymentType EmploymentType,
    DateOnly? ProbationEndDate,
    decimal MaxWeeklyHours);

public sealed record UpdateFacultyStatusRequest(
    Guid? CollegeId,
    FacultyStatus Status,
    string? Reason,
    DateOnly? RelievingDate);

public sealed record LinkFacultyUserRequest(Guid? CollegeId, Guid? UserId);

public sealed record FacultyQualificationDto(
    Guid Id,
    string DegreeName,
    string FieldOfStudy,
    string Institution,
    string? UniversityOrBoard,
    int CompletionYear,
    string? GradeOrHonors,
    bool IsHighestQualification);

public sealed record UpsertFacultyQualificationRequest(
    Guid? CollegeId,
    Guid? Id,
    string DegreeName,
    string FieldOfStudy,
    string Institution,
    string? UniversityOrBoard,
    int CompletionYear,
    string? GradeOrHonors,
    bool IsHighestQualification);

public sealed record FacultyEmploymentHistoryDto(
    Guid Id,
    string OrganizationName,
    string RoleTitle,
    string? DepartmentName,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool IsCurrent,
    string? Responsibilities);

public sealed record UpsertFacultyEmploymentHistoryRequest(
    Guid? CollegeId,
    Guid? Id,
    string OrganizationName,
    string RoleTitle,
    string? DepartmentName,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool IsCurrent,
    string? Responsibilities);

public sealed record FacultyDepartmentAssignmentDto(
    Guid Id,
    Guid DepartmentId,
    string DepartmentName,
    string RoleTitle,
    bool IsPrimary,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    bool IsActive);

public sealed record CreateFacultyDepartmentAssignmentRequest(
    Guid? CollegeId,
    Guid DepartmentId,
    string RoleTitle,
    bool IsPrimary,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

public sealed record FacultyDocumentDto(
    Guid Id,
    string DocumentCategory,
    string DocumentName,
    string FileName,
    string ContentType,
    long SizeBytes,
    FacultyDocumentStatus Status,
    string? VerificationNotes,
    string? VerifiedBy,
    DateTimeOffset? VerifiedAtUtc,
    DateOnly? ExpiresOn,
    DateTimeOffset CreatedAtUtc);

public sealed record VerifyFacultyDocumentRequest(
    Guid? CollegeId,
    FacultyDocumentStatus Status,
    string? VerificationNotes);

public sealed record FacultyStatusCountDto(FacultyStatus Status, string Label, int Count);
public sealed record DepartmentFacultyCountDto(Guid? DepartmentId, string DepartmentName, int Count);

public sealed record FacultyWorkloadSummaryDto(
    Guid FacultyMemberId,
    string EmployeeCode,
    string FullName,
    string? DepartmentName,
    FacultyDesignation Designation,
    decimal MaxWeeklyHours,
    decimal AllocatedWeeklyHours,
    decimal TimetableHours,
    int AssignedSubjectsCount,
    int AssignedSectionsCount,
    decimal UtilizationPercentage,
    bool IsOverloaded);

public sealed record FacultyReportDto(
    Guid CollegeId,
    string CollegeName,
    int TotalFaculty,
    int ActiveFaculty,
    int OnboardingFaculty,
    int OnLeaveOrSabbaticalFaculty,
    decimal AverageWeeklyWorkloadHours,
    decimal AverageWorkloadUtilizationPercentage,
    int OverloadedFacultyCount,
    int PendingLeaveRequestsCount,
    int ActiveSubstitutionsCount,
    decimal AttendanceRatePercentage,
    decimal? AveragePerformanceScore,
    IReadOnlyList<FacultyStatusCountDto> ByStatus,
    IReadOnlyList<DepartmentFacultyCountDto> ByDepartment,
    IReadOnlyList<FacultyWorkloadSummaryDto> WorkloadRows);
