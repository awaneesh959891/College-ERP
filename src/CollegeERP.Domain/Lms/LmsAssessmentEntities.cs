using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Lms;

public sealed class LmsAssignment : AuditableEntity<Guid>, ITenantEntity
{
    private LmsAssignment() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid? LmsLearningModuleId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Instructions { get; private set; } = string.Empty;
    public DateTimeOffset DueAtUtc { get; private set; }
    public decimal MaxScore { get; private set; } = 100m;
    public bool AllowLateSubmission { get; private set; } = true;
    public decimal LatePenaltyPercent { get; private set; }
    public LmsAssignmentStatus Status { get; private set; } = LmsAssignmentStatus.Published;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsAssignment Create(
        Guid tenantId,
        Guid lmsCourseId,
        Guid? moduleId,
        string title,
        string instructions,
        DateTimeOffset dueAtUtc,
        decimal maxScore,
        bool allowLateSubmission,
        decimal latePenaltyPercent,
        LmsAssignmentStatus status = LmsAssignmentStatus.Published) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        LmsLearningModuleId = moduleId,
        Title = title.Trim(),
        Instructions = instructions.Trim(),
        DueAtUtc = dueAtUtc,
        MaxScore = Math.Max(1m, Math.Round(maxScore, 2, MidpointRounding.AwayFromZero)),
        AllowLateSubmission = allowLateSubmission,
        LatePenaltyPercent = Math.Clamp(latePenaltyPercent, 0m, 100m),
        Status = status
    };

    public void Update(
        string title,
        string instructions,
        DateTimeOffset dueAtUtc,
        decimal maxScore,
        bool allowLateSubmission,
        decimal latePenaltyPercent,
        LmsAssignmentStatus status)
    {
        Title = title.Trim();
        Instructions = instructions.Trim();
        DueAtUtc = dueAtUtc;
        MaxScore = Math.Max(1m, Math.Round(maxScore, 2, MidpointRounding.AwayFromZero));
        AllowLateSubmission = allowLateSubmission;
        LatePenaltyPercent = Math.Clamp(latePenaltyPercent, 0m, 100m);
        Status = status;
    }
}

public sealed class LmsAssignmentSubmission : AuditableEntity<Guid>, ITenantEntity
{
    private LmsAssignmentSubmission() { }

    public Guid TenantId { get; private set; }
    public Guid LmsAssignmentId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid StudentId { get; private set; }
    public string SubmissionText { get; private set; } = string.Empty;
    public string? AttachmentFileName { get; private set; }
    public string? AttachmentContentType { get; private set; }
    public string? AttachmentStorageKey { get; private set; }
    public long? AttachmentSizeBytes { get; private set; }
    public DateTimeOffset SubmittedAtUtc { get; private set; }
    public bool IsLate { get; private set; }
    public LmsSubmissionStatus Status { get; private set; } = LmsSubmissionStatus.Submitted;
    public decimal? RawScore { get; private set; }
    public decimal? FinalScore { get; private set; }
    public string? FeedbackNotes { get; private set; }
    public string? GradedBy { get; private set; }
    public DateTimeOffset? GradedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsAssignmentSubmission Create(
        Guid tenantId,
        Guid assignmentId,
        Guid courseId,
        Guid studentId,
        string submissionText,
        DateTimeOffset dueAtUtc,
        DateTimeOffset now)
    {
        var isLate = now > dueAtUtc;
        return new LmsAssignmentSubmission
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            LmsAssignmentId = assignmentId,
            LmsCourseId = courseId,
            StudentId = studentId,
            SubmissionText = submissionText.Trim(),
            SubmittedAtUtc = now,
            IsLate = isLate,
            Status = isLate ? LmsSubmissionStatus.LateSubmitted : LmsSubmissionStatus.Submitted
        };
    }

    public void Resubmit(string submissionText, DateTimeOffset dueAtUtc, DateTimeOffset now)
    {
        if (Status == LmsSubmissionStatus.Graded)
        {
            throw new InvalidOperationException("Already graded submissions cannot be overwritten unless returned for revision.");
        }

        SubmissionText = submissionText.Trim();
        SubmittedAtUtc = now;
        IsLate = now > dueAtUtc;
        Status = IsLate ? LmsSubmissionStatus.LateSubmitted : LmsSubmissionStatus.Submitted;
    }

    public void SetAttachment(string fileName, string contentType, string storageKey, long sizeBytes)
    {
        AttachmentFileName = fileName.Trim();
        AttachmentContentType = contentType;
        AttachmentStorageKey = storageKey;
        AttachmentSizeBytes = sizeBytes;
    }

    public void Grade(
        decimal rawScore,
        decimal maxScore,
        decimal latePenaltyPercent,
        string? feedbackNotes,
        bool returnForRevision,
        string gradedBy,
        DateTimeOffset now)
    {
        var clamped = Math.Clamp(Math.Round(rawScore, 2, MidpointRounding.AwayFromZero), 0m, maxScore);
        RawScore = clamped;
        FinalScore = IsLate && latePenaltyPercent > 0m
            ? Math.Max(0m, Math.Round(clamped * (1m - (latePenaltyPercent / 100m)), 2, MidpointRounding.AwayFromZero))
            : clamped;
        FeedbackNotes = string.IsNullOrWhiteSpace(feedbackNotes) ? null : feedbackNotes.Trim();
        GradedBy = gradedBy;
        GradedAtUtc = now;
        Status = returnForRevision ? LmsSubmissionStatus.ReturnedForRevision : LmsSubmissionStatus.Graded;
    }
}

