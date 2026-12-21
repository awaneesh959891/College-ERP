using CollegeERP.Domain.Students;

namespace CollegeERP.Application.Students.Dtos;

public sealed record StudentPortalOverviewDto(
    Guid StudentId,
    string StudentIdNumber,
    string? RollNumber,
    string FullName,
    string Email,
    string PhoneNumber,
    string CollegeName,
    string CourseName,
    string? BranchName,
    string AcademicYearName,
    string? SemesterName,
    string? SectionName,
    int CurrentYearOfStudy,
    string BatchLabel,
    StudentStatus Status,
    decimal CumulativeGpa,
    decimal AttendancePercentage,
    decimal TotalCreditsEarned,
    int ActiveCoursesCount,
    int PendingAssignmentsCount,
    int UpcomingExamsCount,
    decimal PendingFeeBalance,
    string FeeCurrencyCode,
    int ActiveLibraryBooksCount,
    int UnreadNotificationsCount,
    int OpenRequestsCount);

public sealed record StudentTimetableEntryDto(
    Guid Id,
    Guid CourseId,
    Guid? BranchId,
    Guid? SectionId,
    Guid? SemesterId,
    Guid? SubjectId,
    string SubjectName,
    string FacultyName,
    string? RoomLabel,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string SessionType);

public sealed record CreateTimetableEntryRequest(
    Guid? CollegeId,
    Guid CourseId,
    Guid? BranchId,
    Guid? SectionId,
    Guid? SemesterId,
    Guid? SubjectId,
    string SubjectName,
    string FacultyName,
    string? RoomLabel,
    DayOfWeek DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string SessionType);

public sealed record StudentExamScheduleDto(
    Guid Id,
    Guid CourseId,
    Guid? SemesterId,
    Guid? SubjectId,
    string ExamName,
    string SubjectName,
    string ExamType,
    DateOnly ExamDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? HallOrRoom,
    string? SeatNumber,
    decimal MaxMarks);

public sealed record CreateExamScheduleRequest(
    Guid? CollegeId,
    Guid CourseId,
    Guid? SemesterId,
    Guid? SubjectId,
    string ExamName,
    string SubjectName,
    string ExamType,
    DateOnly ExamDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    string? HallOrRoom,
    string? SeatNumber,
    decimal MaxMarks);

public sealed record StudentAssignmentDto(
    Guid Id,
    Guid StudentId,
    Guid? SubjectId,
    string SubjectName,
    string Title,
    string Description,
    DateTimeOffset DueAtUtc,
    decimal MaxScore,
    AssignmentSubmissionStatus Status,
    DateTimeOffset? SubmittedAtUtc,
    string? SubmissionNotes,
    decimal? Score,
    string? Feedback);

public sealed record CreateAssignmentRequest(
    Guid? CollegeId,
    Guid? SubjectId,
    string SubjectName,
    string Title,
    string Description,
    DateTimeOffset DueAtUtc,
    decimal MaxScore);

public sealed record SubmitAssignmentRequest(
    Guid? CollegeId,
    string SubmissionNotes);

public sealed record GradeAssignmentRequest(
    Guid? CollegeId,
    decimal Score,
    string? Feedback);

public sealed record StudentFeeItemDto(
    Guid Id,
    Guid StudentId,
    string FeeCode,
    string Title,
    string Category,
    decimal Amount,
    decimal PaidAmount,
    decimal BalanceAmount,
    string CurrencyCode,
    DateOnly DueDate,
    StudentFeeStatus Status);

public sealed record CreateFeeItemRequest(
    Guid? CollegeId,
    Guid? AcademicYearId,
    Guid? SemesterId,
    string FeeCode,
    string Title,
    string Category,
    decimal Amount,
    string? CurrencyCode,
    DateOnly DueDate);

public sealed record StudentFeePaymentDto(
    Guid Id,
    Guid StudentId,
    Guid FeeItemId,
    string FeeTitle,
    string ReceiptNumber,
    decimal Amount,
    string CurrencyCode,
    string PaymentMethod,
    string TransactionReference,
    DateTimeOffset PaidAtUtc,
    string? Notes);

public sealed record RecordFeePaymentRequest(
    Guid? CollegeId,
    Guid FeeItemId,
    decimal Amount,
    string PaymentMethod,
    string TransactionReference,
    string? Notes);

public sealed record StudentFeeSummaryDto(
    decimal TotalBilled,
    decimal TotalPaid,
    decimal TotalDue,
    string CurrencyCode,
    IReadOnlyList<StudentFeeItemDto> FeeItems,
    IReadOnlyList<StudentFeePaymentDto> Payments);

public sealed record StudentLibraryLoanDto(
    Guid Id,
    Guid StudentId,
    string BookCode,
    string BookTitle,
    string Author,
    string? Isbn,
    DateOnly IssuedDate,
    DateOnly DueDate,
    DateOnly? ReturnedDate,
    LibraryLoanStatus Status,
    decimal FineAmount);

public sealed record CreateLibraryLoanRequest(
    Guid? CollegeId,
    string BookCode,
    string BookTitle,
    string Author,
    string? Isbn,
    DateOnly? DueDate);

public sealed record ReturnLibraryLoanRequest(
    Guid? CollegeId,
    DateOnly? ReturnedDate,
    decimal FineAmount);

public sealed record StudentHostelDetailsDto(
    bool IsHostelResident,
    string? BlockName,
    string? RoomNumber,
    string? BedNumber,
    string? WardenName,
    string? WardenPhone,
    string? FeeStatus);

public sealed record StudentTransportDetailsDto(
    bool UsesTransport,
    string? RouteName,
    string? BusNumber,
    string? PickupStop,
    string? PickupTime,
    string? DriverName,
    string? DriverPhone,
    string? PassNumber);

public sealed record StudentPortalAnnouncementDto(
    Guid Id,
    string Title,
    string Summary,
    string Category,
    string Priority,
    bool IsPinned,
    DateTimeOffset PublishedAtUtc);

public sealed record UpdateSelfProfileRequest(
    string PhoneNumber,
    string? AlternatePhone,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string State,
    string Country,
    string? PostalCode);

public sealed record StudentPortalDashboardDto(
    bool HasLinkedStudentProfile,
    string? EmptyStateMessage,
    StudentPortalOverviewDto? Overview,
    StudentDetailDto? StudentProfile,
    IReadOnlyList<StudentTimetableEntryDto> UpcomingClasses,
    IReadOnlyList<StudentTimetableEntryDto> Timetable,
    IReadOnlyList<StudentExamScheduleDto> ExamSchedules,
    IReadOnlyList<StudentCourseRegistrationDto> CourseResults,
    IReadOnlyList<StudentSemesterRegistrationDto> SemesterRegistrations,
    IReadOnlyList<StudentAssignmentDto> Assignments,
    StudentFeeSummaryDto? Fees,
    IReadOnlyList<StudentCommunicationDto> Notifications,
    IReadOnlyList<StudentPortalAnnouncementDto> Announcements,
    IReadOnlyList<StudentDocumentDto> Documents,
    IReadOnlyList<StudentCertificateDto> Certificates,
    IReadOnlyList<StudentLibraryLoanDto> LibraryLoans,
    StudentHostelDetailsDto? Hostel,
    StudentTransportDetailsDto? Transport,
    IReadOnlyList<StudentRequestDto> SupportRequests);
