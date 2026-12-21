using CollegeERP.Domain.Lms;

namespace CollegeERP.Application.Lms.Dtos;

public sealed record LmsAssignmentDto(
    Guid Id,
    Guid LmsCourseId,
    Guid? LmsLearningModuleId,
    string Title,
    string Instructions,
    DateTimeOffset DueAtUtc,
    decimal MaxScore,
    bool AllowLateSubmission,
    decimal LatePenaltyPercent,
    LmsAssignmentStatus Status,
    int TotalSubmissionsCount,
    int GradedSubmissionsCount,
    LmsSubmissionStatus? CurrentStudentStatus,
    decimal? CurrentStudentScore);

public sealed record UpsertLmsAssignmentRequest(
    Guid? CollegeId,
    Guid? Id,
    Guid? LmsLearningModuleId,
    string Title,
    string Instructions,
    DateTimeOffset DueAtUtc,
    decimal MaxScore,
    bool AllowLateSubmission,
    decimal LatePenaltyPercent,
    LmsAssignmentStatus Status);

public sealed record LmsAssignmentSubmissionDto(
    Guid Id,
    Guid LmsAssignmentId,
    string AssignmentTitle,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string SubmissionText,
    string? AttachmentFileName,
    long? AttachmentSizeBytes,
    DateTimeOffset SubmittedAtUtc,
    bool IsLate,
    LmsSubmissionStatus Status,
    decimal? RawScore,
    decimal? FinalScore,
    decimal MaxScore,
    string? FeedbackNotes,
    string? GradedBy,
    DateTimeOffset? GradedAtUtc);

public sealed record SubmitLmsAssignmentRequest(
    Guid? CollegeId,
    Guid? StudentId,
    string SubmissionText);

public sealed record GradeLmsSubmissionRequest(
    Guid? CollegeId,
    decimal RawScore,
    string? FeedbackNotes,
    bool ReturnForRevision);

public sealed record QuizOptionDto(
    string Key,
    string Label);

public sealed record LmsQuestionBankItemDto(
    Guid Id,
    Guid? SubjectId,
    Guid? LmsCourseId,
    string Topic,
    string QuestionText,
    LmsQuestionKind QuestionKind,
    IReadOnlyList<QuizOptionDto> Options,
    IReadOnlyList<string> CorrectAnswerKeys,
    string? Explanation,
    decimal DefaultMarks,
    string Difficulty,
    bool IsActive);

public sealed record CreateLmsQuestionBankItemRequest(
    Guid? CollegeId,
    Guid? SubjectId,
    Guid? LmsCourseId,
    string Topic,
    string QuestionText,
    LmsQuestionKind QuestionKind,
    IReadOnlyList<QuizOptionDto> Options,
    IReadOnlyList<string> CorrectAnswerKeys,
    string? Explanation,
    decimal DefaultMarks,
    string Difficulty);

/// <summary>Sanitized student quiz question payload with correct answers withheld during an active attempt.</summary>
public sealed record ActiveQuizQuestionDto(
    Guid QuestionBankItemId,
    string QuestionText,
    LmsQuestionKind QuestionKind,
    IReadOnlyList<QuizOptionDto> Options,
    decimal Marks,
    int DisplayOrder);

public sealed record LmsQuizDto(
    Guid Id,
    Guid LmsCourseId,
    Guid? LmsLearningModuleId,
    string Title,
    LmsAssessmentKind AssessmentKind,
    string? Instructions,
    int DurationMinutes,
    decimal PassingPercent,
    int MaxAttempts,
    bool ShuffleQuestions,
    bool ShowExplanationsAfterSubmit,
    bool IsPublished,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableUntilUtc,
    int QuestionsCount,
    decimal TotalMarks,
    int AttemptsUsedByCurrentStudent,
    decimal? BestScorePercentByCurrentStudent);

public sealed record UpsertLmsQuizQuestionInput(
    Guid QuestionBankItemId,
    decimal MarksOverride,
    int DisplayOrder);

public sealed record UpsertLmsQuizRequest(
    Guid? CollegeId,
    Guid? Id,
    Guid? LmsLearningModuleId,
    string Title,
    LmsAssessmentKind AssessmentKind,
    string? Instructions,
    int DurationMinutes,
    decimal PassingPercent,
    int MaxAttempts,
    bool ShuffleQuestions,
    bool ShowExplanationsAfterSubmit,
    bool IsPublished,
    DateTimeOffset? AvailableFromUtc,
    DateTimeOffset? AvailableUntilUtc,
    IReadOnlyList<UpsertLmsQuizQuestionInput> Questions);

