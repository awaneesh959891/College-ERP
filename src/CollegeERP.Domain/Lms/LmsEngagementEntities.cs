using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Lms;

public sealed class LmsDiscussionThread : AuditableEntity<Guid>, ITenantEntity
{
    private LmsDiscussionThread() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid? LmsLearningModuleId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public string AuthorName { get; private set; } = string.Empty;
    public string AuthorEmail { get; private set; } = string.Empty;
    public bool IsInstructorPost { get; private set; }
    public bool IsPinned { get; private set; }
    public bool IsLocked { get; private set; }
    public int ReplyCount { get; private set; }
    public DateTimeOffset LastActivityAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsDiscussionThread Create(
        Guid tenantId,
        Guid lmsCourseId,
        Guid? moduleId,
        string title,
        string body,
        string authorName,
        string authorEmail,
        bool isInstructorPost,
        bool isPinned,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        LmsLearningModuleId = moduleId,
        Title = title.Trim(),
        Body = body.Trim(),
        AuthorName = authorName.Trim(),
        AuthorEmail = authorEmail.Trim(),
        IsInstructorPost = isInstructorPost,
        IsPinned = isPinned,
        IsLocked = false,
        ReplyCount = 0,
        LastActivityAtUtc = now
    };

    public void RecordReply(DateTimeOffset now)
    {
        ReplyCount++;
        LastActivityAtUtc = now;
    }

    public void SetPinnedAndLocked(bool pinned, bool locked)
    {
        IsPinned = pinned;
        IsLocked = locked;
    }
}

public sealed class LmsDiscussionReply : AuditableEntity<Guid>, ITenantEntity
{
    private LmsDiscussionReply() { }

    public Guid TenantId { get; private set; }
    public Guid LmsDiscussionThreadId { get; private set; }
    public string Body { get; private set; } = string.Empty;
    public string AuthorName { get; private set; } = string.Empty;
    public string AuthorEmail { get; private set; } = string.Empty;
    public bool IsInstructorReply { get; private set; }
    public bool IsInstructorEndorsed { get; private set; }
    public DateTimeOffset PostedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsDiscussionReply Create(
        Guid tenantId,
        Guid threadId,
        string body,
        string authorName,
        string authorEmail,
        bool isInstructorReply,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsDiscussionThreadId = threadId,
        Body = body.Trim(),
        AuthorName = authorName.Trim(),
        AuthorEmail = authorEmail.Trim(),
        IsInstructorReply = isInstructorReply,
        IsInstructorEndorsed = isInstructorReply,
        PostedAtUtc = now
    };

    public void SetEndorsed(bool endorsed) => IsInstructorEndorsed = endorsed;
}

public sealed class LmsCourseAnnouncement : AuditableEntity<Guid>, ITenantEntity
{
    private LmsCourseAnnouncement() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;
    public string PublishedBy { get; private set; } = string.Empty;
    public bool IsPinned { get; private set; }
    public DateTimeOffset PublishedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsCourseAnnouncement Create(
        Guid tenantId,
        Guid lmsCourseId,
        string title,
        string message,
        string publishedBy,
        bool isPinned,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        Title = title.Trim(),
        Message = message.Trim(),
        PublishedBy = publishedBy.Trim(),
        IsPinned = isPinned,
        PublishedAtUtc = now
    };
}

public sealed class LmsFacultyFeedback : AuditableEntity<Guid>, ITenantEntity
{
    private LmsFacultyFeedback() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid StudentId { get; private set; }
    public string FeedbackCategory { get; private set; } = "Academic Progress";
    public int? RatingOutOf5 { get; private set; }
    public string Comments { get; private set; } = string.Empty;
    public string AuthorName { get; private set; } = string.Empty;
    public DateTimeOffset ProvidedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsFacultyFeedback Create(
        Guid tenantId,
        Guid lmsCourseId,
        Guid studentId,
        string category,
        int? ratingOutOf5,
        string comments,
        string authorName,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        StudentId = studentId,
        FeedbackCategory = string.IsNullOrWhiteSpace(category) ? "Academic Progress" : category.Trim(),
        RatingOutOf5 = ratingOutOf5.HasValue ? Math.Clamp(ratingOutOf5.Value, 1, 5) : null,
        Comments = comments.Trim(),
        AuthorName = authorName.Trim(),
        ProvidedAtUtc = now
    };
}

public sealed class LmsCompletionCertificate : AuditableEntity<Guid>, ITenantEntity
{
    private LmsCompletionCertificate() { }

    public Guid TenantId { get; private set; }
    public Guid LmsCourseId { get; private set; }
    public Guid StudentId { get; private set; }
    public string CertificateNumber { get; private set; } = string.Empty;
    public decimal CompletionPercent { get; private set; }
    public decimal FinalScorePercent { get; private set; }
    public DateTimeOffset IssuedAtUtc { get; private set; }
    public string IssuedBy { get; private set; } = string.Empty;
    public string VerificationHash { get; private set; } = string.Empty;
    public bool IsRevoked { get; private set; }
    public string? RevokeReason { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static LmsCompletionCertificate Create(
        Guid tenantId,
        Guid lmsCourseId,
        Guid studentId,
        string certificateNumber,
        decimal completionPercent,
        decimal finalScorePercent,
        string issuedBy,
        string verificationHash,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        LmsCourseId = lmsCourseId,
        StudentId = studentId,
        CertificateNumber = certificateNumber.Trim().ToUpperInvariant(),
        CompletionPercent = Math.Clamp(Math.Round(completionPercent, 1, MidpointRounding.AwayFromZero), 0m, 100m),
        FinalScorePercent = Math.Clamp(Math.Round(finalScorePercent, 2, MidpointRounding.AwayFromZero), 0m, 100m),
        IssuedBy = issuedBy.Trim(),
        VerificationHash = verificationHash,
        IssuedAtUtc = now,
        IsRevoked = false
    };

    public void Revoke(string reason)
    {
        IsRevoked = true;
        RevokeReason = reason.Trim();
    }
}
