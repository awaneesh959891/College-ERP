using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Administration.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/admin/structure")]
[Produces("application/json", "application/problem+json")]
public sealed class AcademicStructureController(IAcademicStructureService structureService) : ControllerBase
{
    [HttpGet("departments")]
    [HasPermission(Permissions.Administration.StructureRead)]
    [ProducesResponseType<PagedResponse<DepartmentDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<DepartmentDto>>> GetDepartments(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.GetDepartmentsAsync(request, cancellationToken));

    [HttpPost("departments")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<DepartmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<DepartmentDto>> CreateDepartment(
        [FromBody] UpsertDepartmentRequest request,
        CancellationToken cancellationToken)
    {
        var created = await structureService.CreateDepartmentAsync(request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPut("departments/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<DepartmentDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DepartmentDto>> UpdateDepartment(
        Guid id,
        [FromBody] UpsertDepartmentRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.UpdateDepartmentAsync(id, request, cancellationToken));

    [HttpDelete("departments/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteDepartment(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await structureService.DeleteDepartmentAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("departments/import")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportDepartments(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await structureService.ImportDepartmentsAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("departments/export")]
    [HasPermission(Permissions.Administration.StructureRead)]
    public async Task<IActionResult> ExportDepartments(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await structureService.ExportDepartmentsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("programs")]
    [HasPermission(Permissions.Administration.StructureRead)]
    [ProducesResponseType<PagedResponse<AcademicProgramDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<AcademicProgramDto>>> GetPrograms(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.GetProgramsAsync(request, cancellationToken));

    [HttpPost("programs")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<AcademicProgramDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AcademicProgramDto>> CreateProgram(
        [FromBody] UpsertAcademicProgramRequest request,
        CancellationToken cancellationToken)
    {
        var created = await structureService.CreateProgramAsync(request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPut("programs/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<AcademicProgramDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AcademicProgramDto>> UpdateProgram(
        Guid id,
        [FromBody] UpsertAcademicProgramRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.UpdateProgramAsync(id, request, cancellationToken));

    [HttpDelete("programs/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteProgram(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await structureService.DeleteProgramAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("programs/import")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportPrograms(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await structureService.ImportProgramsAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("programs/export")]
    [HasPermission(Permissions.Administration.StructureRead)]
    public async Task<IActionResult> ExportPrograms(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await structureService.ExportProgramsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("courses")]
    [HasPermission(Permissions.Administration.StructureRead)]
    [ProducesResponseType<PagedResponse<CourseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<CourseDto>>> GetCourses(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.GetCoursesAsync(request, cancellationToken));

    [HttpPost("courses")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<CourseDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CourseDto>> CreateCourse(
        [FromBody] UpsertCourseRequest request,
        CancellationToken cancellationToken)
    {
        var created = await structureService.CreateCourseAsync(request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPut("courses/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<CourseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CourseDto>> UpdateCourse(
        Guid id,
        [FromBody] UpsertCourseRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.UpdateCourseAsync(id, request, cancellationToken));

    [HttpDelete("courses/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCourse(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await structureService.DeleteCourseAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("courses/import")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportCourses(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await structureService.ImportCoursesAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("courses/export")]
    [HasPermission(Permissions.Administration.StructureRead)]
    public async Task<IActionResult> ExportCourses(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await structureService.ExportCoursesAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("branches")]
    [HasPermission(Permissions.Administration.StructureRead)]
    [ProducesResponseType<PagedResponse<BranchDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<BranchDto>>> GetBranches(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.GetBranchesAsync(request, cancellationToken));

    [HttpPost("branches")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<BranchDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<BranchDto>> CreateBranch(
        [FromBody] UpsertBranchRequest request,
        CancellationToken cancellationToken)
    {
        var created = await structureService.CreateBranchAsync(request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPut("branches/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<BranchDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BranchDto>> UpdateBranch(
        Guid id,
        [FromBody] UpsertBranchRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.UpdateBranchAsync(id, request, cancellationToken));

    [HttpDelete("branches/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteBranch(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await structureService.DeleteBranchAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("branches/import")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportBranches(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await structureService.ImportBranchesAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("branches/export")]
    [HasPermission(Permissions.Administration.StructureRead)]
    public async Task<IActionResult> ExportBranches(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await structureService.ExportBranchesAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("subjects")]
    [HasPermission(Permissions.Administration.StructureRead)]
    [ProducesResponseType<PagedResponse<SubjectDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<SubjectDto>>> GetSubjects(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.GetSubjectsAsync(request, cancellationToken));

    [HttpPost("subjects")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<SubjectDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SubjectDto>> CreateSubject(
        [FromBody] UpsertSubjectRequest request,
        CancellationToken cancellationToken)
    {
        var created = await structureService.CreateSubjectAsync(request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPut("subjects/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<SubjectDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SubjectDto>> UpdateSubject(
        Guid id,
        [FromBody] UpsertSubjectRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.UpdateSubjectAsync(id, request, cancellationToken));

    [HttpDelete("subjects/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSubject(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await structureService.DeleteSubjectAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpPost("subjects/import")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [RequestSizeLimit(5_000_000)]
    [ProducesResponseType<BulkImportResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<BulkImportResultDto>> ImportSubjects(
        IFormFile file,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();
        return Ok(await structureService.ImportSubjectsAsync(collegeId, stream, cancellationToken));
    }

    [HttpGet("subjects/export")]
    [HasPermission(Permissions.Administration.StructureRead)]
    public async Task<IActionResult> ExportSubjects(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await structureService.ExportSubjectsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    [HttpGet("sections")]
    [HasPermission(Permissions.Administration.StructureRead)]
    [ProducesResponseType<PagedResponse<SectionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResponse<SectionDto>>> GetSections(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.GetSectionsAsync(request, cancellationToken));

    [HttpPost("sections")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<SectionDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SectionDto>> CreateSection(
        [FromBody] UpsertSectionRequest request,
        CancellationToken cancellationToken)
    {
        var created = await structureService.CreateSectionAsync(request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPut("sections/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType<SectionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SectionDto>> UpdateSection(
        Guid id,
        [FromBody] UpsertSectionRequest request,
        CancellationToken cancellationToken)
        => Ok(await structureService.UpdateSectionAsync(id, request, cancellationToken));

    [HttpDelete("sections/{id:guid}")]
    [HasPermission(Permissions.Administration.StructureManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteSection(
        Guid id,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        await structureService.DeleteSectionAsync(id, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("sections/export")]
    [HasPermission(Permissions.Administration.StructureRead)]
    public async Task<IActionResult> ExportSections(
        [FromQuery] AdminPagedFilterRequest request,
        CancellationToken cancellationToken)
    {
        var file = await structureService.ExportSectionsAsync(request, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }
}