public sealed class LmsQuestionBankItem : AuditableEntity<Guid>, ITenantEntity
{
    private LmsQuestionBankItem() { }

    public Guid TenantId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public Guid? LmsCourseId { get; private set; }
    public string Topic { get; private set; } = string.Empty;
    public string QuestionText { get; private set; } = string.Empty;
    public LmsQuestionKind QuestionKind { get; private set; } = LmsQuestionKind.SingleChoice;
    /// <summary>JSON array of { key, label } options for choice/T-F questions.</summary>
    public string OptionsJson { get; private set; } = "[]";
    /// <summary>JSON array of correct option keys or expected text keywords (never sent during active student quiz attempts).</summary>
    public string CorrectAnswerKeysJson { get; private set; } = "[]";
    public string? Explanation { get; private set; }
    public decimal DefaultMarks { get; private set; } = 1m;
    public string Difficulty { get; private set; } = "Medium";
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsQuestionBankItem Create(
        Guid tenantId,
        Guid? subjectId,
        Guid? lmsCourseId,
        string topic,
        string questionText,
        LmsQuestionKind questionKind,
        string optionsJson,
        string correctAnswerKeysJson,
        string? explanation,
        decimal defaultMarks,
        string difficulty) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        SubjectId = subjectId,
        LmsCourseId = lmsCourseId,
        Topic = topic.Trim(),
        QuestionText = questionText.Trim(),
        QuestionKind = questionKind,
        OptionsJson = string.IsNullOrWhiteSpace(optionsJson) ? "[]" : optionsJson,
        CorrectAnswerKeysJson = string.IsNullOrWhiteSpace(correctAnswerKeysJson) ? "[]" : correctAnswerKeysJson,
        Explanation = string.IsNullOrWhiteSpace(explanation) ? null : explanation.Trim(),
        DefaultMarks = Math.Max(0.5m, Math.Round(defaultMarks, 2, MidpointRounding.AwayFromZero)),
        Difficulty = string.IsNullOrWhiteSpace(difficulty) ? "Medium" : difficulty.Trim(),
        IsActive = true
    };
}

public sealed class LmsQuiz : AuditableEntity<Guid>, ITenantEntity
{
    private LmsQuiz() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid? LmsLearningModuleId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public LmsAssessmentKind AssessmentKind { get; private set; } = LmsAssessmentKind.GradedQuiz;
    public string? Instructions { get; private set; }
    public int DurationMinutes { get; private set; } = 30;
    public decimal PassingPercent { get; private set; } = 50m;
    public int MaxAttempts { get; private set; } = 2;
    public bool ShuffleQuestions { get; private set; }
    public bool ShowExplanationsAfterSubmit { get; private set; } = true;
    public bool IsPublished { get; private set; } = true;
    public DateTimeOffset? AvailableFromUtc { get; private set; }
    public DateTimeOffset? AvailableUntilUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsQuiz Create(
        Guid tenantId,
        Guid lmsCourseId,
        Guid? moduleId,
        string title,
        LmsAssessmentKind assessmentKind,
        string? instructions,
        int durationMinutes,
        decimal passingPercent,
        int maxAttempts,
        bool shuffleQuestions,
        bool showExplanationsAfterSubmit,
        bool isPublished,
        DateTimeOffset? availableFromUtc,
        DateTimeOffset? availableUntilUtc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        LmsLearningModuleId = moduleId,
        Title = title.Trim(),
        AssessmentKind = assessmentKind,
        Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim(),
        DurationMinutes = Math.Clamp(durationMinutes, 1, 300),
        PassingPercent = Math.Clamp(passingPercent, 0m, 100m),
        MaxAttempts = Math.Clamp(maxAttempts, 1, 20),
        ShuffleQuestions = shuffleQuestions,
        ShowExplanationsAfterSubmit = showExplanationsAfterSubmit,
        IsPublished = isPublished,
        AvailableFromUtc = availableFromUtc,
        AvailableUntilUtc = availableUntilUtc
    };
}

