using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Lms;

public sealed class LmsCourse : AuditableEntity<Guid>, ITenantEntity
{
    private LmsCourse() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Subtitle { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public Guid? AcademicYearId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public Guid? CourseId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public Guid? InstructorFacultyId { get; private set; }
    public string InstructorName { get; private set; } = string.Empty;
    public LmsCourseStatus Status { get; private set; } = LmsCourseStatus.Draft;
    public ContentAccessPolicy AccessPolicy { get; private set; } = ContentAccessPolicy.EnrolledStudentsOnly;
    public bool RequireSequentialProgress { get; private set; }
    public decimal MinimumCompletionPercentForCertificate { get; private set; } = 80m;
    public decimal MinimumPassScorePercent { get; private set; } = 50m;
    public bool CertificateEnabled { get; private set; } = true;
    public string? CoverColorTheme { get; private set; }
    public DateTimeOffset? PublishedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsCourse Create(
        Guid tenantId,
        string code,
        string title,
        string? subtitle,
        string description,
        Guid? academicYearId,
        Guid? semesterId,
        Guid? courseId,
        Guid? subjectId,
        Guid? instructorFacultyId,
        string instructorName,
        ContentAccessPolicy accessPolicy,
        bool requireSequentialProgress,
        decimal minimumCompletionPercentForCertificate,
        decimal minimumPassScorePercent,
        bool certificateEnabled,
        string? coverColorTheme) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        Subtitle = string.IsNullOrWhiteSpace(subtitle) ? null : subtitle.Trim(),
        Description = description.Trim(),
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        CourseId = courseId,
        SubjectId = subjectId,
        InstructorFacultyId = instructorFacultyId,
        InstructorName = string.IsNullOrWhiteSpace(instructorName) ? "Faculty Instructor" : instructorName.Trim(),
        Status = LmsCourseStatus.Draft,
        AccessPolicy = accessPolicy,
        RequireSequentialProgress = requireSequentialProgress,
        MinimumCompletionPercentForCertificate = Math.Clamp(minimumCompletionPercentForCertificate, 1m, 100m),
        MinimumPassScorePercent = Math.Clamp(minimumPassScorePercent, 0m, 100m),
        CertificateEnabled = certificateEnabled,
        CoverColorTheme = string.IsNullOrWhiteSpace(coverColorTheme) ? "indigo" : coverColorTheme.Trim().ToLowerInvariant()
    };

    public void Update(
        string title,
        string? subtitle,
        string description,
        Guid? academicYearId,
        Guid? semesterId,
        Guid? courseId,
        Guid? subjectId,
        Guid? instructorFacultyId,
        string instructorName,
        ContentAccessPolicy accessPolicy,
        bool requireSequentialProgress,
        decimal minimumCompletionPercentForCertificate,
        decimal minimumPassScorePercent,
        bool certificateEnabled,
        string? coverColorTheme)
    {
        Title = title.Trim();
        Subtitle = string.IsNullOrWhiteSpace(subtitle) ? null : subtitle.Trim();
        Description = description.Trim();
        AcademicYearId = academicYearId;
        SemesterId = semesterId;
        CourseId = courseId;
        SubjectId = subjectId;
        InstructorFacultyId = instructorFacultyId;
        InstructorName = string.IsNullOrWhiteSpace(instructorName) ? InstructorName : instructorName.Trim();
        AccessPolicy = accessPolicy;
        RequireSequentialProgress = requireSequentialProgress;
        MinimumCompletionPercentForCertificate = Math.Clamp(minimumCompletionPercentForCertificate, 1m, 100m);
        MinimumPassScorePercent = Math.Clamp(minimumPassScorePercent, 0m, 100m);
        CertificateEnabled = certificateEnabled;
        CoverColorTheme = string.IsNullOrWhiteSpace(coverColorTheme) ? CoverColorTheme : coverColorTheme.Trim().ToLowerInvariant();
    }

