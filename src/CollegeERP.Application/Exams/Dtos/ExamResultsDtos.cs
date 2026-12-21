using CollegeERP.Domain.Exams;

namespace CollegeERP.Application.Exams.Dtos;

public sealed record MarksGridRowDto(
    Guid? MarkId,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string? RollNumber,
    Guid? CourseRegistrationId,
    decimal InternalMarks,
    decimal PracticalMarks,
    decimal ExternalMarks,
    decimal GraceMarks,
    decimal TotalMarks,
    decimal MaxMarks,
    decimal Percentage,
    string LetterGrade,
    decimal GradePoints,
    bool IsAbsent,
    ResultOutcome Outcome,
    MarksEntryStatus Status,
    bool IsLocked,
    int ResultVersionNumber,
    string? EnteredBy,
    string? VerifiedBy,
    string? ApprovedBy,
    string? Remarks);

public sealed record StudentMarkEntryCommand(
    Guid StudentId,
    decimal InternalMarks,
    decimal PracticalMarks,
    decimal ExternalMarks,
    decimal GraceMarks,
    bool IsAbsent,
    string? Remarks);

public sealed record BatchEnterExamMarksRequest(
    Guid? CollegeId,
    Guid ExamScheduleSlotId,
    bool SubmitForVerification,
    IReadOnlyList<StudentMarkEntryCommand> Entries);

public sealed record VerifyOrApproveMarksRequest(
    Guid? CollegeId,
    Guid ExamScheduleSlotId,
    IReadOnlyList<Guid>? StudentIds = null);

public sealed record PublishExamResultsRequest(
    Guid? CollegeId,
    string? TriggerReason);

public sealed record StudentSemesterResultDto(
    Guid Id,
    Guid ExamCycleId,
    string ExamCycleName,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string CourseName,
    string SemesterName,
    string AcademicYearName,
    string GradeCardNumber,
    int ResultVersionNumber,
    bool IsLatestVersion,
    decimal TotalCreditsAttempted,
    decimal TotalCreditsEarned,
    decimal SemesterGpa,
    decimal CumulativeGpa,
    decimal OverallPercentage,
    ResultOutcome OverallOutcome,
    int BacklogSubjectsCount,
    DateTimeOffset PublishedAtUtc,
    string PublishedBy);

public sealed record ExamResultVersionDto(
    Guid Id,
    Guid ExamCycleId,
    int VersionNumber,
    string TriggerReason,
    int StudentsPublishedCount,
    int PassCount,
    int FailCount,
    decimal AverageSgpa,
    string PublishedBy,
    DateTimeOffset PublishedAtUtc);

public sealed record ExamResultAuditLogDto(
    Guid Id,
    Guid ExamCycleId,
    Guid? StudentExamMarkId,
    Guid? StudentId,
    string? StudentName,
    string ActionType,
    int ResultVersionNumber,
    string? PreviousValueJson,
    string? NewValueJson,
    string Reason,
    string PerformedBy,
    DateTimeOffset PerformedAtUtc);

public sealed record RevaluationRequestDto(
    Guid Id,
    Guid ExamCycleId,
    string ExamCycleName,
    Guid StudentExamMarkId,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string SubjectCode,
    string SubjectName,
    string RequestNumber,
    decimal OriginalTotalMarks,
    decimal? RevisedTotalMarks,
    string Reason,
    RevaluationStatus Status,
    string RequestedBy,
    string? ReviewedBy,
    DateTimeOffset? ReviewedAtUtc,
    string? ReviewerNotes,
    DateTimeOffset CreatedAtUtc);

public sealed record SubmitRevaluationRequest(
    Guid? CollegeId,
    Guid StudentExamMarkId,
    string Reason);

public sealed record ReviewRevaluationRequest(
    Guid? CollegeId,
    RevaluationStatus OutcomeStatus,
    decimal? RevisedInternalMarks,
    decimal? RevisedPracticalMarks,
    decimal? RevisedExternalMarks,
    decimal? RevisedGraceMarks,
    string? ReviewerNotes);

public sealed record StudentBacklogDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    Guid OriginalExamCycleId,
    string OriginalExamCycleName,
    Guid? SupplementaryExamCycleId,
    string? SupplementaryExamCycleName,
    int AttemptCount,
    BacklogStatus Status,
    DateTimeOffset? ClearedAtUtc);

public sealed record RegisterSupplementaryExamRequest(
    Guid? CollegeId,
    Guid SupplementaryExamCycleId);

public sealed record GradeCardSubjectLineDto(
    Guid MarkId,
    string SubjectCode,
    string SubjectName,
    decimal Credits,
    decimal InternalMarks,
    decimal PracticalMarks,
    decimal ExternalMarks,
    decimal TotalMarks,
    decimal MaxMarks,
    decimal Percentage,
    string LetterGrade,
    decimal GradePoints,
    ResultOutcome Outcome);

public sealed record PrintableGradeCardDto(
    StudentSemesterResultDto Header,
    string CollegeName,
    IReadOnlyList<GradeCardSubjectLineDto> Subjects);

public sealed record StudentTranscriptDto(
    Guid StudentId,
    string StudentIdNumber,
    string FullName,
    string CollegeName,
    string CourseName,
    string? BranchName,
    decimal CumulativeGpa,
    decimal TotalCreditsAttempted,
    decimal TotalCreditsEarned,
    int ActiveBacklogsCount,
    IReadOnlyList<PrintableGradeCardDto> GradeCards,
    IReadOnlyList<StudentBacklogDto> Backlogs);

public sealed record GradeDistributionSliceDto(
    string LetterGrade,
    int Count);

public sealed record SubjectExamPerformanceDto(
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    int TotalAppeared,
    int PassedCount,
    int FailedCount,
    int AbsentCount,
    decimal PassPercentage,
    decimal AveragePercentage);

public sealed record ExamAnalyticsDto(
    Guid CollegeId,
    string CollegeName,
    int TotalExamCycles,
    int PublishedCyclesCount,
    int ScheduledSlotsCount,
    int QuestionBankCount,
    int HallTicketsIssuedCount,
    int PendingRevaluationsCount,
    int OpenBacklogsCount,
    decimal OverallPassPercentage,
    decimal AverageCgpa,
    IReadOnlyList<GradeDistributionSliceDto> GradeDistribution,
    IReadOnlyList<SubjectExamPerformanceDto> BySubject);