public sealed class LmsQuizQuestion : AuditableEntity<Guid>, ITenantEntity
{
    private LmsQuizQuestion() { }

    public Guid TenantId { get; private set; }
    public Guid LmsQuizId { get; private set; }
    public Guid LmsQuestionBankItemId { get; private set; }
    public decimal MarksOverride { get; private set; }
    public int DisplayOrder { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsQuizQuestion Create(
        Guid tenantId,
        Guid quizId,
        Guid questionId,
        decimal marksOverride,
        int displayOrder) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsQuizId = quizId,
        LmsQuestionBankItemId = questionId,
        MarksOverride = Math.Max(0.5m, Math.Round(marksOverride, 2, MidpointRounding.AwayFromZero)),
        DisplayOrder = Math.Max(1, displayOrder)
    };
}

public sealed class LmsQuizAttempt : AuditableEntity<Guid>, ITenantEntity
{
    private LmsQuizAttempt() { }

    public Guid TenantId { get; private set; }
    public Guid LmsQuizId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid StudentId { get; private set; }
    public int AttemptNumber { get; private set; }
    public QuizAttemptStatus Status { get; private set; } = QuizAttemptStatus.InProgress;
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset? SubmittedAtUtc { get; private set; }
    public string AnswersJson { get; private set; } = "[]";
    public decimal ScoreObtained { get; private set; }
    public decimal MaxScore { get; private set; }
    public decimal Percentage { get; private set; }
    public bool Passed { get; private set; }
    public string? FacultyFeedback { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsQuizAttempt Start(
        Guid tenantId,
        Guid quizId,
        Guid courseId,
        Guid studentId,
        int attemptNumber,
        decimal maxScore,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsQuizId = quizId,
        LmsCourseId = courseId,
        StudentId = studentId,
        AttemptNumber = Math.Max(1, attemptNumber),
        Status = QuizAttemptStatus.InProgress,
        StartedAtUtc = now,
        MaxScore = Math.Max(1m, Math.Round(maxScore, 2, MidpointRounding.AwayFromZero)),
        ScoreObtained = 0m,
        Percentage = 0m,
        Passed = false
    };

    public void SubmitAndGrade(
        string answersJson,
        decimal scoreObtained,
        decimal maxScore,
        decimal passingPercent,
        DateTimeOffset now)
    {
        if (Status != QuizAttemptStatus.InProgress)
        {
            throw new InvalidOperationException("This quiz attempt has already been submitted.");
        }

        AnswersJson = answersJson;
        MaxScore = Math.Max(1m, Math.Round(maxScore, 2, MidpointRounding.AwayFromZero));
        ScoreObtained = Math.Clamp(Math.Round(scoreObtained, 2, MidpointRounding.AwayFromZero), 0m, MaxScore);
        Percentage = Math.Round(ScoreObtained / MaxScore * 100m, 2, MidpointRounding.AwayFromZero);
        Passed = Percentage >= passingPercent;
        SubmittedAtUtc = now;
        Status = QuizAttemptStatus.Graded;
    }

    public void AddFacultyReview(decimal? overrideScore, string? feedback, decimal passingPercent)
    {
        if (overrideScore.HasValue)
        {
            ScoreObtained = Math.Clamp(Math.Round(overrideScore.Value, 2, MidpointRounding.AwayFromZero), 0m, MaxScore);
            Percentage = Math.Round(ScoreObtained / MaxScore * 100m, 2, MidpointRounding.AwayFromZero);
            Passed = Percentage >= passingPercent;
        }
        if (!string.IsNullOrWhiteSpace(feedback))
        {
            FacultyFeedback = feedback.Trim();
        }
    }
}