    public void Publish(DateTimeOffset now)
    {
        Status = LmsCourseStatus.Published;
        PublishedAtUtc ??= now;
    }

    public void Archive() => Status = LmsCourseStatus.Archived;
}

public sealed class LmsCourseEnrollment : AuditableEntity<Guid>, ITenantEntity
{
    private LmsCourseEnrollment() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid StudentId { get; private set; }
    public bool AccessRevoked { get; private set; }
    public decimal CompletionPercent { get; private set; }
    public int CompletedLessonsCount { get; private set; }
    public decimal AverageAssignmentPercent { get; private set; }
    public decimal AverageQuizPercent { get; private set; }
    public DateTimeOffset EnrolledAtUtc { get; private set; }
    public DateTimeOffset? LastAccessedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsCourseEnrollment Create(Guid tenantId, Guid lmsCourseId, Guid studentId, DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        StudentId = studentId,
        AccessRevoked = false,
        CompletionPercent = 0m,
        CompletedLessonsCount = 0,
        EnrolledAtUtc = now,
        LastAccessedAtUtc = now
    };

    public void UpdateProgress(int completedLessons, int totalPublishedLessons, DateTimeOffset now)
    {
        CompletedLessonsCount = Math.Max(0, completedLessons);
        CompletionPercent = totalPublishedLessons <= 0
            ? 0m
            : Math.Clamp(Math.Round((decimal)completedLessons / totalPublishedLessons * 100m, 1, MidpointRounding.AwayFromZero), 0m, 100m);
        LastAccessedAtUtc = now;
        if (CompletionPercent >= 100m)
        {
            CompletedAtUtc ??= now;
        }
    }

    public void UpdateAssessmentScores(decimal avgAssignmentPercent, decimal avgQuizPercent)
    {
        AverageAssignmentPercent = Math.Clamp(Math.Round(avgAssignmentPercent, 2, MidpointRounding.AwayFromZero), 0m, 100m);
        AverageQuizPercent = Math.Clamp(Math.Round(avgQuizPercent, 2, MidpointRounding.AwayFromZero), 0m, 100m);
    }

    public void SetAccessRevoked(bool revoked) => AccessRevoked = revoked;
}

public sealed class LmsLearningModule : AuditableEntity<Guid>, ITenantEntity
{
    private LmsLearningModule() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int SequenceOrder { get; private set; }
    public bool IsPublished { get; private set; } = true;
    public DateTimeOffset? UnlockAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsLearningModule Create(
        Guid tenantId,
        Guid lmsCourseId,
        string title,
        string? description,
        int sequenceOrder,
        bool isPublished,
        DateTimeOffset? unlockAtUtc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        Title = title.Trim(),
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        SequenceOrder = Math.Max(1, sequenceOrder),
        IsPublished = isPublished,
        UnlockAtUtc = unlockAtUtc
    };

    public void Update(string title, string? description, int sequenceOrder, bool isPublished, DateTimeOffset? unlockAtUtc)
    {
        Title = title.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        SequenceOrder = Math.Max(1, sequenceOrder);
        IsPublished = isPublished;
        UnlockAtUtc = unlockAtUtc;
    }
}

