using CollegeERP.Domain.Finance;

namespace CollegeERP.Application.Finance.Dtos;

public sealed record TaxConfigurationDto(
    Guid Id,
    string Code,
    string Name,
    decimal RatePercent,
    TaxCalculationMode CalculationMode,
    string? RegistrationNumber,
    bool IsDefault,
    bool IsActive,
    string? Description);

public sealed record UpsertTaxConfigurationRequest(
    Guid? CollegeId,
    Guid? Id,
    string Code,
    string Name,
    decimal RatePercent,
    TaxCalculationMode CalculationMode,
    string? RegistrationNumber,
    bool IsDefault,
    string? Description,
    bool IsActive = true);

public sealed record FeeStructureLineDto(
    Guid Id,
    string ComponentCode,
    string ComponentName,
    FeeComponentCategory Category,
    decimal Amount,
    Guid? TaxConfigurationId,
    string? TaxCode,
    decimal? TaxRatePercent,
    bool IsOptional,
    int DisplayOrder);

public sealed record FeeStructureDto(
    Guid Id,
    string Code,
    string Name,
    Guid? CourseId,
    string? CourseName,
    Guid? BranchId,
    string? BranchName,
    Guid? AcademicYearId,
    string? AcademicYearName,
    Guid? SemesterId,
    string? SemesterName,
    string CurrencyCode,
    int DueDaysAfterAssignment,
    int LateFeeGraceDays,
    LateFeeRuleType LateFeeRuleType,
    decimal LateFeeValue,
    decimal? LateFeeMaxCap,
    decimal TotalBaseAmount,
    decimal EstimatedTaxAmount,
    decimal TotalScheduledAmount,
    bool IsActive,
    string? Description,
    IReadOnlyList<FeeStructureLineDto> Lines);

public sealed record FeeStructureLineInput(
    string ComponentCode,
    string ComponentName,
    FeeComponentCategory Category,
    decimal Amount,
    Guid? TaxConfigurationId,
    bool IsOptional,
    int DisplayOrder);

public sealed record UpsertFeeStructureRequest(
    Guid? CollegeId,
    Guid? Id,
    string Code,
    string Name,
    Guid? CourseId,
    Guid? BranchId,
    Guid? AcademicYearId,
    Guid? SemesterId,
    string CurrencyCode,
    int DueDaysAfterAssignment,
    int LateFeeGraceDays,
    LateFeeRuleType LateFeeRuleType,
    decimal LateFeeValue,
    decimal? LateFeeMaxCap,
    string? Description,
    bool IsActive,
    IReadOnlyList<FeeStructureLineInput> Lines);

public sealed record InstallmentPlanTemplateDto(
    Guid Id,
    string Code,
    string Name,
    int InstallmentCount,
    int IntervalDays,
    string SplitPercentagesCsv,
    bool IsDefault,
    bool IsActive,
    string? Description);

public sealed record UpsertInstallmentPlanRequest(
    Guid? CollegeId,
    Guid? Id,
    string Code,
    string Name,
    int InstallmentCount,
    int IntervalDays,
    string SplitPercentagesCsv,
    bool IsDefault,
    string? Description,
    bool IsActive = true);

public sealed record ConcessionScholarshipSchemeDto(
    Guid Id,
    string Code,
    string Name,
    ConcessionOrScholarshipKind Kind,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? MaxCapAmount,
    string? SponsorName,
    bool RequiresApproval,
    bool IsActive,
    string? Description);

public sealed record UpsertConcessionSchemeRequest(
    Guid? CollegeId,
    Guid? Id,
    string Code,
    string Name,
    ConcessionOrScholarshipKind Kind,
    DiscountType DiscountType,
    decimal DiscountValue,
    decimal? MaxCapAmount,
    string? SponsorName,
    bool RequiresApproval,
    string? Description,
    bool IsActive = true);

public sealed record StudentFeeAssignmentDto(
    Guid Id,
    string AssignmentCode,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid FeeStructureId,
    string FeeStructureCode,
    string FeeStructureName,
    Guid? InstallmentPlanTemplateId,
    string? InstallmentPlanName,
    Guid? AcademicYearId,
    string? AcademicYearName,
    Guid? SemesterId,
    string? SemesterName,
    Guid? InvoiceId,
    string? InvoiceNumber,
    string CurrencyCode,
    decimal GrossAmount,
    decimal TaxAmount,
    decimal ConcessionAmount,
    decimal LateFeeAmount,
    decimal NetPayableAmount,
    decimal NetCollectedAmount,
    decimal BalanceAmount,
    DateOnly AssignedDate,
    DateOnly DueDate,
    string? Notes);

public sealed record AssignStudentFeeRequest(
    Guid? CollegeId,
    Guid StudentId,
    Guid FeeStructureId,
    Guid? InstallmentPlanTemplateId,
    Guid? ConcessionSchemeId,
    DateOnly? DueDate,
    string? BillingAddress,
    string? Notes);

public sealed record BatchAssignCourseFeeRequest(
    Guid? CollegeId,
    Guid FeeStructureId,
    Guid CourseId,
    Guid? SemesterId,
    Guid? InstallmentPlanTemplateId,
    DateOnly? DueDate,
    string? Notes);

public sealed record BatchAssignResultDto(
    int AssignedCount,
    int SkippedExistingCount,
    IReadOnlyList<StudentFeeAssignmentDto> CreatedAssignments);

public sealed record AwardConcessionRequest(
    Guid? CollegeId,
    Guid SchemeId,
    string? Justification);

public sealed record StudentConcessionAwardDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid StudentFeeAssignmentId,
    Guid SchemeId,
    string SchemeName,
    ConcessionOrScholarshipKind Kind,
    decimal DiscountAmount,
    string AwardedBy,
    DateTimeOffset AwardedAtUtc,
    string? Justification);

public sealed record LateFeeApplicationResultDto(
    int InvoicesEvaluated,
    int InvoicesUpdated,
    decimal TotalLateFeesAssessed,
    DateTimeOffset ExecutedAtUtc);
