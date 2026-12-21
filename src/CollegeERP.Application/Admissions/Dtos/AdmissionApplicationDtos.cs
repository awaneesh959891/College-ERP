using CollegeERP.Domain.Admissions;

namespace CollegeERP.Application.Admissions.Dtos;

public sealed class AdmissionApplicationFilterRequest
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SearchTerm { get; init; }
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; }
    public Guid? CollegeId { get; init; }
    public Guid? AdmissionCycleId { get; init; }
    public Guid? CourseId { get; init; }
    public AdmissionStage? Stage { get; init; }
    public ReservationCategory? Category { get; init; }
}

public sealed record AdmissionApplicationListItemDto(
    Guid Id,
    Guid AdmissionCycleId,
    string AdmissionCycleTitle,
    string ApplicationNumber,
    string FullName,
    string Email,
    string PhoneNumber,
    ReservationCategory Category,
    string PreferredCourseName,
    string? PreferredBranchName,
    decimal PreviousPercentage,
    decimal? EntranceExamScore,
    decimal MeritScore,
    int? MeritRank,
    AdmissionStage CurrentStage,
    bool? IsEligible,
    bool ApplicationFeePaid,
    bool AdmissionFeePaid,
    string? GeneratedStudentId,
    DateTimeOffset? SubmittedAtUtc,
    DateTimeOffset CreatedAtUtc);

public sealed record AdmissionApplicationHistoryDto(
    Guid Id,
    AdmissionStage FromStage,
    AdmissionStage ToStage,
    string Action,
    string? Remarks,
    string ActorName,
    DateTimeOffset OccurredAtUtc);

public sealed record AdmissionDocumentDto(
    Guid Id,
    string DocumentTypeCode,
    string DocumentName,
    string FileName,
    string ContentType,
    long SizeBytes,
    AdmissionDocumentStatus Status,
    string? VerificationRemarks,
    string? VerifiedBy,
    DateTimeOffset? VerifiedAtUtc,
    DateTimeOffset CreatedAtUtc);

public sealed record AdmissionPaymentDto(
    Guid Id,
    PaymentPurpose Purpose,
    decimal Amount,
    string CurrencyCode,
    string PaymentMethod,
    string TransactionReference,
    string ReceiptNumber,
    AdmissionPaymentStatus Status,
    DateTimeOffset PaidAtUtc,
    string? Notes);

public sealed record SeatAllocationDto(
    Guid Id,
    Guid AdmissionCycleId,
    Guid ApplicationId,
    string ApplicationNumber,
    string ApplicantName,
    Guid CourseId,
    string CourseName,
    Guid? BranchId,
    string? BranchName,
    ReservationCategory AllocatedCategory,
    int MeritRankSnapshot,
    int? WaitlistPosition,
    SeatAllocationStatus Status,
    DateTimeOffset AllocatedAtUtc,
    DateTimeOffset? ExpiresAtUtc,
    string? Remarks);

public sealed record AdmissionOfferLetterDto(
    Guid Id,
    Guid ApplicationId,
    Guid SeatAllocationId,
    string OfferNumber,
    string? TemplateCode,
    string SubjectLine,
    string RenderedBody,
    string TuitionFeeSummary,
    DateTimeOffset ValidUntilUtc,
    OfferLetterStatus Status,
    DateTimeOffset IssuedAtUtc,
    DateTimeOffset? RespondedAtUtc);

public sealed record EnrolledStudentRecordDto(
    Guid Id,
    Guid ApplicationId,
    string StudentIdNumber,
    string FullName,
    string Email,
    string PhoneNumber,
    string AcademicYearName,
    string CourseName,
    string? BranchName,
    string? SectionName,
    ReservationCategory Category,
    DateOnly AdmissionDate,
    DateTimeOffset EnrolledAtUtc);