public sealed class LmsLesson : AuditableEntity<Guid>, ITenantEntity
{
    private LmsLesson() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid LmsLearningModuleId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public LessonContentType ContentType { get; private set; } = LessonContentType.LectureNotes;
    public string? Summary { get; private set; }
    public string? VideoUrl { get; private set; }
    public string? LectureNotesMarkdown { get; private set; }
    public string? ExternalResourceUrl { get; private set; }
    public string? AttachmentFileName { get; private set; }
    public string? AttachmentContentType { get; private set; }
    public string? AttachmentStorageKey { get; private set; }
    public long? AttachmentSizeBytes { get; private set; }
    public int DurationMinutes { get; private set; }
    public int SequenceOrder { get; private set; }
    public bool IsPublished { get; private set; } = true;
    public bool IsPreviewAllowed { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsLesson Create(
        Guid tenantId,
        Guid lmsCourseId,
        Guid moduleId,
        string title,
        LessonContentType contentType,
        string? summary,
        string? videoUrl,
        string? lectureNotesMarkdown,
        string? externalResourceUrl,
        int durationMinutes,
        int sequenceOrder,
        bool isPublished,
        bool isPreviewAllowed) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        LmsLearningModuleId = moduleId,
        Title = title.Trim(),
        ContentType = contentType,
        Summary = string.IsNullOrWhiteSpace(summary) ? null : summary.Trim(),
        VideoUrl = string.IsNullOrWhiteSpace(videoUrl) ? null : videoUrl.Trim(),
        LectureNotesMarkdown = string.IsNullOrWhiteSpace(lectureNotesMarkdown) ? null : lectureNotesMarkdown.Trim(),
        ExternalResourceUrl = string.IsNullOrWhiteSpace(externalResourceUrl) ? null : externalResourceUrl.Trim(),
        DurationMinutes = Math.Clamp(durationMinutes, 1, 600),
        SequenceOrder = Math.Max(1, sequenceOrder),
        IsPublished = isPublished,
        IsPreviewAllowed = isPreviewAllowed
    };

    public void Update(
        string title,
        LessonContentType contentType,
        string? summary,
        string? videoUrl,
        string? lectureNotesMarkdown,
        string? externalResourceUrl,
        int durationMinutes,
        int sequenceOrder,
        bool isPublished,
        bool isPreviewAllowed)
    {
        Title = title.Trim();
        ContentType = contentType;
        Summary = string.IsNullOrWhiteSpace(summary) ? null : summary.Trim();
        VideoUrl = string.IsNullOrWhiteSpace(videoUrl) ? null : videoUrl.Trim();
        LectureNotesMarkdown = string.IsNullOrWhiteSpace(lectureNotesMarkdown) ? null : lectureNotesMarkdown.Trim();
        ExternalResourceUrl = string.IsNullOrWhiteSpace(externalResourceUrl) ? null : externalResourceUrl.Trim();
        DurationMinutes = Math.Clamp(durationMinutes, 1, 600);
        SequenceOrder = Math.Max(1, sequenceOrder);
        IsPublished = isPublished;
        IsPreviewAllowed = isPreviewAllowed;
    }

    public void SetAttachment(string fileName, string contentType, string storageKey, long sizeBytes)
    {
        AttachmentFileName = fileName.Trim();
        AttachmentContentType = contentType;
        AttachmentStorageKey = storageKey;
        AttachmentSizeBytes = sizeBytes;
    }
}

public sealed class LmsLessonProgress : AuditableEntity<Guid>, ITenantEntity
{
    private LmsLessonProgress() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid LmsLessonId { get; private set; }
    public Guid StudentId { get; private set; }
    public int WatchedSeconds { get; private set; }
    public decimal ProgressPercent { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public DateTimeOffset LastViewedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsLessonProgress Create(
        Guid tenantId,
        Guid lmsCourseId,
        Guid lmsLessonId,
        Guid studentId,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        LmsLessonId = lmsLessonId,
        StudentId = studentId,
        WatchedSeconds = 0,
        ProgressPercent = 0m,
        IsCompleted = false,
        LastViewedAtUtc = now
    };

    public void RecordView(int watchedSeconds, decimal progressPercent, bool markCompleted, DateTimeOffset now)
    {
        WatchedSeconds = Math.Max(WatchedSeconds, Math.Max(0, watchedSeconds));
        ProgressPercent = markCompleted
            ? 100m
            : Math.Max(ProgressPercent, Math.Clamp(Math.Round(progressPercent, 1, MidpointRounding.AwayFromZero), 0m, 100m));
        LastViewedAtUtc = now;

        if (markCompleted || ProgressPercent >= 100m)
        {
            IsCompleted = true;
            ProgressPercent = 100m;
            CompletedAtUtc ??= now;
        }
    }
}
