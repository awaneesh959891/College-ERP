using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Hr.Abstractions;
using CollegeERP.Application.Hr.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/hr/payroll")]
[Produces("application/json", "application/problem+json")]
public sealed class PayrollController(IHrPayrollService payrollService) : ControllerBase
{
    [HttpGet("configuration")]
    [HasPermission(Permissions.Hr.Read)]
    [ProducesResponseType<HrPayrollConfigurationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrPayrollConfigurationDto>> GetConfiguration(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await payrollService.GetConfigurationAsync(collegeId, cancellationToken));

    [HttpPut("configuration")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<HrPayrollConfigurationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrPayrollConfigurationDto>> UpsertConfiguration(
        [FromBody] UpsertHrPayrollConfigurationRequest request,
        CancellationToken cancellationToken)
        => Ok(await payrollService.UpsertConfigurationAsync(request, cancellationToken));

    [HttpGet("statutory-rules")]
    [HasPermission(Permissions.Hr.Read)]
    [ProducesResponseType<IReadOnlyList<StatutoryRuleDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StatutoryRuleDto>>> GetStatutoryRules(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await payrollService.GetStatutoryRulesAsync(collegeId, cancellationToken));

    [HttpPost("statutory-rules")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<StatutoryRuleDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StatutoryRuleDto>> CreateStatutoryRule(
        [FromBody] CreateStatutoryRuleRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await payrollService.CreateStatutoryRuleAsync(request, cancellationToken));

    [HttpPost("statutory-rules/{ruleId:guid}/toggle")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<StatutoryRuleDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StatutoryRuleDto>> ToggleStatutoryRule(
        Guid ruleId,
        [FromQuery] Guid? collegeId,
        [FromQuery] bool isActive,
        CancellationToken cancellationToken)
        => Ok(await payrollService.ToggleStatutoryRuleAsync(ruleId, collegeId, isActive, cancellationToken));

    [HttpGet("salary-structures")]
    [HasPermission(Permissions.Hr.Read)]
    [ProducesResponseType<IReadOnlyList<SalaryStructureDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SalaryStructureDto>>> GetSalaryStructures(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await payrollService.GetSalaryStructuresAsync(collegeId, cancellationToken));

    [HttpPost("salary-structures")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<SalaryStructureDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SalaryStructureDto>> CreateSalaryStructure(
        [FromBody] CreateSalaryStructureRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await payrollService.CreateSalaryStructureAsync(request, cancellationToken));

    [HttpGet("runs")]
    [HasPermission(Permissions.Hr.Read)]
    [ProducesResponseType<IReadOnlyList<HrPayrollRunDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrPayrollRunDto>>> GetPayrollRuns(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await payrollService.GetPayrollRunsAsync(collegeId, cancellationToken));

    [HttpPost("runs")]
    [HasPermission(Permissions.Hr.Manage)]
    [ProducesResponseType<HrPayrollRunDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrPayrollRunDto>> ProcessPayrollRun(
        [FromBody] ProcessPayrollRunRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await payrollService.ProcessPayrollRunAsync(request, cancellationToken));

    [HttpPost("runs/{runId:guid}/approve")]
    [HasPermission(Permissions.Hr.Approve)]
    [ProducesResponseType<HrPayrollRunDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrPayrollRunDto>> ApprovePayrollRun(
        Guid runId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await payrollService.ApprovePayrollRunAsync(runId, collegeId, cancellationToken));

    [HttpPost("runs/{runId:guid}/pay")]
    [HasPermission(Permissions.Hr.Approve)]
    [ProducesResponseType<HrPayrollRunDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrPayrollRunDto>> MarkPayrollRunPaid(
        Guid runId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await payrollService.MarkPayrollRunPaidAsync(runId, collegeId, cancellationToken));

    [HttpGet("payslips")]
    [ProducesResponseType<IReadOnlyList<HrPayslipDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrPayslipDto>>> GetPayslips(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? payrollRunId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Read);
        return Ok(await payrollService.GetPayslipsAsync(collegeId, payrollRunId, enforceSelf, cancellationToken));
    }

    [HttpGet("reimbursements")]
    [ProducesResponseType<IReadOnlyList<HrReimbursementClaimDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<HrReimbursementClaimDto>>> GetReimbursements(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Read);
        return Ok(await payrollService.GetReimbursementsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("reimbursements")]
    [ProducesResponseType<HrReimbursementClaimDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<HrReimbursementClaimDto>> CreateReimbursement(
        [FromBody] CreateReimbursementClaimRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = EnsureStaffOrSelf(Permissions.Hr.Manage);
        return Created(string.Empty, await payrollService.CreateReimbursementAsync(request, enforceSelf, cancellationToken));
    }

    [HttpPost("reimbursements/{claimId:guid}/review")]
    [HasPermission(Permissions.Hr.Approve)]
    [ProducesResponseType<HrReimbursementClaimDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<HrReimbursementClaimDto>> ReviewReimbursement(
        Guid claimId,
        [FromBody] ReviewReimbursementClaimRequest request,
        CancellationToken cancellationToken)
        => Ok(await payrollService.ReviewReimbursementAsync(claimId, request, cancellationToken));

    private bool EnsureStaffOrSelf(string staffPermission)
    {
        if (User.HasClaim("perm", staffPermission)) return false;
        if (User.HasClaim("perm", Permissions.Hr.Self)) return true;
        throw new ForbiddenAccessException($"Missing required permission '{staffPermission}' or '{Permissions.Hr.Self}'.");
    }
}
