using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Exams;

public sealed class StudentExamMark : AuditableEntity<Guid>, ITenantEntity
{
    private StudentExamMark() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public Guid ExamScheduleSlotId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid? CourseRegistrationId { get; private set; }
    public decimal InternalMarks { get; private set; }
    public decimal PracticalMarks { get; private set; }
    public decimal ExternalMarks { get; private set; }
    public decimal GraceMarks { get; private set; }
    public decimal TotalMarks { get; private set; }
    public decimal MaxMarks { get; private set; }
    public decimal Percentage { get; private set; }
    public string LetterGrade { get; private set; } = "P";
    public decimal GradePoints { get; private set; }
    public bool IsAbsent { get; private set; }
    public ResultOutcome Outcome { get; private set; } = ResultOutcome.Pending;
    public MarksEntryStatus Status { get; private set; } = MarksEntryStatus.Draft;
    public bool IsLocked { get; private set; }
    public int ResultVersionNumber { get; private set; } = 1;
    public string? EnteredBy { get; private set; }
    public DateTimeOffset? EnteredAtUtc { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentExamMark Create(
        Guid tenantId,
        Guid examCycleId,
        Guid examScheduleSlotId,
        Guid studentId,
        Guid subjectId,
        Guid? courseRegistrationId,
        decimal internalMarks,
        decimal practicalMarks,
        decimal externalMarks,
        decimal graceMarks,
        decimal maxMarks,
        bool isAbsent,
        string enteredBy,
        string? remarks,
        DateTimeOffset now)
    {
        var mark = new StudentExamMark
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ExamCycleId = examCycleId,
            ExamScheduleSlotId = examScheduleSlotId,
            StudentId = studentId,
            SubjectId = subjectId,
            CourseRegistrationId = courseRegistrationId,
            MaxMarks = Math.Max(1m, maxMarks),
            Status = MarksEntryStatus.Draft
        };

        mark.ApplyScores(internalMarks, practicalMarks, externalMarks, graceMarks, isAbsent, enteredBy, remarks, now);
        return mark;
    }

    public void UpdateMarks(
        decimal internalMarks,
        decimal practicalMarks,
        decimal externalMarks,
        decimal graceMarks,
        bool isAbsent,
        bool submit,
        string enteredBy,
        string? remarks,
        DateTimeOffset now)
    {
        if (IsLocked || Status == MarksEntryStatus.Published)
        {
            throw new InvalidOperationException("Published or locked examination marks cannot be altered directly. Use an approved revaluation workflow.");
        }

        ApplyScores(internalMarks, practicalMarks, externalMarks, graceMarks, isAbsent, enteredBy, remarks, now);
        Status = submit ? MarksEntryStatus.Submitted : MarksEntryStatus.Draft;
    }

    public void Submit(string submittedBy, DateTimeOffset now)
    {
        if (IsLocked || Status == MarksEntryStatus.Published)
        {
            throw new InvalidOperationException("Published marks cannot be re-submitted.");
        }

        EnteredBy = submittedBy.Trim();
        EnteredAtUtc = now;
        Status = MarksEntryStatus.Submitted;
    }

    public void Verify(string verifiedBy, DateTimeOffset now)
    {
        if (IsLocked || Status == MarksEntryStatus.Published)
        {
            throw new InvalidOperationException("Published marks are already locked.");
        }

        if (Status is not (MarksEntryStatus.Draft or MarksEntryStatus.Submitted or MarksEntryStatus.Verified))
        {
            throw new InvalidOperationException($"Cannot verify marks from '{Status}' status.");
        }

        VerifiedBy = verifiedBy.Trim();
        VerifiedAtUtc = now;
        Status = MarksEntryStatus.Verified;
    }

