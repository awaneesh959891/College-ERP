using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Exams;

public sealed class QuestionBankItem : AuditableEntity<Guid>, ITenantEntity
{
    private QuestionBankItem() { }

    public Guid TenantId { get; private set; }
    public Guid SubjectId { get; private set; }
    public string UnitOrTopic { get; private set; } = string.Empty;
    public string QuestionText { get; private set; } = string.Empty;
    public QuestionType QuestionType { get; private set; }
    public QuestionDifficulty Difficulty { get; private set; }
    public decimal Marks { get; private set; }
    public string? BloomsLevel { get; private set; }
    public string? ModelAnswer { get; private set; }
    public Guid? AuthoredByFacultyId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static QuestionBankItem Create(
        Guid tenantId,
        Guid subjectId,
        string unitOrTopic,
        string questionText,
        QuestionType questionType,
        QuestionDifficulty difficulty,
        decimal marks,
        string? bloomsLevel,
        string? modelAnswer,
        Guid? authoredByFacultyId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        SubjectId = subjectId,
        UnitOrTopic = unitOrTopic.Trim(),
        QuestionText = questionText.Trim(),
        QuestionType = questionType,
        Difficulty = difficulty,
        Marks = Math.Max(0.5m, marks),
        BloomsLevel = string.IsNullOrWhiteSpace(bloomsLevel) ? null : bloomsLevel.Trim(),
        ModelAnswer = string.IsNullOrWhiteSpace(modelAnswer) ? null : modelAnswer.Trim(),
        AuthoredByFacultyId = authoredByFacultyId,
        IsActive = true
    };
}

public sealed class QuestionPaper : AuditableEntity<Guid>, ITenantEntity
{
    private QuestionPaper() { }

    public Guid TenantId { get; private set; }
    public Guid? ExamCycleId { get; private set; }
    public Guid SubjectId { get; private set; }
    public string PaperCode { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? SetLabel { get; private set; }
    public decimal TotalMarks { get; private set; }
    public int DurationMinutes { get; private set; } = 180;
    public string? Instructions { get; private set; }
    public QuestionPaperStatus Status { get; private set; } = QuestionPaperStatus.Draft;
    public string? ModeratedBy { get; private set; }
    public DateTimeOffset? ModeratedAtUtc { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTimeOffset? ApprovedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static QuestionPaper Create(
        Guid tenantId,
        Guid? examCycleId,
        Guid subjectId,
        string paperCode,
        string title,
        string? setLabel,
        decimal totalMarks,
        int durationMinutes,
        string? instructions) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        SubjectId = subjectId,
        PaperCode = paperCode.Trim().ToUpperInvariant(),
        Title = title.Trim(),
        SetLabel = string.IsNullOrWhiteSpace(setLabel) ? "Set A" : setLabel.Trim(),
        TotalMarks = Math.Max(1m, totalMarks),
        DurationMinutes = Math.Clamp(durationMinutes, 15, 360),
        Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim(),
        Status = QuestionPaperStatus.Draft
    };

    public void Moderate(string moderatedBy, DateTimeOffset now)
    {
        if (Status == QuestionPaperStatus.Locked)
        {
            throw new InvalidOperationException("Locked question paper cannot be modified.");
        }

        Status = QuestionPaperStatus.Moderated;
        ModeratedBy = moderatedBy.Trim();
        ModeratedAtUtc = now;
    }

    public void Approve(string approvedBy, DateTimeOffset now)
    {
        if (Status == QuestionPaperStatus.Locked)
        {
            throw new InvalidOperationException("Locked question paper is already finalized.");
        }

        Status = QuestionPaperStatus.Approved;
        ApprovedBy = approvedBy.Trim();
        ApprovedAtUtc = now;
    }

    public void Lock() => Status = QuestionPaperStatus.Locked;
}

public sealed class QuestionPaperQuestion : AuditableEntity<Guid>, ITenantEntity
{
    private QuestionPaperQuestion() { }

    public Guid TenantId { get; private set; }
    public Guid QuestionPaperId { get; private set; }
    public Guid QuestionBankItemId { get; private set; }
    public int QuestionOrder { get; private set; }
    public string SectionLabel { get; private set; } = "Section A";
    public decimal AllocatedMarks { get; private set; }
    public bool IsCompulsory { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static QuestionPaperQuestion Create(
        Guid tenantId,
        Guid questionPaperId,
        Guid questionBankItemId,
        int questionOrder,
        string sectionLabel,
        decimal allocatedMarks,
        bool isCompulsory) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        QuestionPaperId = questionPaperId,
        QuestionBankItemId = questionBankItemId,
        QuestionOrder = Math.Max(1, questionOrder),
        SectionLabel = string.IsNullOrWhiteSpace(sectionLabel) ? "Section A" : sectionLabel.Trim(),
        AllocatedMarks = Math.Max(0.5m, allocatedMarks),
        IsCompulsory = isCompulsory
    };
}
