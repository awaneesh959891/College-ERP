using CollegeERP.Domain.Campus;

namespace CollegeERP.Application.Campus.Dtos;

public sealed record LibraryBookCopyDto(
    Guid Id,
    Guid LibraryBookId,
    string BookTitle,
    string Isbn,
    string AccessionNumber,
    string Barcode,
    string Condition,
    BookCopyStatus Status);

public sealed record LibraryBookDto(
    Guid Id,
    string Isbn,
    string Title,
    string Author,
    string? Publisher,
    int? PublicationYear,
    string Category,
    string? ShelfLocation,
    decimal DailyPenaltyRate,
    int LoanPeriodDays,
    int MaxRenewalsAllowed,
    bool IsActive,
    int TotalCopies,
    int AvailableCopies,
    IReadOnlyList<LibraryBookCopyDto> Copies);

public sealed record CreateLibraryBookRequest(
    Guid? CollegeId,
    string Isbn,
    string Title,
    string Author,
    string? Publisher,
    int? PublicationYear,
    string Category,
    string? ShelfLocation,
    decimal DailyPenaltyRate,
    int LoanPeriodDays,
    int MaxRenewalsAllowed,
    int InitialCopyCount = 1,
    string? BarcodePrefix = null);

public sealed record AddBookCopyRequest(
    Guid? CollegeId,
    string AccessionNumber,
    string Barcode,
    string? Condition);

public sealed record LibraryBookIssueDto(
    Guid Id,
    string IssueNumber,
    Guid LibraryBookId,
    string BookTitle,
    string Isbn,
    Guid LibraryBookCopyId,
    string Barcode,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    DateOnly IssuedDate,
    DateOnly DueDate,
    DateOnly? ReturnedDate,
    int RenewalCount,
    BookCirculationStatus Status,
    decimal PenaltyAmount,
    bool PenaltyPaid,
    string IssuedBy,
    string? ReturnedTo,
    string? Remarks);

public sealed record IssueBookRequest(
    Guid? CollegeId,
    Guid StudentId,
    Guid? BookCopyId,
    string? Barcode,
    DateOnly? CustomDueDate,
    string? Remarks);

public sealed record RenewBookIssueRequest(
    Guid? CollegeId,
    int? ExtendDays);

public sealed record ReturnBookIssueRequest(
    Guid? CollegeId,
    DateOnly? ReturnedDate,
    string? Remarks,
    bool WaivePenalty = false);

public sealed record LibraryBookReservationDto(
    Guid Id,
    string ReservationNumber,
    Guid LibraryBookId,
    string BookTitle,
    string Isbn,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    DateTimeOffset ReservedAtUtc,
    DateOnly ExpiresOnDate,
    BookReservationStatus Status,
    string? Notes);

public sealed record CreateBookReservationRequest(
    Guid? CollegeId,
    Guid LibraryBookId,
    Guid? StudentId,
    DateOnly? ExpiresOnDate,
    string? Notes);

public sealed record LibraryReportDto(
    string CollegeName,
    int TotalTitles,
    int TotalCopies,
    int AvailableCopies,
    int ActiveIssuesCount,
    int OverdueIssuesCount,
    int ActiveReservationsCount,
    decimal TotalLatePenaltiesAssessed,
    IReadOnlyList<LibraryBookDto> TopTitles);