    public void Approve(string approvedBy, DateTimeOffset now)
    {
        if (IsLocked || Status == MarksEntryStatus.Published)
        {
            throw new InvalidOperationException("Published marks are already locked.");
        }

        if (Status is not (MarksEntryStatus.Verified or MarksEntryStatus.Approved))
        {
            throw new InvalidOperationException("Marks must be verified before approval.");
        }

        ApprovedBy = approvedBy.Trim();
        ApprovedAtUtc = now;
        Status = MarksEntryStatus.Approved;
    }

    public void Publish(
        IReadOnlyList<GradingBand> bands,
        decimal passingMarks,
        int resultVersionNumber,
        DateTimeOffset now)
    {
        if (Status != MarksEntryStatus.Approved && Status != MarksEntryStatus.Published)
        {
            throw new InvalidOperationException("Marks must be approved prior to result publication.");
        }

        ComputeGradeAndOutcome(bands, passingMarks);
        Status = MarksEntryStatus.Published;
        IsLocked = true;
        ResultVersionNumber = resultVersionNumber;
        PublishedAtUtc = now;
    }

    public void ApplyAuthorizedRevaluationRevision(
        decimal revisedInternalMarks,
        decimal revisedPracticalMarks,
        decimal revisedExternalMarks,
        decimal revisedGraceMarks,
        IReadOnlyList<GradingBand> bands,
        decimal passingMarks,
        int newResultVersionNumber,
        string reviewer,
        string reason,
        DateTimeOffset now)
    {
        InternalMarks = Math.Max(0m, revisedInternalMarks);
        PracticalMarks = Math.Max(0m, revisedPracticalMarks);
        ExternalMarks = Math.Max(0m, revisedExternalMarks);
        GraceMarks = Math.Max(0m, revisedGraceMarks);
        IsAbsent = false;
        TotalMarks = Math.Round(InternalMarks + PracticalMarks + ExternalMarks + GraceMarks, 2);
        Percentage = MaxMarks > 0m ? Math.Round(Math.Clamp(TotalMarks / MaxMarks * 100m, 0m, 100m), 2) : 0m;
        Remarks = $"Revaluation revision by {reviewer}: {reason}";
        ApprovedBy = reviewer.Trim();
        ApprovedAtUtc = now;
        PublishedAtUtc = now;
        ResultVersionNumber = newResultVersionNumber;
        Status = MarksEntryStatus.Published;
        IsLocked = true;

        ComputeGradeAndOutcome(bands, passingMarks);
    }

    public void ComputeGradeAndOutcome(IReadOnlyList<GradingBand> bands, decimal passingMarks)
    {
        var (grade, gp, isPassingBand) = GradingSystem.ResolveGrade(bands, Percentage, IsAbsent);
        LetterGrade = grade;
        GradePoints = gp;
        if (IsAbsent)
        {
            Outcome = ResultOutcome.Absent;
        }
        else if (isPassingBand && TotalMarks >= passingMarks)
        {
            Outcome = ResultOutcome.Pass;
        }
        else
        {
            Outcome = ResultOutcome.Fail;
        }
    }

    private void ApplyScores(
        decimal internalMarks,
        decimal practicalMarks,
        decimal externalMarks,
        decimal graceMarks,
        bool isAbsent,
        string enteredBy,
        string? remarks,
        DateTimeOffset now)
    {
        IsAbsent = isAbsent;
        InternalMarks = isAbsent ? 0m : Math.Max(0m, internalMarks);
        PracticalMarks = isAbsent ? 0m : Math.Max(0m, practicalMarks);
        ExternalMarks = isAbsent ? 0m : Math.Max(0m, externalMarks);
        GraceMarks = isAbsent ? 0m : Math.Max(0m, graceMarks);
        TotalMarks = isAbsent ? 0m : Math.Round(InternalMarks + PracticalMarks + ExternalMarks + GraceMarks, 2);
        Percentage = MaxMarks > 0m ? Math.Round(Math.Clamp(TotalMarks / MaxMarks * 100m, 0m, 100m), 2) : 0m;
        EnteredBy = enteredBy.Trim();
        EnteredAtUtc = now;
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
    }
}

