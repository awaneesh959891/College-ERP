using CollegeERP.Domain.Placement;

namespace CollegeERP.Application.Placement.Dtos;

public sealed record PlacementRecruiterDto(
    Guid Id,
    Guid CompanyId,
    string CompanyName,
    string FullName,
    string Designation,
    string Email,
    string PhoneNumber,
    bool IsPrimaryContact,
    bool IsActive);

public sealed record PlacementCompanyDto(
    Guid Id,
    string Code,
    string Name,
    string Industry,
    string? WebsiteUrl,
    string? HeadquartersCity,
    CompanyTier Tier,
    CompanyStatus Status,
    string? Description,
    IReadOnlyList<PlacementRecruiterDto> Recruiters);

public sealed record CreatePlacementCompanyRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    string Industry,
    string? WebsiteUrl,
    string? HeadquartersCity,
    CompanyTier Tier,
    string? Description);

public sealed record CreatePlacementRecruiterRequest(
    Guid? CollegeId,
    string FullName,
    string Designation,
    string Email,
    string PhoneNumber,
    bool IsPrimaryContact);

public sealed record PlacementDriveDto(
    Guid Id,
    string DriveCode,
    Guid CompanyId,
    string CompanyName,
    Guid? RecruiterId,
    string? RecruiterName,
    string Title,
    string JobRole,
    OpportunityType OpportunityType,
    string Location,
    decimal PackageCtcMin,
    decimal PackageCtcMax,
    string CurrencyCode,
    DateTimeOffset ApplicationDeadlineUtc,
    DateTimeOffset? DriveDateUtc,
    PlacementDriveStatus Status,
    string SelectionStagesCsv,
    decimal MinimumCgpa,
    int MaxActiveBacklogs,
    string? AllowedBranchIdsCsv,
    int? MinimumYearOfStudy,
    bool AllowAlumni,
    int ApplicationsCount,
    int OffersIssuedCount);

public sealed record CreatePlacementDriveRequest(
    Guid? CollegeId,
    string DriveCode,
    Guid CompanyId,
    Guid? RecruiterId,
    Guid? AcademicYearId,
    string Title,
    string JobRole,
    OpportunityType OpportunityType,
    string Location,
    decimal PackageCtcMin,
    decimal PackageCtcMax,
    string CurrencyCode,
    DateTimeOffset ApplicationDeadlineUtc,
    DateTimeOffset? DriveDateUtc,
    string? SelectionStagesCsv,
    decimal MinimumCgpa,
    int MaxActiveBacklogs,
    string? AllowedBranchIdsCsv,
    int? MinimumYearOfStudy,
    bool AllowAlumni,
    string? Description);

public sealed record DriveEligibilityCheckDto(
    Guid DriveId,
    Guid StudentId,
    string StudentName,
    bool IsEligible,
    decimal StudentCgpa,
    int StudentActiveBacklogs,
    IReadOnlyList<string> FailureReasons);

public sealed record StudentResumeDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string Title,
    string FileName,
    string ContentType,
    long SizeBytes,
    string? SkillsCsv,
    string? PortfolioUrl,
    bool IsDefault,
    bool IsVerified,
    string? VerifiedBy);

public sealed record PlacementApplicationDto(
    Guid Id,
    string ApplicationNumber,
    Guid PlacementDriveId,
    string DriveTitle,
    string CompanyName,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid? StudentResumeId,
    string CurrentStage,
    PlacementApplicationStatus Status,
    decimal StudentCgpaSnapshot,
    int ActiveBacklogsSnapshot,
    string? StageNotes,
    DateTimeOffset AppliedAtUtc);

public sealed record SubmitPlacementApplicationRequest(
    Guid? CollegeId,
    Guid PlacementDriveId,
    Guid? StudentId,
    Guid? StudentResumeId);

public sealed record AdvancePlacementApplicationRequest(
    Guid? CollegeId,
    string StageName,
    PlacementApplicationStatus Status,
    string? StageNotes);

