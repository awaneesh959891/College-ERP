using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Administration.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/admin")]
[Produces("application/json", "application/problem+json")]
public sealed class CollegeGovernanceController(ICollegeGovernanceService service) : ControllerBase
{
    [HttpGet("overview")]
    [ProducesResponseType<AdminOverviewDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AdminOverviewDto>> GetOverview(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        EnsureAnyPermission(
            Permissions.Administration.StructureRead,
            Permissions.Administration.FacilitiesRead,
            Permissions.Administration.CalendarRead,
            Permissions.Administration.CommunicationsRead,
            Permissions.Colleges.Read,
            Permissions.Tenant.ProfileRead);

        return Ok(await service.GetOverviewAsync(collegeId, cancellationToken));
    }

    [HttpGet("notices")]
    [HasPermission(Permissions.Administration.CommunicationsRead)]
    [ProducesResponseType<PagedResponse<CollegeNoticeDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CollegeNoticeDto>>> GetNotices(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetNoticesAsync(request, cancellationToken));

    [HttpPost("notices")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType<CollegeNoticeDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CollegeNoticeDto>> CreateNotice(
        [FromBody] UpsertCollegeNoticeRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateNoticeAsync(request, cancellationToken));

    [HttpPut("notices/{id:guid}")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType<CollegeNoticeDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeNoticeDto>> UpdateNotice(
        Guid id,
        [FromBody] UpsertCollegeNoticeRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateNoticeAsync(id, request, cancellationToken));

    [HttpDelete("notices/{id:guid}")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteNotice(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteNoticeAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("notices/export")]
    [HasPermission(Permissions.Administration.CommunicationsRead)]
    public async Task<IActionResult> ExportNotices(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportNoticesAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("document-templates")]
    [HasPermission(Permissions.Administration.CommunicationsRead)]
    [ProducesResponseType<PagedResponse<DocumentTemplateDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<DocumentTemplateDto>>> GetDocumentTemplates(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetDocumentTemplatesAsync(request, cancellationToken));

    [HttpPost("document-templates")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType<DocumentTemplateDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<DocumentTemplateDto>> CreateDocumentTemplate(
        [FromBody] UpsertDocumentTemplateRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateDocumentTemplateAsync(request, cancellationToken));

    [HttpPut("document-templates/{id:guid}")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType<DocumentTemplateDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DocumentTemplateDto>> UpdateDocumentTemplate(
        Guid id,
        [FromBody] UpsertDocumentTemplateRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateDocumentTemplateAsync(id, request, cancellationToken));

    [HttpDelete("document-templates/{id:guid}")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteDocumentTemplate(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteDocumentTemplateAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("document-templates/export")]
    [HasPermission(Permissions.Administration.CommunicationsRead)]
    public async Task<IActionResult> ExportDocumentTemplates(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportDocumentTemplatesAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("approval-workflows")]
    [HasPermission(Permissions.Administration.CommunicationsRead)]
    [ProducesResponseType<PagedResponse<ApprovalWorkflowDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<ApprovalWorkflowDto>>> GetApprovalWorkflows(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.GetApprovalWorkflowsAsync(request, cancellationToken));

    [HttpPost("approval-workflows")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType<ApprovalWorkflowDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<ApprovalWorkflowDto>> CreateApprovalWorkflow(
        [FromBody] UpsertApprovalWorkflowRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await service.CreateApprovalWorkflowAsync(request, cancellationToken));

    [HttpPut("approval-workflows/{id:guid}")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType<ApprovalWorkflowDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApprovalWorkflowDto>> UpdateApprovalWorkflow(
        Guid id,
        [FromBody] UpsertApprovalWorkflowRequest request,
        CancellationToken cancellationToken)
        => Ok(await service.UpdateApprovalWorkflowAsync(id, request, cancellationToken));

    [HttpDelete("approval-workflows/{id:guid}")]
    [HasPermission(Permissions.Administration.CommunicationsManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteApprovalWorkflow(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await service.DeleteApprovalWorkflowAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("approval-workflows/export")]
    [HasPermission(Permissions.Administration.CommunicationsRead)]
    public async Task<IActionResult> ExportApprovalWorkflows(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await service.ExportApprovalWorkflowsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private void EnsureAnyPermission(params string[] allowedPermissions)
    {
        var userPerms = User.FindAll("perm").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!allowedPermissions.Any(userPerms.Contains))
        {
            throw new ForbiddenAccessException();
        }
    }
}
