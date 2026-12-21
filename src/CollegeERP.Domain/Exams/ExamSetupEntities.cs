using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Exams;

public sealed class GradingSystem : AuditableEntity<Guid>, ITenantEntity
{
    private GradingSystem() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal ScaleMaxPoints { get; private set; } = 10m;
    public decimal PassingPercentage { get; private set; } = 40m;
    public decimal PassingGradePoints { get; private set; } = 4m;
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static GradingSystem Create(
        Guid tenantId,
        string code,
        string name,
        decimal scaleMaxPoints,
        decimal passingPercentage,
        decimal passingGradePoints,
        bool isDefault,
        string? description,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        ScaleMaxPoints = Math.Clamp(scaleMaxPoints, 4m, 100m),
        PassingPercentage = Math.Clamp(passingPercentage, 1m, 100m),
        PassingGradePoints = Math.Clamp(passingGradePoints, 0m, Math.Clamp(scaleMaxPoints, 4m, 100m)),
        IsDefault = isDefault,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsActive = isActive
    };

    public void Update(
        string name,
        decimal scaleMaxPoints,
        decimal passingPercentage,
        decimal passingGradePoints,
        bool isDefault,
        string? description,
        bool isActive)
    {
        Name = name.Trim();
        ScaleMaxPoints = Math.Clamp(scaleMaxPoints, 4m, 100m);
        PassingPercentage = Math.Clamp(passingPercentage, 1m, 100m);
        PassingGradePoints = Math.Clamp(passingGradePoints, 0m, ScaleMaxPoints);
        IsDefault = isDefault;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }

    public static (string LetterGrade, decimal GradePoints, bool IsPassing) ResolveGrade(
        IReadOnlyList<GradingBand> bands,
        decimal percentage,
        bool isAbsent)
    {
        if (isAbsent)
        {
            return ("AB", 0m, false);
        }

        var ordered = bands.OrderByDescending(b => b.MinPercentage).ToList();
        var match = ordered.FirstOrDefault(b => percentage >= b.MinPercentage && percentage <= b.MaxPercentage)
            ?? ordered.FirstOrDefault(b => percentage >= b.MinPercentage)
            ?? ordered.LastOrDefault();

        if (match is null)
        {
            return percentage >= 40m ? ("P", 4m, true) : ("F", 0m, false);
        }

        return (match.LetterGrade, match.GradePoints, match.IsPassingGrade);
    }
}

public sealed class GradingBand : AuditableEntity<Guid>, ITenantEntity
{
    private GradingBand() { }

    public Guid TenantId { get; private set; }
    public Guid GradingSystemId { get; private set; }
    public string LetterGrade { get; private set; } = string.Empty;
    public decimal MinPercentage { get; private set; }
    public decimal MaxPercentage { get; private set; }
    public decimal GradePoints { get; private set; }
    public bool IsPassingGrade { get; private set; } = true;
    public string? PerformanceLabel { get; private set; }
    public int DisplayOrder { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static GradingBand Create(
        Guid tenantId,
        Guid gradingSystemId,
        string letterGrade,
        decimal minPercentage,
        decimal maxPercentage,
        decimal gradePoints,
        bool isPassingGrade,
        string? performanceLabel,
        int displayOrder) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        GradingSystemId = gradingSystemId,
        LetterGrade = letterGrade.Trim().ToUpperInvariant(),
        MinPercentage = Math.Clamp(minPercentage, 0m, 100m),
        MaxPercentage = Math.Clamp(maxPercentage, 0m, 100m),
        GradePoints = Math.Max(0m, gradePoints),
        IsPassingGrade = isPassingGrade,
        PerformanceLabel = string.IsNullOrWhiteSpace(performanceLabel) ? null : performanceLabel.Trim(),
        DisplayOrder = displayOrder
    };
}

public sealed class ExamTypeConfig : AuditableEntity<Guid>, ITenantEntity
{
    private ExamTypeConfig() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ExamCategory Category { get; private set; }
    public decimal DefaultWeightagePercentage { get; private set; } = 100m;
    public decimal DefaultInternalMaxMarks { get; private set; } = 30m;
    public decimal DefaultExternalMaxMarks { get; private set; } = 70m;
    public decimal DefaultPracticalMaxMarks { get; private set; } = 0m;
    public decimal PassingPercentage { get; private set; } = 40m;
    public bool RequiresHallTicket { get; private set; } = true;
    public bool AllowsRevaluation { get; private set; } = true;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ExamTypeConfig Create(
        Guid tenantId,
        string code,
        string name,
        ExamCategory category,
        decimal defaultWeightagePercentage,
        decimal defaultInternalMaxMarks,
        decimal defaultExternalMaxMarks,
        decimal defaultPracticalMaxMarks,
        decimal passingPercentage,
        bool requiresHallTicket,
        bool allowsRevaluation,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Category = category,
        DefaultWeightagePercentage = Math.Clamp(defaultWeightagePercentage, 1m, 100m),
        DefaultInternalMaxMarks = Math.Max(0m, defaultInternalMaxMarks),
        DefaultExternalMaxMarks = Math.Max(0m, defaultExternalMaxMarks),
        DefaultPracticalMaxMarks = Math.Max(0m, defaultPracticalMaxMarks),
        PassingPercentage = Math.Clamp(passingPercentage, 1m, 100m),
        RequiresHallTicket = requiresHallTicket,
        AllowsRevaluation = allowsRevaluation,
        IsActive = isActive
    };
}

