using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Campus.Abstractions;
using CollegeERP.Application.Campus.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Campus;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Lms.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.CampusOps.Services;

internal sealed class LibraryService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : ILibraryService
{
    public async Task<IReadOnlyList<LibraryBookDto>> GetBooksAsync(
        Guid? collegeId,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.LibraryBooks.AsNoTracking().Where(b => b.TenantId == tenantId && b.IsActive);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(b => b.Isbn.ToLower().Contains(term) || b.Title.ToLower().Contains(term) || b.Author.ToLower().Contains(term));
        }

        var books = await query.OrderBy(b => b.Title).ToListAsync(cancellationToken);
        return await MapBooksAsync(tenantId, books, cancellationToken);
    }

    public async Task<LibraryBookDto> CreateBookAsync(
        CreateLibraryBookRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var isbn = request.Isbn.Trim().ToUpperInvariant();
        if (await dbContext.LibraryBooks.AnyAsync(b => b.TenantId == tenantId && b.Isbn == isbn, cancellationToken))
        {
            throw new ConflictException($"Book with ISBN '{isbn}' already exists in library catalog.");
        }

        var book = LibraryBook.Create(
            tenantId, isbn, request.Title, request.Author, request.Publisher, request.PublicationYear,
            request.Category, request.ShelfLocation, request.DailyPenaltyRate, request.LoanPeriodDays, request.MaxRenewalsAllowed);
        dbContext.LibraryBooks.Add(book);

        var prefix = string.IsNullOrWhiteSpace(request.BarcodePrefix)
            ? $"BK-{isbn[^Math.Min(4, isbn.Length)..]}"
            : request.BarcodePrefix.Trim().ToUpperInvariant();

        var existingCopiesCount = await dbContext.LibraryBookCopies.IgnoreQueryFilters().CountAsync(c => c.TenantId == tenantId, cancellationToken);
        for (var idx = 1; idx <= request.InitialCopyCount; idx++)
        {
            var seq = existingCopiesCount + idx;
            var accNo = $"ACC-{seq:00000}";
            var barcode = $"{prefix}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
            dbContext.LibraryBookCopies.Add(LibraryBookCopy.Create(tenantId, book.Id, accNo, barcode, "New"));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("campus.library.book_created", nameof(LibraryBook), book.Id.ToString(), new { book.Isbn, request.InitialCopyCount }, tenantId, cancellationToken: cancellationToken);

        return (await MapBooksAsync(tenantId, [book], cancellationToken))[0];
    }

    public async Task<LibraryBookCopyDto> GetCopyByBarcodeAsync(
        string barcode,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var norm = barcode.Trim().ToUpperInvariant();
        var copy = await dbContext.LibraryBookCopies.AsNoTracking()
            .FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Barcode == norm, cancellationToken)
            ?? throw new NotFoundException(nameof(LibraryBookCopy), norm);

        var book = await dbContext.LibraryBooks.AsNoTracking().FirstAsync(b => b.TenantId == tenantId && b.Id == copy.LibraryBookId, cancellationToken);
        return new LibraryBookCopyDto(copy.Id, copy.LibraryBookId, book.Title, book.Isbn, copy.AccessionNumber, copy.Barcode, copy.Condition, copy.Status);
    }

    public async Task<LibraryBookCopyDto> AddBookCopyAsync(
        Guid bookId,
        AddBookCopyRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var book = await dbContext.LibraryBooks.AsNoTracking().FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Id == bookId, cancellationToken)
            ?? throw new NotFoundException(nameof(LibraryBook), bookId);

        var barcode = request.Barcode.Trim().ToUpperInvariant();
        if (await dbContext.LibraryBookCopies.AnyAsync(c => c.TenantId == tenantId && c.Barcode == barcode, cancellationToken))
        {
            throw new ConflictException($"Book copy barcode '{barcode}' already exists.");
        }

        var copy = LibraryBookCopy.Create(tenantId, bookId, request.AccessionNumber, barcode, request.Condition);
        dbContext.LibraryBookCopies.Add(copy);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new LibraryBookCopyDto(copy.Id, copy.LibraryBookId, book.Title, book.Isbn, copy.AccessionNumber, copy.Barcode, copy.Condition, copy.Status);
    }

    public async Task<IReadOnlyList<LibraryBookIssueDto>> GetIssuesAsync(
        Guid? collegeId,
        Guid? studentId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.LibraryBookIssues.AsNoTracking().Where(i => i.TenantId == tenantId);
        if (studentId.HasValue) query = query.Where(i => i.StudentId == studentId.Value);
        if (activeOnly) query = query.Where(i => i.Status != BookCirculationStatus.Returned);

        var rows = await query.OrderByDescending(i => i.IssuedDate).ToListAsync(cancellationToken);
        return await MapIssuesAsync(tenantId, rows, cancellationToken);
    }

    public async Task<LibraryBookIssueDto> IssueBookAsync(
        IssueBookRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        LibraryBookCopy copy;
        if (request.BookCopyId.HasValue)
        {
            copy = await dbContext.LibraryBookCopies.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == request.BookCopyId.Value, cancellationToken)
                ?? throw new NotFoundException(nameof(LibraryBookCopy), request.BookCopyId.Value);
        }
        else
        {
            var normBarcode = request.Barcode!.Trim().ToUpperInvariant();
            copy = await dbContext.LibraryBookCopies.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Barcode == normBarcode, cancellationToken)
                ?? throw new NotFoundException(nameof(LibraryBookCopy), normBarcode);
        }

        if (copy.Status != BookCopyStatus.Available && copy.Status != BookCopyStatus.Reserved)
        {
            throw AttendanceHelper.RuleViolation($"Copy '{copy.Barcode}' is currently '{copy.Status}'.");
        }

        var book = await dbContext.LibraryBooks.FirstAsync(b => b.TenantId == tenantId && b.Id == copy.LibraryBookId, cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var dueDate = request.CustomDueDate ?? today.AddDays(book.LoanPeriodDays);
        var seq = await dbContext.LibraryBookIssues.IgnoreQueryFilters().CountAsync(i => i.TenantId == tenantId, cancellationToken) + 1;
        var issueNo = $"ISS-{now:yyyyMM}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        copy.MarkIssued();

        // Fulfill active reservation if this student held one for this book
        var resv = await dbContext.LibraryBookReservations
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.LibraryBookId == book.Id && r.StudentId == student.Id && r.Status == BookReservationStatus.Active, cancellationToken);
        resv?.Fulfill();

        // Sync SIS StudentLibraryLoan
        var sisLoan = StudentLibraryLoan.Create(tenantId, student.Id, copy.Barcode, book.Title, book.Author, book.Isbn, today, dueDate);
        dbContext.StudentLibraryLoans.Add(sisLoan);

        var issue = LibraryBookIssue.Create(
            tenantId, book.Id, copy.Id, student.Id, issueNo, today, dueDate,
            currentUserService.Email ?? "librarian@collegeerp.local", sisLoan.Id, request.Remarks);
        dbContext.LibraryBookIssues.Add(issue);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("campus.library.book_issued", nameof(LibraryBookIssue), issue.Id.ToString(), new { issueNo, copy.Barcode, student.StudentIdNumber }, tenantId, cancellationToken: cancellationToken);

        return (await MapIssuesAsync(tenantId, [issue], cancellationToken))[0];
    }

    public async Task<LibraryBookIssueDto> RenewBookIssueAsync(
        Guid issueId,
        RenewBookIssueRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var issue = await dbContext.LibraryBookIssues.FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == issueId, cancellationToken)
            ?? throw new NotFoundException(nameof(LibraryBookIssue), issueId);
        var book = await dbContext.LibraryBooks.AsNoTracking().FirstAsync(b => b.TenantId == tenantId && b.Id == issue.LibraryBookId, cancellationToken);

        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        issue.Renew(request.ExtendDays ?? book.LoanPeriodDays, book.MaxRenewalsAllowed, today);

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapIssuesAsync(tenantId, [issue], cancellationToken))[0];
    }

    public async Task<LibraryBookIssueDto> ReturnBookIssueAsync(
        Guid issueId,
        ReturnBookIssueRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var issue = await dbContext.LibraryBookIssues.FirstOrDefaultAsync(i => i.TenantId == tenantId && i.Id == issueId, cancellationToken)
            ?? throw new NotFoundException(nameof(LibraryBookIssue), issueId);
        var book = await dbContext.LibraryBooks.AsNoTracking().FirstAsync(b => b.TenantId == tenantId && b.Id == issue.LibraryBookId, cancellationToken);
        var copy = await dbContext.LibraryBookCopies.FirstAsync(c => c.TenantId == tenantId && c.Id == issue.LibraryBookCopyId, cancellationToken);

        var today = request.ReturnedDate ?? DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        var penalty = issue.ReturnBook(today, request.WaivePenalty ? 0m : book.DailyPenaltyRate, currentUserService.Email ?? "librarian@collegeerp.local", request.Remarks);

        var hasActiveReservation = await dbContext.LibraryBookReservations
            .AnyAsync(r => r.TenantId == tenantId && r.LibraryBookId == book.Id && r.Status == BookReservationStatus.Active, cancellationToken);
        if (hasActiveReservation)
        {
            copy.MarkReturned();
            copy.MarkReserved();
        }
        else
        {
            copy.MarkReturned();
        }

        if (issue.SyncedStudentLibraryLoanId is Guid loanId)
        {
            var sisLoan = await dbContext.StudentLibraryLoans.FirstOrDefaultAsync(l => l.TenantId == tenantId && l.Id == loanId, cancellationToken);
            sisLoan?.MarkReturned(today, penalty);
        }

        if (penalty > 0m)
        {
            var student = await dbContext.Students.AsNoTracking().FirstAsync(s => s.TenantId == tenantId && s.Id == issue.StudentId, cancellationToken);
            dbContext.StudentFeeItems.Add(StudentFeeItem.Create(
                tenantId,
                issue.StudentId,
                student.AcademicYearId,
                student.CurrentSemesterId,
                $"LIBFIN-{issue.IssueNumber}",
                $"Library Overdue Fine ({book.Title})",
                "Library Fine",
                penalty,
                "INR",
                today.AddDays(14)));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("campus.library.book_returned", nameof(LibraryBookIssue), issue.Id.ToString(), new { issue.IssueNumber, penalty }, tenantId, cancellationToken: cancellationToken);

        return (await MapIssuesAsync(tenantId, [issue], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<LibraryBookReservationDto>> GetReservationsAsync(
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.LibraryBookReservations.AsNoTracking().Where(r => r.TenantId == tenantId);
        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue) return [];
            query = query.Where(r => r.StudentId == sid.Value);
        }

        var rows = await query.OrderByDescending(r => r.ReservedAtUtc).ToListAsync(cancellationToken);
        return await MapReservationsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<LibraryBookReservationDto> CreateReservationAsync(
        CreateBookReservationRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.LibraryBooks.AnyAsync(b => b.TenantId == tenantId && b.Id == request.LibraryBookId && b.IsActive, cancellationToken))
        {
            throw new NotFoundException(nameof(LibraryBook), request.LibraryBookId);
        }

        var studentId = enforceSelfStudentScope
            ? await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
              ?? throw new ForbiddenAccessException("No student profile matched signed-in user.")
            : request.StudentId ?? throw AttendanceHelper.RuleViolation("StudentId is required.");

        var now = dateTimeProvider.UtcNow;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var seq = await dbContext.LibraryBookReservations.IgnoreQueryFilters().CountAsync(r => r.TenantId == tenantId, cancellationToken) + 1;
        var resNo = $"RES-{now:yyyyMM}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        var reservation = LibraryBookReservation.Create(
            tenantId, request.LibraryBookId, studentId, resNo, now, request.ExpiresOnDate ?? today.AddDays(5), request.Notes);
        dbContext.LibraryBookReservations.Add(reservation);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapReservationsAsync(tenantId, [reservation], cancellationToken))[0];
    }

    public async Task<LibraryBookReservationDto> CancelReservationAsync(
        Guid reservationId,
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var resv = await dbContext.LibraryBookReservations.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == reservationId, cancellationToken)
            ?? throw new NotFoundException(nameof(LibraryBookReservation), reservationId);

        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue || resv.StudentId != sid.Value)
            {
                throw new ForbiddenAccessException("You can only cancel your own reservations.");
            }
        }

        resv.Cancel();
        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapReservationsAsync(tenantId, [resv], cancellationToken))[0];
    }

    public async Task<LibraryReportDto> GetReportAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var books = await dbContext.LibraryBooks.AsNoTracking().Where(b => b.TenantId == tenantId && b.IsActive).OrderBy(b => b.Title).ToListAsync(cancellationToken);
        var copies = await dbContext.LibraryBookCopies.AsNoTracking().Where(c => c.TenantId == tenantId).ToListAsync(cancellationToken);
        var issues = await dbContext.LibraryBookIssues.AsNoTracking().Where(i => i.TenantId == tenantId).ToListAsync(cancellationToken);
        var activeResv = await dbContext.LibraryBookReservations.AsNoTracking().CountAsync(r => r.TenantId == tenantId && r.Status == BookReservationStatus.Active, cancellationToken);

        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        var activeIssues = issues.Where(i => i.Status != BookCirculationStatus.Returned).ToList();
        var mappedTop = await MapBooksAsync(tenantId, books.Take(20).ToList(), cancellationToken);

        return new LibraryReportDto(
            college?.Name ?? "CollegeERP Library",
            books.Count,
            copies.Count,
            copies.Count(c => c.Status == BookCopyStatus.Available),
            activeIssues.Count,
            activeIssues.Count(i => i.DueDate < today),
            activeResv,
            issues.Sum(i => i.PenaltyAmount),
            mappedTop);
    }

    public async Task<ExcelExportFileDto> ExportReportAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var report = await GetReportAsync(collegeId, cancellationToken);
        var headers = new[] { "ISBN", "Title", "Author", "Category", "Shelf", "Total Copies", "Available Copies", "Daily Fine" };
        var rows = report.TopTitles.Select(b => (IReadOnlyList<object?>)
        [
            b.Isbn, b.Title, b.Author, b.Category, b.ShelfLocation ?? string.Empty, b.TotalCopies, b.AvailableCopies, b.DailyPenaltyRate
        ]).ToList();

        return XlsxWorkbookBuilder.Build("library-circulation-report.xlsx", "LibraryCatalog", headers, rows);
    }

    private async Task<IReadOnlyList<LibraryBookDto>> MapBooksAsync(
        Guid tenantId,
        IReadOnlyList<LibraryBook> books,
        CancellationToken cancellationToken)
    {
        if (books.Count == 0) return [];
        var bIds = books.Select(b => b.Id).ToArray();
        var copies = await dbContext.LibraryBookCopies.AsNoTracking()
            .Where(c => c.TenantId == tenantId && bIds.Contains(c.LibraryBookId))
            .OrderBy(c => c.AccessionNumber)
            .ToListAsync(cancellationToken);

        return books.Select(b =>
        {
            var bCopies = copies.Where(c => c.LibraryBookId == b.Id)
                .Select(c => new LibraryBookCopyDto(c.Id, c.LibraryBookId, b.Title, b.Isbn, c.AccessionNumber, c.Barcode, c.Condition, c.Status))
                .ToList();
            return new LibraryBookDto(
                b.Id, b.Isbn, b.Title, b.Author, b.Publisher, b.PublicationYear, b.Category, b.ShelfLocation,
                b.DailyPenaltyRate, b.LoanPeriodDays, b.MaxRenewalsAllowed, b.IsActive,
                bCopies.Count, bCopies.Count(c => c.Status == BookCopyStatus.Available), bCopies);
        }).ToList();
    }

    private async Task<IReadOnlyList<LibraryBookIssueDto>> MapIssuesAsync(
        Guid tenantId,
        IReadOnlyList<LibraryBookIssue> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        var bookIds = rows.Select(r => r.LibraryBookId).Distinct().ToArray();
        var copyIds = rows.Select(r => r.LibraryBookCopyId).Distinct().ToArray();
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();

        var books = await dbContext.LibraryBooks.AsNoTracking().Where(b => b.TenantId == tenantId && bookIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b, cancellationToken);
        var copies = await dbContext.LibraryBookCopies.AsNoTracking().Where(c => c.TenantId == tenantId && copyIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c, cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(i =>
        {
            books.TryGetValue(i.LibraryBookId, out var b);
            copies.TryGetValue(i.LibraryBookCopyId, out var c);
            students.TryGetValue(i.StudentId, out var st);
            var effectiveStatus = i.Status == BookCirculationStatus.Issued && today > i.DueDate ? BookCirculationStatus.Overdue : i.Status;
            return new LibraryBookIssueDto(
                i.Id, i.IssueNumber, i.LibraryBookId, b?.Title ?? "Book", b?.Isbn ?? "ISBN",
                i.LibraryBookCopyId, c?.Barcode ?? "BARCODE", i.StudentId,
                st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                i.IssuedDate, i.DueDate, i.ReturnedDate, i.RenewalCount, effectiveStatus,
                i.PenaltyAmount, i.PenaltyPaid, i.IssuedBy, i.ReturnedTo, i.Remarks);
        }).ToList();
    }

    private async Task<IReadOnlyList<LibraryBookReservationDto>> MapReservationsAsync(
        Guid tenantId,
        IReadOnlyList<LibraryBookReservation> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var bookIds = rows.Select(r => r.LibraryBookId).Distinct().ToArray();
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var books = await dbContext.LibraryBooks.AsNoTracking().Where(b => b.TenantId == tenantId && bookIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b, cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(r =>
        {
            books.TryGetValue(r.LibraryBookId, out var b);
            students.TryGetValue(r.StudentId, out var st);
            return new LibraryBookReservationDto(
                r.Id, r.ReservationNumber, r.LibraryBookId, b?.Title ?? "Book", b?.Isbn ?? "ISBN",
                r.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                r.ReservedAtUtc, r.ExpiresOnDate, r.Status, r.Notes);
        }).ToList();
    }
}
