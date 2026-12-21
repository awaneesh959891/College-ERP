using CollegeERP.Domain.Hr;

namespace CollegeERP.Application.Hr.Dtos;

public sealed record HrDesignationDto(
    Guid Id,
    string Code,
    string Title,
    string GradeLevel,
    decimal MinMonthlySalary,
    decimal MaxMonthlySalary,
    bool IsActive);

public sealed record CreateHrDesignationRequest(
    Guid? CollegeId,
    string Code,
    string Title,
    string GradeLevel,
    decimal MinMonthlySalary,
    decimal MaxMonthlySalary);

public sealed record HrDepartmentSummaryDto(
    Guid Id,
    string Code,
    string Name,
    int ActiveEmployeesCount);

public sealed record HrEmployeeDto(
    Guid Id,
    string EmployeeCode,
    string FirstName,
    string LastName,
    string FullName,
    string Email,
    string PhoneNumber,
    Guid? UserId,
    Guid? DepartmentId,
    string? DepartmentName,
    Guid? DesignationId,
    string? DesignationTitle,
    Guid? ReportingManagerId,
    string? ReportingManagerName,
    Guid? SalaryStructureId,
    string? SalaryStructureName,
    DateOnly DateOfJoining,
    HrEmploymentType EmploymentType,
    HrEmploymentStatus Status,
    decimal BaseMonthlySalary,
    decimal AnnualCtc,
    string CurrencyCode,
    string? BankName,
    string? BankAccountMasked,
    string? TaxIdentifier,
    bool OnboardingChecklistCompleted,
    DateTimeOffset? OnboardedAtUtc,
    DateOnly? ExitDate);

public sealed record OnboardEmployeeRequest(
    Guid? CollegeId,
    string EmployeeCode,
    string FirstName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly DateOfJoining,
    HrEmploymentType EmploymentType,
    Guid? DepartmentId,
    Guid? DesignationId,
    Guid? ReportingManagerId,
    Guid? SalaryStructureId,
    decimal BaseMonthlySalary,
    decimal AnnualCtc,
    string CurrencyCode,
    string? BankName,
    string? BankAccountMasked,
    string? TaxIdentifier,
    Guid? UserId,
    Guid? FacultyProfileId,
    bool MarkOnboardingCompleted);

public sealed record UpdateEmployeeRequest(
    Guid? CollegeId,
    Guid? DepartmentId,
    Guid? DesignationId,
    Guid? ReportingManagerId,
    Guid? SalaryStructureId,
    decimal BaseMonthlySalary,
    decimal AnnualCtc,
    HrEmploymentStatus Status,
    string? BankName,
    string? BankAccountMasked,
    string? TaxIdentifier,
    bool CompleteOnboardingNow);

public sealed record HrLeavePolicyDto(
    Guid Id,
    string Code,
    string Name,
    decimal AnnualAllocationDays,
    decimal MaxCarryForwardDays,
    bool IsPaidLeave,
    int RequiredApprovalSteps,
    Guid? ApprovalWorkflowId,
    bool IsActive);

public sealed record CreateHrLeavePolicyRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    decimal AnnualAllocationDays,
    decimal MaxCarryForwardDays,
    bool IsPaidLeave,
    int RequiredApprovalSteps,
    Guid? ApprovalWorkflowId);

public sealed record HrLeaveRequestDto(
    Guid Id,
    string RequestNumber,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    Guid LeavePolicyId,
    string LeavePolicyName,
    DateOnly FromDate,
    DateOnly ToDate,
    decimal TotalDays,
    string Reason,
    int CurrentApprovalStep,
    int TotalApprovalSteps,
    HrLeaveRequestStatus Status,
    string? ApprovalNotes,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAtUtc);

public sealed record CreateHrLeaveRequest(
    Guid? CollegeId,
    Guid? EmployeeId,
    Guid LeavePolicyId,
    DateOnly FromDate,
    DateOnly ToDate,
    string Reason);

public sealed record ReviewHrLeaveRequest(
    Guid? CollegeId,
    bool Approve,
    string? Notes);

public sealed record HrAttendanceRecordDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    DateOnly AttendanceDate,
    HrAttendanceStatus Status,
    DateTimeOffset? CheckInAtUtc,
    DateTimeOffset? CheckOutAtUtc,
    decimal WorkedHours,
    decimal OvertimeHours,
    string? Remarks);

public sealed record RecordHrAttendanceRequest(
    Guid? CollegeId,
    Guid EmployeeId,
    DateOnly AttendanceDate,
    HrAttendanceStatus Status,
    DateTimeOffset? CheckInAtUtc,
    DateTimeOffset? CheckOutAtUtc,
    decimal WorkedHours,
    decimal OvertimeHours,
    string? Remarks);

public sealed record HrEmployeeDocumentDto(
    Guid Id,
    Guid EmployeeId,
    string EmployeeName,
    string DocumentType,
    string Title,
    string FileName,
    string ContentType,
    long SizeBytes,
    bool IsVerified,
    string? VerifiedBy,
    DateOnly? ExpiryDate);

public sealed record HrExitRequestDto(
    Guid Id,
    string ExitNumber,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    DateOnly ResignationDate,
    DateOnly RequestedLastWorkingDate,
    DateOnly? ApprovedLastWorkingDate,
    HrExitType ExitType,
    string Reason,
    HrExitStatus Status,
    bool ItClearanceDone,
    bool FinanceClearanceDone,
    bool LibraryClearanceDone,
    bool HrExitInterviewDone,
    decimal FullAndFinalAmount,
    string? SettlementNotes,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAtUtc);