public sealed class StudentSemesterResult : AuditableEntity<Guid>, ITenantEntity
{
    private StudentSemesterResult() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid SemesterId { get; private set; }
    public string GradeCardNumber { get; private set; } = string.Empty;
    public int ResultVersionNumber { get; private set; } = 1;
    public bool IsLatestVersion { get; private set; } = true;
    public decimal TotalCreditsAttempted { get; private set; }
    public decimal TotalCreditsEarned { get; private set; }
    public decimal SemesterGpa { get; private set; }
    public decimal CumulativeGpa { get; private set; }
    public decimal OverallPercentage { get; private set; }
    public ResultOutcome OverallOutcome { get; private set; }
    public int BacklogSubjectsCount { get; private set; }
    public DateTimeOffset PublishedAtUtc { get; private set; }
    public string PublishedBy { get; private set; } = string.Empty;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentSemesterResult Create(
        Guid tenantId,
        Guid examCycleId,
        Guid studentId,
        Guid academicYearId,
        Guid semesterId,
        string gradeCardNumber,
        int resultVersionNumber,
        decimal totalCreditsAttempted,
        decimal totalCreditsEarned,
        decimal semesterGpa,
        decimal cumulativeGpa,
        decimal overallPercentage,
        ResultOutcome overallOutcome,
        int backlogSubjectsCount,
        string publishedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        StudentId = studentId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        GradeCardNumber = gradeCardNumber.Trim().ToUpperInvariant(),
        ResultVersionNumber = resultVersionNumber,
        IsLatestVersion = true,
        TotalCreditsAttempted = Math.Max(0m, totalCreditsAttempted),
        TotalCreditsEarned = Math.Max(0m, totalCreditsEarned),
        SemesterGpa = Math.Round(Math.Max(0m, semesterGpa), 2),
        CumulativeGpa = Math.Round(Math.Max(0m, cumulativeGpa), 2),
        OverallPercentage = Math.Round(Math.Clamp(overallPercentage, 0m, 100m), 2),
        OverallOutcome = overallOutcome,
        BacklogSubjectsCount = Math.Max(0, backlogSubjectsCount),
        PublishedBy = publishedBy.Trim(),
        PublishedAtUtc = now
    };

    public void Supersede() => IsLatestVersion = false;
}

public sealed class ExamResultVersion : AuditableEntity<Guid>, ITenantEntity
{
    private ExamResultVersion() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public int VersionNumber { get; private set; }
    public string TriggerReason { get; private set; } = string.Empty;
    public int StudentsPublishedCount { get; private set; }
    public int PassCount { get; private set; }
    public int FailCount { get; private set; }
    public decimal AverageSgpa { get; private set; }
    public string SnapshotJson { get; private set; } = "[]";
    public string PublishedBy { get; private set; } = string.Empty;
    public DateTimeOffset PublishedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ExamResultVersion Create(
        Guid tenantId,
        Guid examCycleId,
        int versionNumber,
        string triggerReason,
        int studentsPublishedCount,
        int passCount,
        int failCount,
        decimal averageSgpa,
        string snapshotJson,
        string publishedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        VersionNumber = versionNumber,
        TriggerReason = triggerReason.Trim(),
        StudentsPublishedCount = Math.Max(0, studentsPublishedCount),
        PassCount = Math.Max(0, passCount),
        FailCount = Math.Max(0, failCount),
        AverageSgpa = Math.Round(Math.Max(0m, averageSgpa), 2),
        SnapshotJson = string.IsNullOrWhiteSpace(snapshotJson) ? "[]" : snapshotJson,
        PublishedBy = publishedBy.Trim(),
        PublishedAtUtc = now
    };
}

