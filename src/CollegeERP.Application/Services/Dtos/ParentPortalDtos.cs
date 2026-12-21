using CollegeERP.Domain.Services;

namespace CollegeERP.Application.Services.Dtos;

public sealed record ParentStudentLinkDto(
    Guid Id,
    Guid ParentUserId,
    string ParentEmail,
    string ParentName,
    Guid StudentId,
    string StudentIdNumber,
    string StudentFullName,
    string CourseName,
    string Relationship,
    decimal AttendancePercentage,
    decimal CumulativeGpa,
    bool CanViewAcademics,
    bool CanPayFees,
    bool CanRequestMeetings,
    bool IsActive);

public sealed record LinkParentStudentRequest(
    Guid? CollegeId,
    Guid? ParentUserId,
    string ParentEmail,
    string ParentName,
    Guid StudentId,
    string Relationship,
    bool CanViewAcademics = true,
    bool CanPayFees = true,
    bool CanRequestMeetings = true);

public sealed record ParentAttendanceOverviewDto(
    decimal OverallPercentage,
    int TotalSessions,
    int PresentSessions,
    int LateSessions,
    int AbsentSessions,
    int ExcusedSessions,
    int ShortageAlertsCount);

public sealed record ParentAcademicResultDto(
    string SubjectCode,
    string SubjectName,
    decimal Credits,
    decimal? InternalMarks,
    decimal? ExternalMarks,
    decimal? TotalMarks,
    string? LetterGrade,
    decimal? GradePoints,
    string Source);

public sealed record ParentSemesterProgressDto(
    string Label,
    decimal? Gpa,
    decimal? AttendancePercentage,
    decimal TotalCredits);

public sealed record ParentFeeDueItemDto(
    Guid Id,
    string SourceType, // "Invoice" or "FeeItem"
    string TitleOrNumber,
    string CurrencyCode,
    DateOnly DueDate,
    decimal TotalAmount,
    decimal PaidAmount,
    decimal BalanceAmount,
    string Status);

public sealed record ParentFeePaymentHistoryDto(
    Guid Id,
    string ReferenceNumber,
    string ReceiptNumber,
    decimal Amount,
    string CurrencyCode,
    string ChannelOrMethod,
    DateTimeOffset PaidAtUtc,
    string Status);

public sealed record ParentTimetableItemDto(
    DayOfWeek DayOfWeek,
    string StartTime,
    string EndTime,
    string SubjectName,
    string FacultyName,
    string RoomLabel,
    string SessionType);

public sealed record ParentAnnouncementDto(
    Guid Id,
    string Title,
    string Content,
    string Category,
    bool IsPinned,
    DateTimeOffset PublishedAtUtc);

public sealed record ParentNotificationItemDto(
    Guid Id,
    string Title,
    string Body,
    string Channel,
    DateTimeOffset CreatedAtUtc,
    bool IsRead);

public sealed record ParentFacultyMessageDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    Guid? FacultyId,
    string FacultyName,
    string ParentName,
    string Subject,
    string MessageBody,
    string? FacultyReply,
    string? RepliedBy,
    DateTimeOffset? RepliedAtUtc,
    ParentCommunicationStatus Status,
    DateTimeOffset SentAtUtc);

public sealed record CreateParentFacultyMessageRequest(
    Guid? CollegeId,
    Guid StudentId,
    Guid? FacultyId,
    string FacultyName,
    string Subject,
    string MessageBody);

public sealed record ReplyParentFacultyMessageRequest(
    Guid? CollegeId,
    string ReplyBody,
    bool MarkResolved);

public sealed record ParentMeetingRequestDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    Guid? FacultyId,
    string FacultyName,
    string ParentName,
    string Topic,
    string? Notes,
    DateTimeOffset PreferredDateTimeUtc,
    DateTimeOffset? ConfirmedDateTimeUtc,
    string MeetingMode,
    string? MeetingLocationOrLink,
    ParentMeetingStatus Status,
    string? ResponseNotes,
    string? RespondedBy,
    DateTimeOffset? RespondedAtUtc);

public sealed record CreateParentMeetingRequest(
    Guid? CollegeId,
    Guid StudentId,
    Guid? FacultyId,
    string FacultyName,
    string Topic,
    string? Notes,
    DateTimeOffset PreferredDateTimeUtc,
    string MeetingMode);

public sealed record RespondParentMeetingRequest(
    Guid? CollegeId,
    ParentMeetingStatus Status,
    DateTimeOffset? ConfirmedDateTimeUtc,
    string? MeetingLocationOrLink,
    string? ResponseNotes);

public sealed record ParentFeePaymentRequest(
    Guid? CollegeId,
    Guid StudentId,
    Guid? FeeInvoiceId,
    Guid? StudentFeeItemId,
    decimal Amount,
    string PaymentMethodSummary,
    string? IdempotencyKey,
    string? Remarks);

public sealed record ParentFeePaymentReceiptDto(
    Guid PaymentId,
    Guid StudentId,
    string ReferenceNumber,
    string ReceiptNumber,
    decimal AmountPaid,
    string CurrencyCode,
    string PaymentMethodSummary,
    decimal RemainingStudentBalance,
    DateTimeOffset PaidAtUtc);

public sealed record ParentFacultyOptionDto(
    Guid Id,
    string FullName,
    string Designation);

public sealed record ParentPortalDashboardDto(
    bool HasLinkedStudents,
    string? EmptyStateMessage,
    string CollegeName,
    IReadOnlyList<ParentStudentLinkDto> LinkedStudents,
    ParentStudentLinkDto? ActiveStudent,
    ParentAttendanceOverviewDto? AttendanceOverview,
    IReadOnlyList<ParentAcademicResultDto> AcademicResults,
    IReadOnlyList<ParentSemesterProgressDto> ProgressTrend,
    IReadOnlyList<ParentFeeDueItemDto> FeeDues,
    IReadOnlyList<ParentFeePaymentHistoryDto> FeePayments,
    decimal TotalOutstandingFees,
    IReadOnlyList<ParentTimetableItemDto> Timetable,
    IReadOnlyList<ParentAnnouncementDto> Announcements,
    IReadOnlyList<ParentNotificationItemDto> Notifications,
    IReadOnlyList<ParentFacultyOptionDto> AvailableFaculty,
    IReadOnlyList<ParentFacultyMessageDto> FacultyMessages,
    IReadOnlyList<ParentMeetingRequestDto> MeetingRequests);
