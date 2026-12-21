using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Finance.Abstractions;
using CollegeERP.Application.Finance.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/finance")]
[Produces("application/json", "application/problem+json")]
public sealed class FinanceSetupController(IFinanceSetupService setupService) : ControllerBase
{
    [HttpGet("taxes")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<IReadOnlyList<TaxConfigurationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TaxConfigurationDto>>> GetTaxes(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetTaxesAsync(collegeId, cancellationToken));

    [HttpPost("taxes")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<TaxConfigurationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TaxConfigurationDto>> UpsertTax(
        [FromBody] UpsertTaxConfigurationRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpsertTaxAsync(request, cancellationToken));

    [HttpGet("fee-structures")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<IReadOnlyList<FeeStructureDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FeeStructureDto>>> GetFeeStructures(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? courseId,
        [FromQuery] Guid? semesterId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetFeeStructuresAsync(collegeId, courseId, semesterId, cancellationToken));

    [HttpPost("fee-structures")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<FeeStructureDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<FeeStructureDto>> UpsertFeeStructure(
        [FromBody] UpsertFeeStructureRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpsertFeeStructureAsync(request, cancellationToken));

    [HttpGet("installment-plans")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<IReadOnlyList<InstallmentPlanTemplateDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InstallmentPlanTemplateDto>>> GetInstallmentPlans(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetInstallmentPlansAsync(collegeId, cancellationToken));

    [HttpPost("installment-plans")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<InstallmentPlanTemplateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<InstallmentPlanTemplateDto>> UpsertInstallmentPlan(
        [FromBody] UpsertInstallmentPlanRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpsertInstallmentPlanAsync(request, cancellationToken));

    [HttpGet("concession-schemes")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<IReadOnlyList<ConcessionScholarshipSchemeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ConcessionScholarshipSchemeDto>>> GetConcessionSchemes(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetConcessionSchemesAsync(collegeId, cancellationToken));

    [HttpPost("concession-schemes")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<ConcessionScholarshipSchemeDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ConcessionScholarshipSchemeDto>> UpsertConcessionScheme(
        [FromBody] UpsertConcessionSchemeRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.UpsertConcessionSchemeAsync(request, cancellationToken));

    [HttpGet("assignments")]
    [HasPermission(Permissions.Finance.Read)]
    [ProducesResponseType<IReadOnlyList<StudentFeeAssignmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StudentFeeAssignmentDto>>> GetAssignments(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        CancellationToken cancellationToken)
        => Ok(await setupService.GetStudentAssignmentsAsync(collegeId, studentId, cancellationToken));

    [HttpPost("assignments")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<StudentFeeAssignmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<StudentFeeAssignmentDto>> AssignFee(
        [FromBody] AssignStudentFeeRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await setupService.AssignFeeToStudentAsync(request, cancellationToken));

    [HttpPost("assignments/batch")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<BatchAssignResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BatchAssignResultDto>> BatchAssignCourseFee(
        [FromBody] BatchAssignCourseFeeRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.BatchAssignCourseFeeAsync(request, cancellationToken));

    [HttpPost("assignments/{assignmentId:guid}/concessions")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<StudentConcessionAwardDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StudentConcessionAwardDto>> AwardConcession(
        Guid assignmentId,
        [FromBody] AwardConcessionRequest request,
        CancellationToken cancellationToken)
        => Ok(await setupService.AwardConcessionAsync(assignmentId, request, cancellationToken));

    [HttpPost("late-fees/apply")]
    [HasPermission(Permissions.Finance.Manage)]
    [ProducesResponseType<LateFeeApplicationResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LateFeeApplicationResultDto>> ApplyOverdueLateFees(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await setupService.ApplyOverdueLateFeesAsync(collegeId, cancellationToken));
}