public sealed record CreateHrExitRequest(
    Guid? CollegeId,
    Guid? EmployeeId,
    DateOnly ResignationDate,
    DateOnly RequestedLastWorkingDate,
    HrExitType ExitType,
    string Reason);

public sealed record ApproveHrExitRequest(
    Guid? CollegeId,
    DateOnly ApprovedLastWorkingDate);

public sealed record UpdateHrExitClearanceRequest(
    Guid? CollegeId,
    bool ItClearanceDone,
    bool FinanceClearanceDone,
    bool LibraryClearanceDone,
    bool HrExitInterviewDone,
    decimal FullAndFinalAmount,
    string? SettlementNotes,
    bool MarkCompleted);

public sealed record HrPayrollConfigurationDto(
    Guid Id,
    string CurrencyCode,
    PayrollPayFrequency PayFrequency,
    int StandardWorkingDaysPerMonth,
    int PayDayOfMonth,
    bool AutoDeductUnpaidLeave,
    bool IsActive);

public sealed record UpsertHrPayrollConfigurationRequest(
    Guid? CollegeId,
    string CurrencyCode,
    PayrollPayFrequency PayFrequency,
    int StandardWorkingDaysPerMonth,
    int PayDayOfMonth,
    bool AutoDeductUnpaidLeave);

public sealed record StatutoryRuleDto(
    Guid Id,
    string Code,
    string Name,
    StatutoryRuleCategory Category,
    StatutoryCalculationMethod CalculationMethod,
    StatutoryRuleParty AppliesTo,
    decimal RatePercent,
    decimal FlatAmount,
    decimal? WageCeiling,
    decimal? MinThreshold,
    string? ProgressiveSlabsJson,
    int DisplayOrder,
    bool IsActive);

public sealed record CreateStatutoryRuleRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    StatutoryRuleCategory Category,
    StatutoryCalculationMethod CalculationMethod,
    StatutoryRuleParty AppliesTo,
    decimal RatePercent,
    decimal FlatAmount,
    decimal? WageCeiling,
    decimal? MinThreshold,
    IReadOnlyList<StatutoryTaxSlab>? ProgressiveSlabs,
    int DisplayOrder);

public sealed record SalaryComponentInput(
    string Name,
    SalaryComponentKind Kind,
    SalaryComponentValueType ValueType,
    decimal Value,
    bool IsTaxable,
    int DisplayOrder);

public sealed record SalaryComponentDto(
    Guid Id,
    string Name,
    SalaryComponentKind Kind,
    SalaryComponentValueType ValueType,
    decimal Value,
    bool IsTaxable,
    int DisplayOrder);

public sealed record SalaryStructureDto(
    Guid Id,
    string Code,
    string Name,
    string? Description,
    bool IsActive,
    IReadOnlyList<SalaryComponentDto> Components);

public sealed record CreateSalaryStructureRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    string? Description,
    IReadOnlyList<SalaryComponentInput> Components);

public sealed record HrPayrollRunDto(
    Guid Id,
    string RunNumber,
    int Year,
    int Month,
    string CurrencyCode,
    PayrollRunStatus Status,
    int TotalEmployees,
    decimal TotalGrossPay,
    decimal TotalDeductions,
    decimal TotalEmployerContributions,
    decimal TotalNetPay,
    DateTimeOffset ProcessedAtUtc,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAtUtc,
    DateTimeOffset? PaidAtUtc);

public sealed record ProcessPayrollRunRequest(
    Guid? CollegeId,
    int Year,
    int Month);

public sealed record HrPayslipLineDto(string Name, decimal Amount);

public sealed record HrPayslipDto(
    Guid Id,
    string PayslipNumber,
    Guid PayrollRunId,
    int Year,
    int Month,
    string CurrencyCode,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    decimal PayableDays,
    decimal LopDays,
    decimal BaseSalary,
    decimal GrossEarnings,
    decimal ApprovedReimbursementsAmount,
    decimal PreTaxDeductions,
    decimal StatutoryDeductions,
    decimal EmployerContributions,
    decimal NetPay,
    IReadOnlyList<HrPayslipLineDto> EarningsBreakdown,
    IReadOnlyList<HrPayslipLineDto> DeductionsBreakdown,
    IReadOnlyList<EvaluatedStatutoryRule> StatutoryBreakdown);

public sealed record HrReimbursementClaimDto(
    Guid Id,
    string ClaimNumber,
    Guid EmployeeId,
    string EmployeeCode,
    string EmployeeName,
    string Category,
    DateOnly ExpenseDate,
    decimal Amount,
    string CurrencyCode,
    string Description,
    ReimbursementStatus Status,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAtUtc,
    string? ReviewNotes,
    Guid? PaidInPayrollRunId);

public sealed record CreateReimbursementClaimRequest(
    Guid? CollegeId,
    Guid? EmployeeId,
    string Category,
    DateOnly ExpenseDate,
    decimal Amount,
    string Description);

public sealed record ReviewReimbursementClaimRequest(
    Guid? CollegeId,
    bool Approve,
    string? Notes);

public sealed record HrReportDto(
    string CollegeName,
    int TotalEmployees,
    int ActiveEmployees,
    int OnboardingEmployees,
    int OnNoticeOrExited,
    int PendingLeaveRequests,
    int OpenExitRequests,
    int PendingReimbursements,
    decimal MonthlyPayrollRunTotal,
    IReadOnlyList<HrDepartmentSummaryDto> ByDepartment,
    IReadOnlyList<HrEmployeeDto> Employees);
