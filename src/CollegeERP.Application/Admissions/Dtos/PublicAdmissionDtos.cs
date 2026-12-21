using CollegeERP.Domain.Admissions;

namespace CollegeERP.Application.Admissions.Dtos;

public sealed record PublicCollegeAnnouncementDto(
    Guid CollegeId,
    string Slug,
    string Name,
    string? ShortName,
    string? City,
    string? Country,
    string PrimaryColor,
    int OpenCycleCount,
    IReadOnlyList<string> OpenCycleTitles);

public sealed record PublicCourseOptionDto(
    Guid CourseId,
    string Code,
    string Name,
    string ProgramName,
    int IntakeCapacity,
    IReadOnlyList<PublicBranchOptionDto> Branches);

public sealed record PublicBranchOptionDto(
    Guid BranchId,
    string Code,
    string Name);

public sealed record PublicAdmissionCycleDto(
    Guid Id,
    string Code,
    string Title,
    string AnnouncementSummary,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal ApplicationFeeAmount,
    decimal AdmissionFeeAmount,
    string CurrencyCode,
    decimal DefaultMinimumPercentage,
    bool RequiresEntranceExam,
    bool RequiresCounseling,
    IReadOnlyList<AdmissionWorkflowStageConfigDto> WorkflowStages,
    AdmissionFormConfigDto? FormConfig,
    IReadOnlyList<AdmissionQuotaRuleDto> QuotaRules,
    IReadOnlyList<EntranceExamDto> EntranceExams,
    IReadOnlyList<CounselingSessionDto> CounselingSessions);

public sealed record PublicCollegePortalDto(
    Guid CollegeId,
    string Slug,
    string Name,
    string? ShortName,
    string PrimaryColor,
    string SecondaryColor,
    string? City,
    string? Country,
    string? WebsiteUrl,
    string PrimaryEmail,
    IReadOnlyList<PublicAdmissionCycleDto> OpenCycles,
    IReadOnlyList<PublicCourseOptionDto> Courses);

public sealed record SubmitPublicApplicationRequest(
    Guid AdmissionCycleId,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly DateOfBirth,
    string Gender,
    string Address,
    string City,
    string State,
    string Country,
    string? GuardianName,
    string? GuardianPhone,
    ReservationCategory Category,
    string PreviousQualification,
    string PreviousInstitution,
    string? PreviousBoard,
    decimal PreviousPercentage,
    int PassingYear,
    Guid PreferredCourseId,
    Guid? PreferredBranchId,
    Guid? SecondCourseId,
    Guid? SecondBranchId,
    IReadOnlyDictionary<string, string>? CustomFormValues,
    bool SubmitImmediately = true);

public sealed record SubmitPublicApplicationResponse(
    Guid ApplicationId,
    string ApplicationNumber,
    string TrackingAccessCode,
    decimal ApplicationFeeAmount,
    string CurrencyCode,
    AdmissionApplicationDetailDto Detail);

public sealed record TrackPublicApplicationRequest(
    string ApplicationNumber,
    string TrackingAccessCode);

public sealed record PublicAdmissionPaymentRequest(
    string ApplicationNumber,
    string TrackingAccessCode,
    PaymentPurpose Purpose,
    string PaymentMethod,
    string TransactionReference,
    string? Notes);

public sealed record PublicOfferResponseRequest(
    string ApplicationNumber,
    string TrackingAccessCode,
    bool Accept);