public sealed class ExamResultAuditLog : AuditableEntity<Guid>, ITenantEntity
{
    private ExamResultAuditLog() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public Guid? StudentExamMarkId { get; private set; }
    public Guid? StudentId { get; private set; }
    public string ActionType { get; private set; } = string.Empty;
    public int ResultVersionNumber { get; private set; }
    public string? PreviousValueJson { get; private set; }
    public string? NewValueJson { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public string PerformedBy { get; private set; } = string.Empty;
    public DateTimeOffset PerformedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ExamResultAuditLog Create(
        Guid tenantId,
        Guid examCycleId,
        Guid? studentExamMarkId,
        Guid? studentId,
        string actionType,
        int resultVersionNumber,
        string? previousValueJson,
        string? newValueJson,
        string reason,
        string performedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        StudentExamMarkId = studentExamMarkId,
        StudentId = studentId,
        ActionType = actionType.Trim(),
        ResultVersionNumber = resultVersionNumber,
        PreviousValueJson = previousValueJson,
        NewValueJson = newValueJson,
        Reason = reason.Trim(),
        PerformedBy = performedBy.Trim(),
        PerformedAtUtc = now
    };
}

public sealed class RevaluationRequest : AuditableEntity<Guid>, ITenantEntity
{
    private RevaluationRequest() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public Guid StudentExamMarkId { get; private set; }
    public Guid StudentId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public decimal OriginalTotalMarks { get; private set; }
    public decimal? RevisedTotalMarks { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public RevaluationStatus Status { get; private set; } = RevaluationStatus.Submitted;
    public string RequestedBy { get; private set; } = string.Empty;
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }
    public string? ReviewerNotes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static RevaluationRequest Create(
        Guid tenantId,
        Guid examCycleId,
        Guid studentExamMarkId,
        Guid studentId,
        string requestNumber,
        decimal originalTotalMarks,
        string reason,
        string requestedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        StudentExamMarkId = studentExamMarkId,
        StudentId = studentId,
        RequestNumber = requestNumber.Trim().ToUpperInvariant(),
        OriginalTotalMarks = originalTotalMarks,
        Reason = reason.Trim(),
        Status = RevaluationStatus.Submitted,
        RequestedBy = requestedBy.Trim()
    };

    public void Resolve(
        RevaluationStatus outcomeStatus,
        decimal? revisedTotalMarks,
        string? reviewerNotes,
        string reviewedBy,
        DateTimeOffset now)
    {
        if (Status is not (RevaluationStatus.Submitted or RevaluationStatus.UnderReview))
        {
            throw new InvalidOperationException($"Cannot review revaluation request in '{Status}' status.");
        }

        Status = outcomeStatus;
        RevisedTotalMarks = revisedTotalMarks;
        ReviewerNotes = string.IsNullOrWhiteSpace(reviewerNotes) ? null : reviewerNotes.Trim();
        ReviewedBy = reviewedBy.Trim();
        ReviewedAtUtc = now;
    }
}

public sealed class StudentBacklog : AuditableEntity<Guid>, ITenantEntity
{
    private StudentBacklog() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid OriginalExamCycleId { get; private set; }
    public Guid? SupplementaryExamCycleId { get; private set; }
    public int AttemptCount { get; private set; } = 1;
    public BacklogStatus Status { get; private set; } = BacklogStatus.Open;
    public DateTimeOffset? ClearedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static StudentBacklog Create(
        Guid tenantId,
        Guid studentId,
        Guid subjectId,
        Guid originalExamCycleId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        SubjectId = subjectId,
        OriginalExamCycleId = originalExamCycleId,
        AttemptCount = 1,
        Status = BacklogStatus.Open
    };

    public void RegisterSupplementary(Guid supplementaryExamCycleId)
    {
        if (Status == BacklogStatus.Cleared)
        {
            throw new InvalidOperationException("Backlog is already cleared.");
        }

        SupplementaryExamCycleId = supplementaryExamCycleId;
        AttemptCount += 1;
        Status = BacklogStatus.RegisteredSupplementary;
    }

    public void MarkCleared(DateTimeOffset now)
    {
        Status = BacklogStatus.Cleared;
        ClearedAtUtc = now;
    }
}
