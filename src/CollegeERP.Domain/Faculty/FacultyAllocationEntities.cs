using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Faculty;

public sealed class FacultySubjectAllocation : AuditableEntity<Guid>, ITenantEntity
{
    private FacultySubjectAllocation() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid? SectionId { get; private set; }
    public decimal WeeklyHours { get; private set; } = 4m;
    public bool IsPrimaryInstructor { get; private set; } = true;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultySubjectAllocation Create(
        Guid tenantId,
        Guid facultyMemberId,
        Guid academicYearId,
        Guid? semesterId,
        Guid courseId,
        Guid? branchId,
        Guid subjectId,
        Guid? sectionId,
        decimal weeklyHours,
        bool isPrimaryInstructor) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        CourseId = courseId,
        BranchId = branchId,
        SubjectId = subjectId,
        SectionId = sectionId,
        WeeklyHours = Math.Clamp(weeklyHours, 0.5m, 40m),
        IsPrimaryInstructor = isPrimaryInstructor,
        IsActive = true
    };

    public void SetActive(bool isActive) => IsActive = isActive;
}

public sealed class FacultyClassAllocation : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyClassAllocation() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public Guid SectionId { get; private set; }
    public string RoleLabel { get; private set; } = "Class Advisor";
    public bool IsClassAdvisor { get; private set; } = true;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyClassAllocation Create(
        Guid tenantId,
        Guid facultyMemberId,
        Guid academicYearId,
        Guid? semesterId,
        Guid sectionId,
        string roleLabel,
        bool isClassAdvisor) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        SectionId = sectionId,
        RoleLabel = string.IsNullOrWhiteSpace(roleLabel) ? "Class Advisor" : roleLabel.Trim(),
        IsClassAdvisor = isClassAdvisor,
        IsActive = true
    };
}

public sealed class FacultyTimetableSlot : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyTimetableSlot() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public Guid CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? SectionId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public string SubjectName { get; private set; } = string.Empty;
    public string? RoomLabel { get; private set; }
    public DayOfWeek DayOfWeek { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string SessionType { get; private set; } = "Lecture";

    public decimal DurationHours =>
        Math.Max(0.5m, Math.Round((decimal)(EndTime - StartTime).TotalMinutes / 60m, 2));

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyTimetableSlot Create(
        Guid tenantId,
        Guid facultyMemberId,
        Guid courseId,
        Guid? branchId,
        Guid? sectionId,
        Guid? semesterId,
        Guid? subjectId,
        string subjectName,
        string? roomLabel,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime,
        string sessionType) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        CourseId = courseId,
        BranchId = branchId,
        SectionId = sectionId,
        SemesterId = semesterId,
        SubjectId = subjectId,
        SubjectName = subjectName.Trim(),
        RoomLabel = string.IsNullOrWhiteSpace(roomLabel) ? null : roomLabel.Trim(),
        DayOfWeek = dayOfWeek,
        StartTime = startTime,
        EndTime = endTime,
        SessionType = string.IsNullOrWhiteSpace(sessionType) ? "Lecture" : sessionType.Trim()
    };
}

public sealed class FacultyExamResponsibility : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyExamResponsibility() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public Guid? CourseId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public string ExamName { get; private set; } = string.Empty;
    public string SubjectName { get; private set; } = string.Empty;
    public ExamDutyRole DutyRole { get; private set; }
    public DateOnly ExamDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string? HallOrRoom { get; private set; }
    public string? Notes { get; private set; }
    public bool IsCompleted { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyExamResponsibility Create(
        Guid tenantId,
        Guid facultyMemberId,
        Guid? courseId,
        Guid? semesterId,
        Guid? subjectId,
        string examName,
        string subjectName,
        ExamDutyRole dutyRole,
        DateOnly examDate,
        TimeOnly startTime,
        TimeOnly endTime,
        string? hallOrRoom,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        CourseId = courseId,
        SemesterId = semesterId,
        SubjectId = subjectId,
        ExamName = examName.Trim(),
        SubjectName = subjectName.Trim(),
        DutyRole = dutyRole,
        ExamDate = examDate,
        StartTime = startTime,
        EndTime = endTime,
        HallOrRoom = string.IsNullOrWhiteSpace(hallOrRoom) ? null : hallOrRoom.Trim(),
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
        IsCompleted = false
    };

    public void MarkCompleted(bool completed = true) => IsCompleted = completed;
}