public sealed record StartQuizAttemptResponseDto(
    Guid AttemptId,
    Guid QuizId,
    string QuizTitle,
    int AttemptNumber,
    int DurationMinutes,
    decimal MaxScore,
    DateTimeOffset StartedAtUtc,
    IReadOnlyList<ActiveQuizQuestionDto> Questions);

public sealed record StudentQuizAnswerInput(
    Guid QuestionBankItemId,
    IReadOnlyList<string>? SelectedKeys,
    string? ShortAnswerText);

public sealed record SubmitQuizAttemptRequest(
    Guid? CollegeId,
    IReadOnlyList<StudentQuizAnswerInput> Answers);

public sealed record GradedQuizQuestionFeedbackDto(
    Guid QuestionBankItemId,
    string QuestionText,
    decimal MarksAwarded,
    decimal MaxMarks,
    bool IsCorrect,
    IReadOnlyList<string> CorrectAnswerKeys,
    string? Explanation);

public sealed record LmsQuizAttemptDto(
    Guid Id,
    Guid LmsQuizId,
    string QuizTitle,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    int AttemptNumber,
    QuizAttemptStatus Status,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? SubmittedAtUtc,
    decimal ScoreObtained,
    decimal MaxScore,
    decimal Percentage,
    bool Passed,
    string? FacultyFeedback,
    IReadOnlyList<GradedQuizQuestionFeedbackDto> QuestionBreakdown);

public sealed record LmsDiscussionReplyDto(
    Guid Id,
    Guid LmsDiscussionThreadId,
    string Body,
    string AuthorName,
    string AuthorEmail,
    bool IsInstructorReply,
    bool IsInstructorEndorsed,
    DateTimeOffset PostedAtUtc);

public sealed record LmsDiscussionThreadDto(
    Guid Id,
    Guid LmsCourseId,
    Guid? LmsLearningModuleId,
    string Title,
    string Body,
    string AuthorName,
    string AuthorEmail,
    bool IsInstructorPost,
    bool IsPinned,
    bool IsLocked,
    int ReplyCount,
    DateTimeOffset LastActivityAtUtc,
    IReadOnlyList<LmsDiscussionReplyDto> Replies);

public sealed record CreateDiscussionThreadRequest(
    Guid? CollegeId,
    Guid? LmsLearningModuleId,
    string Title,
    string Body,
    bool IsPinned);

public sealed record CreateDiscussionReplyRequest(
    Guid? CollegeId,
    string Body);

public sealed record LmsCourseAnnouncementDto(
    Guid Id,
    Guid LmsCourseId,
    string Title,
    string Message,
    string PublishedBy,
    bool IsPinned,
    DateTimeOffset PublishedAtUtc);

public sealed record CreateLmsAnnouncementRequest(
    Guid? CollegeId,
    string Title,
    string Message,
    bool IsPinned);

public sealed record LmsFacultyFeedbackDto(
    Guid Id,
    Guid LmsCourseId,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string FeedbackCategory,
    int? RatingOutOf5,
    string Comments,
    string AuthorName,
    DateTimeOffset ProvidedAtUtc);

public sealed record CreateLmsFacultyFeedbackRequest(
    Guid? CollegeId,
    Guid StudentId,
    string FeedbackCategory,
    int? RatingOutOf5,
    string Comments);

public sealed record LmsCompletionCertificateDto(
    Guid Id,
    Guid LmsCourseId,
    string CourseCode,
    string CourseTitle,
    string CollegeName,
    string InstructorName,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string CertificateNumber,
    decimal CompletionPercent,
    decimal FinalScorePercent,
    DateTimeOffset IssuedAtUtc,
    string IssuedBy,
    string VerificationHash,
    bool IsRevoked);

public sealed record CourseEngagementMetricDto(
    Guid CourseId,
    string CourseCode,
    string CourseTitle,
    int EnrolledCount,
    int CompletedCount,
    decimal AverageCompletionPercent,
    decimal AverageAssessmentPercent,
    int CertificatesIssuedCount);

public sealed record LmsAnalyticsDto(
    Guid CollegeId,
    string CollegeName,
    int TotalCourses,
    int PublishedCourses,
    int TotalEnrollments,
    decimal AverageCompletionPercent,
    int TotalAssignments,
    int PendingGradingCount,
    int TotalQuizAttempts,
    decimal QuizPassRatePercent,
    int DiscussionThreadsCount,
    int CertificatesIssuedCount,
    IReadOnlyList<CourseEngagementMetricDto> ByCourse,
    IReadOnlyList<LmsCourseEnrollmentDto> TopLearners);
