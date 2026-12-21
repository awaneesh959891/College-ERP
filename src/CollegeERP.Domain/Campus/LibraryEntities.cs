using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Campus;

public sealed class LibraryBook : AuditableEntity<Guid>, ITenantEntity
{
    private LibraryBook() { }

    public Guid TenantId { get; private set; }
    public string Isbn { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public string? Publisher { get; private set; }
    public int? PublicationYear { get; private set; }
    public string Category { get; private set; } = "General";
    public string? ShelfLocation { get; private set; }
    public decimal DailyPenaltyRate { get; private set; } = 2.00m;
    public int LoanPeriodDays { get; private set; } = 14;
    public int MaxRenewalsAllowed { get; private set; } = 2;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LibraryBook Create(
        Guid tenantId,
        string isbn,
        string title,
        string author,
        string? publisher,
        int? publicationYear,
        string category,
        string? shelfLocation,
        decimal dailyPenaltyRate,
        int loanPeriodDays,
        int maxRenewalsAllowed) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Isbn = isbn.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        Author = author.Trim(),
        Publisher = string.IsNullOrWhiteSpace(publisher) ? null : publisher.Trim(),
        PublicationYear = publicationYear,
        Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
        ShelfLocation = string.IsNullOrWhiteSpace(shelfLocation) ? null : shelfLocation.Trim(),
        DailyPenaltyRate = Math.Max(0m, Math.Round(dailyPenaltyRate, 2, MidpointRounding.AwayFromZero)),
        LoanPeriodDays = Math.Clamp(loanPeriodDays, 1, 90),
        MaxRenewalsAllowed = Math.Clamp(maxRenewalsAllowed, 0, 10),
        IsActive = true
    };
}

public sealed class LibraryBookCopy : AuditableEntity<Guid>, ITenantEntity
{
    private LibraryBookCopy() { }

    public Guid TenantId { get; private set; }
    public Guid LibraryBookId { get; private set; }
    public string AccessionNumber { get; private set; } = string.Empty;
    public string Barcode { get; private set; } = string.Empty;
    public string Condition { get; private set; } = "Good";
    public BookCopyStatus Status { get; private set; } = BookCopyStatus.Available;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LibraryBookCopy Create(
        Guid tenantId,
        Guid bookId,
        string accessionNumber,
        string barcode,
        string? condition) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LibraryBookId = bookId,
        AccessionNumber = accessionNumber.Trim().ToUpperInvariant(),
        Barcode = barcode.Trim().ToUpperInvariant(),
        Condition = string.IsNullOrWhiteSpace(condition) ? "Good" : condition.Trim(),
        Status = BookCopyStatus.Available
    };

    public void MarkIssued()
    {
        if (Status != BookCopyStatus.Available && Status != BookCopyStatus.Reserved)
        {
            throw new InvalidOperationException($"Copy '{Barcode}' is currently '{Status}' and cannot be issued.");
        }
        Status = BookCopyStatus.Issued;
    }

    public void MarkReturned() => Status = BookCopyStatus.Available;
    public void MarkReserved()
    {
        if (Status != BookCopyStatus.Available)
        {
            throw new InvalidOperationException($"Copy '{Barcode}' is not available to reserve.");
        }
        Status = BookCopyStatus.Reserved;
    }
}

public sealed class LibraryBookIssue : AuditableEntity<Guid>, ITenantEntity
{
    private LibraryBookIssue() { }

    public Guid TenantId { get; private set; }
    public Guid LibraryBookId { get; private set; }
    public Guid LibraryBookCopyId { get; private set; }
    public Guid StudentId { get; private set; }
    public string IssueNumber { get; private set; } = string.Empty;
    public DateOnly IssuedDate { get; private set; }
    public DateOnly DueDate { get; private set; }
    public DateOnly? ReturnedDate { get; private set; }
    public int RenewalCount { get; private set; }
    public BookCirculationStatus Status { get; private set; } = BookCirculationStatus.Issued;
    public decimal PenaltyAmount { get; private set; }
    public bool PenaltyPaid { get; private set; }
    public string IssuedBy { get; private set; } = string.Empty;
    public string? ReturnedTo { get; private set; }
    public Guid? SyncedStudentLibraryLoanId { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LibraryBookIssue Create(
        Guid tenantId,
        Guid bookId,
        Guid copyId,
        Guid studentId,
        string issueNumber,
        DateOnly issuedDate,
        DateOnly dueDate,
        string issuedBy,
        Guid? syncedStudentLibraryLoanId,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LibraryBookId = bookId,
        LibraryBookCopyId = copyId,
        StudentId = studentId,
        IssueNumber = issueNumber.Trim().ToUpperInvariant(),
        IssuedDate = issuedDate,
        DueDate = dueDate,
        RenewalCount = 0,
        Status = BookCirculationStatus.Issued,
        PenaltyAmount = 0m,
        IssuedBy = issuedBy.Trim(),
        SyncedStudentLibraryLoanId = syncedStudentLibraryLoanId,
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public void Renew(int extendDays, int maxRenewalsAllowed, DateOnly currentDate)
    {
        if (Status == BookCirculationStatus.Returned)
        {
            throw new InvalidOperationException("Returned book issues cannot be renewed.");
        }

        if (RenewalCount >= maxRenewalsAllowed)
        {
            throw new InvalidOperationException($"Maximum renewal limit ({maxRenewalsAllowed}) has been reached.");
        }

        RenewalCount++;
        var baseDate = DueDate > currentDate ? DueDate : currentDate;
        DueDate = baseDate.AddDays(Math.Clamp(extendDays, 1, 60));
        Status = BookCirculationStatus.Issued;
    }

    public decimal ReturnBook(DateOnly returnedDate, decimal dailyPenaltyRate, string returnedTo, string? remarks)
    {
        if (Status == BookCirculationStatus.Returned)
        {
            throw new InvalidOperationException("This book issue is already returned.");
        }

        ReturnedDate = returnedDate;
        ReturnedTo = returnedTo.Trim();
        var overdueDays = Math.Max(0, returnedDate.DayNumber - DueDate.DayNumber);
        PenaltyAmount = Math.Round(overdueDays * Math.Max(0m, dailyPenaltyRate), 2, MidpointRounding.AwayFromZero);
        Status = BookCirculationStatus.Returned;
        if (!string.IsNullOrWhiteSpace(remarks))
        {
            Remarks = remarks.Trim();
        }
        return PenaltyAmount;
    }

    public void MarkPenaltyPaid() => PenaltyPaid = true;
}

public sealed class LibraryBookReservation : AuditableEntity<Guid>, ITenantEntity
{
    private LibraryBookReservation() { }

    public Guid TenantId { get; private set; }
    public Guid LibraryBookId { get; private set; }
    public Guid StudentId { get; private set; }
    public string ReservationNumber { get; private set; } = string.Empty;
    public DateTimeOffset ReservedAtUtc { get; private set; }
    public DateOnly ExpiresOnDate { get; private set; }
    public BookReservationStatus Status { get; private set; } = BookReservationStatus.Active;
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LibraryBookReservation Create(
        Guid tenantId,
        Guid bookId,
        Guid studentId,
        string reservationNumber,
        DateTimeOffset now,
        DateOnly expiresOnDate,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LibraryBookId = bookId,
        StudentId = studentId,
        ReservationNumber = reservationNumber.Trim().ToUpperInvariant(),
        ReservedAtUtc = now,
        ExpiresOnDate = expiresOnDate,
        Status = BookReservationStatus.Active,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public void Fulfill() => Status = BookReservationStatus.Fulfilled;
    public void Cancel() => Status = BookReservationStatus.Cancelled;
}