public sealed class ExamCycle : AuditableEntity<Guid>, ITenantEntity
{
    private ExamCycle() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid AcademicYearId { get; private set; }
    public Guid SemesterId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid ExamTypeConfigId { get; private set; }
    public Guid GradingSystemId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal MinimumAttendanceForHallTicket { get; private set; } = 75m;
    public DateOnly? RevaluationDeadline { get; private set; }
    public ExamCycleStatus Status { get; private set; } = ExamCycleStatus.Draft;
    public int CurrentResultVersion { get; private set; }
    public DateTimeOffset? ResultsPublishedAtUtc { get; private set; }
    public string? ResultsPublishedBy { get; private set; }
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ExamCycle Create(
        Guid tenantId,
        string code,
        string name,
        Guid academicYearId,
        Guid semesterId,
        Guid courseId,
        Guid? branchId,
        Guid examTypeConfigId,
        Guid gradingSystemId,
        DateOnly startDate,
        DateOnly endDate,
        decimal minimumAttendanceForHallTicket,
        DateOnly? revaluationDeadline,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        CourseId = courseId,
        BranchId = branchId,
        ExamTypeConfigId = examTypeConfigId,
        GradingSystemId = gradingSystemId,
        StartDate = startDate,
        EndDate = endDate,
        MinimumAttendanceForHallTicket = Math.Clamp(minimumAttendanceForHallTicket, 0m, 100m),
        RevaluationDeadline = revaluationDeadline,
        Status = ExamCycleStatus.Scheduled,
        CurrentResultVersion = 0,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public void SetStatus(ExamCycleStatus status) => Status = status;

    public int MarkPublished(string publishedBy, DateTimeOffset now)
    {
        CurrentResultVersion += 1;
        Status = ExamCycleStatus.Published;
        ResultsPublishedBy = publishedBy.Trim();
        ResultsPublishedAtUtc = now;
        return CurrentResultVersion;
    }

    public int IncrementResultVersion(string revisedBy, DateTimeOffset now)
    {
        CurrentResultVersion += 1;
        ResultsPublishedBy = revisedBy.Trim();
        ResultsPublishedAtUtc = now;
        return CurrentResultVersion;
    }
}

public sealed class ExamScheduleSlot : AuditableEntity<Guid>, ITenantEntity
{
    private ExamScheduleSlot() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public Guid SubjectId { get; private set; }
    public string SubjectCode { get; private set; } = string.Empty;
    public string SubjectName { get; private set; } = string.Empty;
    public bool IsPracticalExam { get; private set; }
    public DateOnly ExamDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public decimal InternalMaxMarks { get; private set; }
    public decimal ExternalMaxMarks { get; private set; }
    public decimal PracticalMaxMarks { get; private set; }
    public decimal TotalMaxMarks => InternalMaxMarks + ExternalMaxMarks + PracticalMaxMarks;
    public decimal PassingMarks { get; private set; }
    public Guid? QuestionPaperId { get; private set; }
    public string? Instructions { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ExamScheduleSlot Create(
        Guid tenantId,
        Guid examCycleId,
        Guid subjectId,
        string subjectCode,
        string subjectName,
        bool isPracticalExam,
        DateOnly examDate,
        TimeOnly startTime,
        TimeOnly endTime,
        decimal internalMaxMarks,
        decimal externalMaxMarks,
        decimal practicalMaxMarks,
        decimal passingMarks,
        Guid? questionPaperId,
        string? instructions) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        SubjectId = subjectId,
        SubjectCode = subjectCode.Trim().ToUpperInvariant(),
        SubjectName = subjectName.Trim(),
        IsPracticalExam = isPracticalExam,
        ExamDate = examDate,
        StartTime = startTime,
        EndTime = endTime,
        InternalMaxMarks = Math.Max(0m, internalMaxMarks),
        ExternalMaxMarks = Math.Max(0m, externalMaxMarks),
        PracticalMaxMarks = Math.Max(0m, practicalMaxMarks),
        PassingMarks = Math.Max(0m, passingMarks),
        QuestionPaperId = questionPaperId,
        Instructions = string.IsNullOrWhiteSpace(instructions) ? null : instructions.Trim()
    };