public sealed record PlacementInterviewScheduleDto(
    Guid Id,
    Guid PlacementDriveId,
    string DriveTitle,
    Guid PlacementApplicationId,
    string StudentName,
    string RoundName,
    int RoundNumber,
    DateTimeOffset ScheduledStartUtc,
    DateTimeOffset ScheduledEndUtc,
    InterviewMode Mode,
    string LocationOrMeetingLink,
    string PanelMembers,
    InterviewStatus Status,
    InterviewOutcome Outcome,
    decimal? FeedbackScore,
    string? FeedbackNotes);

public sealed record ScheduleInterviewRequest(
    Guid? CollegeId,
    Guid PlacementDriveId,
    Guid PlacementApplicationId,
    string RoundName,
    int RoundNumber,
    DateTimeOffset ScheduledStartUtc,
    DateTimeOffset ScheduledEndUtc,
    InterviewMode Mode,
    string LocationOrMeetingLink,
    string PanelMembers);

public sealed record RecordInterviewOutcomeRequest(
    Guid? CollegeId,
    InterviewOutcome Outcome,
    decimal? FeedbackScore,
    string? FeedbackNotes);

public sealed record PlacementOfferLetterDto(
    Guid Id,
    string OfferNumber,
    Guid PlacementDriveId,
    string DriveTitle,
    Guid PlacementApplicationId,
    Guid CompanyId,
    string CompanyName,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string JobTitle,
    decimal AnnualPackageCtc,
    string CurrencyCode,
    DateOnly? JoiningDate,
    DateTimeOffset OfferIssuedAtUtc,
    DateOnly? AcceptanceDeadlineDate,
    OfferLetterStatus Status,
    DateTimeOffset? StudentResponseAtUtc,
    string? OfferDocumentFileName,
    string? Remarks);

public sealed record IssueOfferLetterRequest(
    Guid? CollegeId,
    Guid PlacementApplicationId,
    string JobTitle,
    decimal AnnualPackageCtc,
    string CurrencyCode,
    DateOnly? JoiningDate,
    DateOnly? AcceptanceDeadlineDate,
    string? Remarks);

public sealed record RespondOfferLetterRequest(
    Guid? CollegeId,
    bool Accept,
    string? Remarks);

public sealed record StudentInternshipDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid? CompanyId,
    string CompanyName,
    string RoleTitle,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal MonthlyStipend,
    string CurrencyCode,
    string? FacultyMentorName,
    string? IndustrySupervisorName,
    InternshipStatus Status,
    string? EvaluationRemarks);

public sealed record CreateStudentInternshipRequest(
    Guid? CollegeId,
    Guid StudentId,
    Guid? CompanyId,
    string CompanyName,
    string RoleTitle,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal MonthlyStipend,
    string CurrencyCode,
    string? FacultyMentorName,
    string? IndustrySupervisorName);

public sealed record UpdateInternshipStatusRequest(
    Guid? CollegeId,
    InternshipStatus Status,
    DateOnly? EndDate,
    string? EvaluationRemarks);

public sealed record AlumniPlacementRecordDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    int GraduationYear,
    string CompanyName,
    string JobTitle,
    string? Location,
    decimal? AnnualPackage,
    string CurrencyCode,
    DateOnly EmploymentStartDate,
    bool IsCurrentRole,
    bool IsHigherStudies,
    string? InstitutionName,
    string? LinkedInUrl,
    string? VerifiedBy);

public sealed record CreateAlumniPlacementRequest(
    Guid? CollegeId,
    Guid StudentId,
    int GraduationYear,
    string CompanyName,
    string JobTitle,
    string? Location,
    decimal? AnnualPackage,
    string CurrencyCode,
    DateOnly EmploymentStartDate,
    bool IsCurrentRole,
    bool IsHigherStudies,
    string? InstitutionName,
    string? LinkedInUrl);

public sealed record CompanyPlacementCountDto(string CompanyName, int ApplicationsCount, int OffersCount);

public sealed record PlacementStatisticsDto(
    string CollegeName,
    int TotalCompanies,
    int OpenDrivesCount,
    int TotalApplications,
    int OffersIssuedCount,
    int OffersAcceptedCount,
    decimal PlacementRatePercent,
    decimal AveragePackageCtc,
    decimal HighestPackageCtc,
    int ActiveInternshipsCount,
    int AlumniRecordsCount,
    IReadOnlyList<CompanyPlacementCountDto> ByCompany);