public sealed record AdmissionApplicationDetailDto(
    Guid Id,
    Guid CollegeId,
    string CollegeName,
    Guid AdmissionCycleId,
    string AdmissionCycleTitle,
    string ApplicationNumber,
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
    string PreferredCourseName,
    Guid? PreferredBranchId,
    string? PreferredBranchName,
    Guid? SecondCourseId,
    string? SecondCourseName,
    Guid? SecondBranchId,
    string? SecondBranchName,
    IReadOnlyDictionary<string, string> CustomFormValues,
    decimal? EntranceExamScore,
    decimal MeritScore,
    int? MeritRank,
    AdmissionStage CurrentStage,
    bool? IsEligible,
    string? EligibilityNotes,
    string? ReviewNotes,
    string? RejectionReason,
    bool ApplicationFeePaid,
    bool AdmissionFeePaid,
    decimal RequiredApplicationFee,
    decimal RequiredAdmissionFee,
    string CurrencyCode,
    string? GeneratedStudentId,
    Guid? AssignedSectionId,
    DateTimeOffset? SubmittedAtUtc,
    DateTimeOffset? ApprovedAtUtc,
    DateTimeOffset? EnrolledAtUtc,
    IReadOnlyList<AdmissionWorkflowStageConfigDto> WorkflowStages,
    IReadOnlyList<AdmissionDocumentDto> Documents,
    IReadOnlyList<AdmissionPaymentDto> Payments,
    SeatAllocationDto? SeatAllocation,
    AdmissionOfferLetterDto? OfferLetter,
    EnrolledStudentRecordDto? EnrolledRecord,
    IReadOnlyList<AdmissionApplicationHistoryDto> Timeline);

public sealed record VerifyAdmissionDocumentRequest(
    Guid? CollegeId,
    AdmissionDocumentStatus Status,
    string? Remarks);

public sealed record EvaluateEligibilityRequest(
    Guid? CollegeId,
    bool? OverrideEligible,
    string? Notes);

public sealed record GenerateMeritListRequest(
    Guid? CollegeId,
    Guid AdmissionCycleId,
    Guid? CourseId,
    decimal QualificationWeightPercent = 60m,
    decimal EntranceWeightPercent = 40m);

public sealed record MeritListEntryDto(
    int Rank,
    Guid ApplicationId,
    string ApplicationNumber,
    string ApplicantName,
    ReservationCategory Category,
    string CourseName,
    decimal PreviousPercentage,
    decimal? EntranceExamScore,
    decimal MeritScore,
    AdmissionStage CurrentStage);

public sealed record RunSeatAllocationRequest(
    Guid? CollegeId,
    Guid AdmissionCycleId,
    Guid? CourseId,
    int OfferExpiryDays = 7);

public sealed record SeatAllocationRunSummaryDto(
    int TotalEvaluated,
    int AllocatedCount,
    int WaitlistedCount,
    IReadOnlyList<SeatAllocationDto> Allocations);

public sealed record PromoteWaitlistedRequest(
    Guid? CollegeId,
    int OfferExpiryDays = 7,
    string? Remarks = null);

public sealed record DecideApplicationRequest(
    Guid? CollegeId,
    bool Approve,
    string? Remarks);

public sealed record AdvanceStageRequest(
    Guid? CollegeId,
    AdmissionStage TargetStage,
    string? Remarks);

public sealed record IssueOfferLetterRequest(
    Guid? CollegeId,
    int ValidDays = 14,
    string? CustomTuitionSummary = null);

public sealed record RecordAdmissionPaymentRequest(
    Guid? CollegeId,
    PaymentPurpose Purpose,
    decimal Amount,
    string PaymentMethod,
    string TransactionReference,
    string? Notes);

public sealed record ConfirmEnrollmentRequest(
    Guid? CollegeId,
    Guid? SectionId,
    string? Remarks);

public sealed record AdmissionStageCountDto(
    AdmissionStage Stage,
    string Label,
    int Count);

public sealed record CourseAdmissionSummaryDto(
    Guid CourseId,
    string CourseCode,
    string CourseName,
    int TotalApplicants,
    int TotalSeats,
    int AllocatedSeats,
    int WaitlistedCount,
    int EnrolledCount);

public sealed record CategoryCountDto(
    ReservationCategory Category,
    int Count);

public sealed record AdmissionReportDto(
    Guid CollegeId,
    string CollegeName,
    Guid? AdmissionCycleId,
    int TotalApplications,
    int EligibleCount,
    int AllocatedSeatsCount,
    int WaitlistedCount,
    int ApprovedCount,
    int EnrolledCount,
    int RejectedCount,
    decimal TotalApplicationFeesCollected,
    decimal TotalAdmissionFeesCollected,
    IReadOnlyList<AdmissionStageCountDto> FunnelByStage,
    IReadOnlyList<CourseAdmissionSummaryDto> CourseBreakdown,
    IReadOnlyList<CategoryCountDto> CategoryDistribution);
