using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Hr.Dtos;

namespace CollegeERP.Application.Hr.Abstractions;

public interface IHrCoreService
{
    Task<IReadOnlyList<HrDepartmentSummaryDto>> GetDepartmentsSummaryAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HrDesignationDto>> GetDesignationsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<HrDesignationDto> CreateDesignationAsync(CreateHrDesignationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrEmployeeDto>> GetEmployeesAsync(Guid? collegeId, string? search, CancellationToken cancellationToken = default);
    Task<HrEmployeeDto> OnboardEmployeeAsync(OnboardEmployeeRequest request, CancellationToken cancellationToken = default);
    Task<HrEmployeeDto> UpdateEmployeeAsync(Guid employeeId, UpdateEmployeeRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrLeavePolicyDto>> GetLeavePoliciesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<HrLeavePolicyDto> CreateLeavePolicyAsync(CreateHrLeavePolicyRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HrLeaveRequestDto>> GetLeaveRequestsAsync(Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrLeaveRequestDto> CreateLeaveRequestAsync(CreateHrLeaveRequest request, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrLeaveRequestDto> ReviewLeaveRequestAsync(Guid leaveRequestId, ReviewHrLeaveRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrAttendanceRecordDto>> GetAttendanceAsync(Guid? collegeId, Guid? employeeId, int? year, int? month, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrAttendanceRecordDto> RecordAttendanceAsync(RecordHrAttendanceRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrEmployeeDocumentDto>> GetEmployeeDocumentsAsync(Guid employeeId, Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrEmployeeDocumentDto> UploadEmployeeDocumentAsync(Guid employeeId, Guid? collegeId, string documentType, string title, DateOnly? expiryDate, string fileName, string contentType, Stream content, CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> DownloadEmployeeDocumentAsync(Guid documentId, Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrEmployeeDocumentDto> VerifyEmployeeDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrExitRequestDto>> GetExitRequestsAsync(Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrExitRequestDto> CreateExitRequestAsync(CreateHrExitRequest request, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrExitRequestDto> ApproveExitRequestAsync(Guid exitRequestId, ApproveHrExitRequest request, CancellationToken cancellationToken = default);
    Task<HrExitRequestDto> UpdateExitClearanceAsync(Guid exitRequestId, UpdateHrExitClearanceRequest request, CancellationToken cancellationToken = default);

    Task<HrReportDto> GetReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}

public interface IHrPayrollService
{
    Task<HrPayrollConfigurationDto> GetConfigurationAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<HrPayrollConfigurationDto> UpsertConfigurationAsync(UpsertHrPayrollConfigurationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StatutoryRuleDto>> GetStatutoryRulesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StatutoryRuleDto> CreateStatutoryRuleAsync(CreateStatutoryRuleRequest request, CancellationToken cancellationToken = default);
    Task<StatutoryRuleDto> ToggleStatutoryRuleAsync(Guid ruleId, Guid? collegeId, bool isActive, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SalaryStructureDto>> GetSalaryStructuresAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<SalaryStructureDto> CreateSalaryStructureAsync(CreateSalaryStructureRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrPayrollRunDto>> GetPayrollRunsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<HrPayrollRunDto> ProcessPayrollRunAsync(ProcessPayrollRunRequest request, CancellationToken cancellationToken = default);
    Task<HrPayrollRunDto> ApprovePayrollRunAsync(Guid runId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<HrPayrollRunDto> MarkPayrollRunPaidAsync(Guid runId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrPayslipDto>> GetPayslipsAsync(Guid? collegeId, Guid? payrollRunId, bool enforceSelf, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HrReimbursementClaimDto>> GetReimbursementsAsync(Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrReimbursementClaimDto> CreateReimbursementAsync(CreateReimbursementClaimRequest request, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<HrReimbursementClaimDto> ReviewReimbursementAsync(Guid claimId, ReviewReimbursementClaimRequest request, CancellationToken cancellationToken = default);
}