    public void LinkQuestionPaper(Guid? questionPaperId) => QuestionPaperId = questionPaperId;
}

public sealed class ExamHallAllocation : AuditableEntity<Guid>, ITenantEntity
{
    private ExamHallAllocation() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public Guid ExamScheduleSlotId { get; private set; }
    public Guid ClassroomId { get; private set; }
    public string RoomLabel { get; private set; } = string.Empty;
    public int AllocatedCapacity { get; private set; }
    public Guid? ChiefInvigilatorFacultyId { get; private set; }
    public Guid? AssistantInvigilatorFacultyId { get; private set; }
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ExamHallAllocation Create(
        Guid tenantId,
        Guid examCycleId,
        Guid examScheduleSlotId,
        Guid classroomId,
        string roomLabel,
        int allocatedCapacity,
        Guid? chiefInvigilatorFacultyId,
        Guid? assistantInvigilatorFacultyId,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        ExamScheduleSlotId = examScheduleSlotId,
        ClassroomId = classroomId,
        RoomLabel = roomLabel.Trim(),
        AllocatedCapacity = Math.Max(1, allocatedCapacity),
        ChiefInvigilatorFacultyId = chiefInvigilatorFacultyId,
        AssistantInvigilatorFacultyId = assistantInvigilatorFacultyId,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };
}

public sealed class ExamSeatAssignment : AuditableEntity<Guid>, ITenantEntity
{
    private ExamSeatAssignment() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public Guid ExamScheduleSlotId { get; private set; }
    public Guid HallAllocationId { get; private set; }
    public Guid StudentId { get; private set; }
    public string SeatNumber { get; private set; } = string.Empty;
    public int RowNumber { get; private set; }
    public int ColumnNumber { get; private set; }
    public bool IsAttendanceMarked { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ExamSeatAssignment Create(
        Guid tenantId,
        Guid examCycleId,
        Guid examScheduleSlotId,
        Guid hallAllocationId,
        Guid studentId,
        string seatNumber,
        int rowNumber,
        int columnNumber) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        ExamScheduleSlotId = examScheduleSlotId,
        HallAllocationId = hallAllocationId,
        StudentId = studentId,
        SeatNumber = seatNumber.Trim().ToUpperInvariant(),
        RowNumber = Math.Max(1, rowNumber),
        ColumnNumber = Math.Max(1, columnNumber)
    };
}

public sealed class ExamHallTicket : AuditableEntity<Guid>, ITenantEntity
{
    private ExamHallTicket() { }

    public Guid TenantId { get; private set; }
    public Guid ExamCycleId { get; private set; }
    public Guid StudentId { get; private set; }
    public string TicketNumber { get; private set; } = string.Empty;
    public decimal AttendancePercentageAtIssue { get; private set; }
    public bool IsEligible { get; private set; }
    public string? IneligibilityReason { get; private set; }
    public bool IsRevoked { get; private set; }
    public string VerificationHash { get; private set; } = string.Empty;
    public DateTimeOffset IssuedAtUtc { get; private set; }
    public string IssuedBy { get; private set; } = string.Empty;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ExamHallTicket Create(
        Guid tenantId,
        Guid examCycleId,
        Guid studentId,
        string ticketNumber,
        decimal attendancePercentageAtIssue,
        bool isEligible,
        string? ineligibilityReason,
        string verificationHash,
        string issuedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ExamCycleId = examCycleId,
        StudentId = studentId,
        TicketNumber = ticketNumber.Trim().ToUpperInvariant(),
        AttendancePercentageAtIssue = Math.Round(attendancePercentageAtIssue, 2),
        IsEligible = isEligible,
        IneligibilityReason = string.IsNullOrWhiteSpace(ineligibilityReason) ? null : ineligibilityReason.Trim(),
        VerificationHash = verificationHash,
        IssuedBy = issuedBy.Trim(),
        IssuedAtUtc = now
    };

    public void Revoke(string? reason)
    {
        IsRevoked = true;
        if (!string.IsNullOrWhiteSpace(reason))
        {
            IneligibilityReason = reason.Trim();
        }
    }

    public void Reissue(
        decimal attendancePercentageAtIssue,
        bool isEligible,
        string? ineligibilityReason,
        string verificationHash,
        string issuedBy,
        DateTimeOffset now)
    {
        AttendancePercentageAtIssue = Math.Round(attendancePercentageAtIssue, 2);
        IsEligible = isEligible;
        IneligibilityReason = isEligible
            ? null
            : string.IsNullOrWhiteSpace(ineligibilityReason) ? null : ineligibilityReason.Trim();
        IsRevoked = false;
        VerificationHash = verificationHash;
        IssuedBy = issuedBy.Trim();
        IssuedAtUtc = now;
    }
}
