using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Campus.Abstractions;
using CollegeERP.Application.Campus.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/campus/library")]
[Produces("application/json", "application/problem+json")]
public sealed class LibraryController(ILibraryService libraryService) : ControllerBase
{
    [HttpGet("books")]
    [HasPermission(Permissions.Campus.LibraryRead)]
    [ProducesResponseType<IReadOnlyList<LibraryBookDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LibraryBookDto>>> GetBooks(
        [FromQuery] Guid? collegeId,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
        => Ok(await libraryService.GetBooksAsync(collegeId, search, cancellationToken));

    [HttpPost("books")]
    [HasPermission(Permissions.Campus.LibraryManage)]
    [ProducesResponseType<LibraryBookDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LibraryBookDto>> CreateBook(
        [FromBody] CreateLibraryBookRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await libraryService.CreateBookAsync(request, cancellationToken));

    [HttpGet("copies/barcode/{barcode}")]
    [HasPermission(Permissions.Campus.LibraryRead)]
    [ProducesResponseType<LibraryBookCopyDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LibraryBookCopyDto>> GetCopyByBarcode(
        string barcode,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await libraryService.GetCopyByBarcodeAsync(barcode, collegeId, cancellationToken));

    [HttpPost("books/{bookId:guid}/copies")]
    [HasPermission(Permissions.Campus.LibraryManage)]
    [ProducesResponseType<LibraryBookCopyDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LibraryBookCopyDto>> AddBookCopy(
        Guid bookId,
        [FromBody] AddBookCopyRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await libraryService.AddBookCopyAsync(bookId, request, cancellationToken));

    [HttpGet("issues")]
    [HasPermission(Permissions.Campus.LibraryRead)]
    [ProducesResponseType<IReadOnlyList<LibraryBookIssueDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LibraryBookIssueDto>>> GetIssues(
        [FromQuery] Guid? collegeId,
        [FromQuery] Guid? studentId,
        [FromQuery] bool activeOnly = false,
        CancellationToken cancellationToken = default)
        => Ok(await libraryService.GetIssuesAsync(collegeId, studentId, activeOnly, cancellationToken));

    [HttpPost("issues")]
    [HasPermission(Permissions.Campus.LibraryManage)]
    [ProducesResponseType<LibraryBookIssueDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LibraryBookIssueDto>> IssueBook(
        [FromBody] IssueBookRequest request,
        CancellationToken cancellationToken)
        => Created(string.Empty, await libraryService.IssueBookAsync(request, cancellationToken));

    [HttpPost("issues/{issueId:guid}/renew")]
    [HasPermission(Permissions.Campus.LibraryManage)]
    [ProducesResponseType<LibraryBookIssueDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LibraryBookIssueDto>> RenewIssue(
        Guid issueId,
        [FromBody] RenewBookIssueRequest request,
        CancellationToken cancellationToken)
        => Ok(await libraryService.RenewBookIssueAsync(issueId, request, cancellationToken));

    [HttpPost("issues/{issueId:guid}/return")]
    [HasPermission(Permissions.Campus.LibraryManage)]
    [ProducesResponseType<LibraryBookIssueDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LibraryBookIssueDto>> ReturnIssue(
        Guid issueId,
        [FromBody] ReturnBookIssueRequest request,
        CancellationToken cancellationToken)
        => Ok(await libraryService.ReturnBookIssueAsync(issueId, request, cancellationToken));

    [HttpGet("reservations")]
    [ProducesResponseType<IReadOnlyList<LibraryBookReservationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LibraryBookReservationDto>>> GetReservations(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrSelf(Permissions.Campus.LibraryRead);
        return Ok(await libraryService.GetReservationsAsync(collegeId, enforceSelf, cancellationToken));
    }

    [HttpPost("reservations")]
    [ProducesResponseType<LibraryBookReservationDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LibraryBookReservationDto>> CreateReservation(
        [FromBody] CreateBookReservationRequest request,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrSelf(Permissions.Campus.LibraryManage);
        return Created(string.Empty, await libraryService.CreateReservationAsync(request, enforceSelf, cancellationToken));
    }

    [HttpPost("reservations/{reservationId:guid}/cancel")]
    [ProducesResponseType<LibraryBookReservationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LibraryBookReservationDto>> CancelReservation(
        Guid reservationId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var enforceSelf = ResolveStaffOrSelf(Permissions.Campus.LibraryManage);
        return Ok(await libraryService.CancelReservationAsync(reservationId, collegeId, enforceSelf, cancellationToken));
    }

    [HttpGet("reports")]
    [HasPermission(Permissions.Campus.LibraryRead)]
    [ProducesResponseType<LibraryReportDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<LibraryReportDto>> GetReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await libraryService.GetReportAsync(collegeId, cancellationToken));

    [HttpGet("reports/export")]
    [HasPermission(Permissions.Campus.LibraryRead)]
    public async Task<IActionResult> ExportReport(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
    {
        var file = await libraryService.ExportReportAsync(collegeId, cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private bool ResolveStaffOrSelf(string staffPermission)
    {
        if (User.HasClaim("perm", staffPermission)) return false;
        if (User.HasClaim("perm", Permissions.Campus.Self)) return true;
        throw new ForbiddenAccessException($"Missing required permission '{staffPermission}' or '{Permissions.Campus.Self}'.");
    }
}
