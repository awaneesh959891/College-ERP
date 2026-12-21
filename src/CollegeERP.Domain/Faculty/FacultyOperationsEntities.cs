using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Faculty;

public sealed class FacultyAttendanceRecord : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyAttendanceRecord() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public DateOnly AttendanceDate { get; private set; }
    public FacultyAttendanceStatus Status { get; private set; }
    public TimeOnly? CheckInTime { get; private set; }
    public TimeOnly? CheckOutTime { get; private set; }
    public decimal HoursWorked { get; private set; }
    public string? Remarks { get; private set; }
    public string MarkedBy { get; private set; } = string.Empty;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyAttendanceRecord Create(
        Guid tenantId,
        Guid facultyMemberId,
        DateOnly attendanceDate,
        FacultyAttendanceStatus status,
        TimeOnly? checkInTime,
        TimeOnly? checkOutTime,
        decimal hoursWorked,
        string? remarks,
        string markedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        AttendanceDate = attendanceDate,
        Status = status,
        CheckInTime = checkInTime,
        CheckOutTime = checkOutTime,
        HoursWorked = Math.Max(0m, hoursWorked),
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(),
        MarkedBy = markedBy.Trim()
    };

    public void Update(
        FacultyAttendanceStatus status,
        TimeOnly? checkInTime,
        TimeOnly? checkOutTime,
        decimal hoursWorked,
        string? remarks,
        string markedBy)
    {
        Status = status;
        CheckInTime = checkInTime;
        CheckOutTime = checkOutTime;
        HoursWorked = Math.Max(0m, hoursWorked);
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        MarkedBy = markedBy.Trim();
    }
}

public sealed class FacultyLeaveRequest : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyLeaveRequest() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public string RequestNumber { get; private set; } = string.Empty;
    public FacultyLeaveType LeaveType { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDate { get; private set; }
    public decimal TotalDays { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public LeaveRequestStatus Status { get; private set; } = LeaveRequestStatus.Pending;
    public string? ReviewerComments { get; private set; }
    public string? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyLeaveRequest Create(
        Guid tenantId,
        Guid facultyMemberId,
        string requestNumber,
        FacultyLeaveType leaveType,
        DateOnly startDate,
        DateOnly endDate,
        string reason) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        RequestNumber = requestNumber.Trim().ToUpperInvariant(),
        LeaveType = leaveType,
        StartDate = startDate,
        EndDate = endDate,
        TotalDays = Math.Max(1m, endDate.DayNumber - startDate.DayNumber + 1),
        Reason = reason.Trim(),
        Status = LeaveRequestStatus.Pending
    };

    public void Approve(string? comments, string reviewedBy, DateTimeOffset now)
    {
        if (Status != LeaveRequestStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot approve leave request in '{Status}' status.");
        }

        Status = LeaveRequestStatus.Approved;
        ReviewerComments = string.IsNullOrWhiteSpace(comments) ? null : comments.Trim();
        ReviewedBy = reviewedBy.Trim();
        ReviewedAtUtc = now;
    }

    public void Reject(string? comments, string reviewedBy, DateTimeOffset now)
    {
        if (Status != LeaveRequestStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot reject leave request in '{Status}' status.");
        }

        Status = LeaveRequestStatus.Rejected;
        ReviewerComments = string.IsNullOrWhiteSpace(comments) ? "Rejected" : comments.Trim();
        ReviewedBy = reviewedBy.Trim();
        ReviewedAtUtc = now;
    }

    public void Cancel(DateTimeOffset now)
    {
        if (Status != LeaveRequestStatus.Pending)
        {
            throw new InvalidOperationException($"Cannot cancel leave request in '{Status}' status.");
        }

        Status = LeaveRequestStatus.Cancelled;
        ReviewedAtUtc = now;
    }
}

public sealed class FacultySubstitution : AuditableEntity<Guid>, ITenantEntity
{
    private FacultySubstitution() { }

    public Guid TenantId { get; private set; }
    public Guid OriginalFacultyId { get; private set; }
    public Guid SubstituteFacultyId { get; private set; }
    public Guid? LeaveRequestId { get; private set; }
    public Guid? SubjectId { get; private set; }
    public Guid? SectionId { get; private set; }
    public string SubjectName { get; private set; } = string.Empty;
    public DateOnly SubstitutionDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string? RoomLabel { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public SubstitutionStatus Status { get; private set; } = SubstitutionStatus.Assigned;
    public string? SubstituteNotes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultySubstitution Create(
        Guid tenantId,
        Guid originalFacultyId,
        Guid substituteFacultyId,
        Guid? leaveRequestId,
        Guid? subjectId,
        Guid? sectionId,
        string subjectName,
        DateOnly substitutionDate,
        TimeOnly startTime,
        TimeOnly endTime,
        string? roomLabel,
        string reason) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        OriginalFacultyId = originalFacultyId,
        SubstituteFacultyId = substituteFacultyId,
        LeaveRequestId = leaveRequestId,
        SubjectId = subjectId,
        SectionId = sectionId,
        SubjectName = subjectName.Trim(),
        SubstitutionDate = substitutionDate,
        StartTime = startTime,
        EndTime = endTime,
        RoomLabel = string.IsNullOrWhiteSpace(roomLabel) ? null : roomLabel.Trim(),
        Reason = reason.Trim(),
        Status = SubstitutionStatus.Assigned
    };

    public void Respond(SubstitutionStatus status, string? notes)
    {
        Status = status;
        SubstituteNotes = string.IsNullOrWhiteSpace(notes) ? SubstituteNotes : notes.Trim();
    }
}

public sealed class FacultyAnnouncement : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyAnnouncement() { }

    public Guid TenantId { get; private set; }
    public Guid? DepartmentId { get; private set; }
    public Guid? TargetFacultyMemberId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string MessageBody { get; private set; } = string.Empty;
    public string Category { get; private set; } = "General";
    public string Priority { get; private set; } = "Normal";
    public string PublishedBy { get; private set; } = string.Empty;
    public DateTimeOffset PublishedAtUtc { get; private set; }
    public bool IsPinned { get; private set; }
    public bool IsRead { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyAnnouncement Create(
        Guid tenantId,
        Guid? departmentId,
        Guid? targetFacultyMemberId,
        string title,
        string messageBody,
        string category,
        string priority,
        string publishedBy,
        bool isPinned,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        DepartmentId = departmentId,
        TargetFacultyMemberId = targetFacultyMemberId,
        Title = title.Trim(),
        MessageBody = messageBody.Trim(),
        Category = string.IsNullOrWhiteSpace(category) ? "General" : category.Trim(),
        Priority = string.IsNullOrWhiteSpace(priority) ? "Normal" : priority.Trim(),
        PublishedBy = publishedBy.Trim(),
        PublishedAtUtc = now,
        IsPinned = isPinned,
        IsRead = false
    };

    public void MarkRead() => IsRead = true;
}

public sealed class FacultyPerformanceRecord : AuditableEntity<Guid>, ITenantEntity
{
    private FacultyPerformanceRecord() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public Guid? AcademicYearId { get; private set; }
    public PerformanceRecordType RecordType { get; private set; }
    public string ReviewPeriodLabel { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string Summary { get; private set; } = string.Empty;
    public decimal? Score { get; private set; }
    public decimal? MaxScore { get; private set; }
    public string? RatingLabel { get; private set; }
    public PerformanceReviewStatus Status { get; private set; } = PerformanceReviewStatus.Submitted;
    public string ReviewedBy { get; private set; } = string.Empty;
    public DateOnly RecordedDate { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FacultyPerformanceRecord Create(
        Guid tenantId,
        Guid facultyMemberId,
        Guid? academicYearId,
        PerformanceRecordType recordType,
        string reviewPeriodLabel,
        string title,
        string summary,
        decimal? score,
        decimal? maxScore,
        string? ratingLabel,
        PerformanceReviewStatus status,
        string reviewedBy,
        DateOnly recordedDate) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        AcademicYearId = academicYearId,
        RecordType = recordType,
        ReviewPeriodLabel = reviewPeriodLabel.Trim(),
        Title = title.Trim(),
        Summary = summary.Trim(),
        Score = score,
        MaxScore = maxScore,
        RatingLabel = string.IsNullOrWhiteSpace(ratingLabel) ? null : ratingLabel.Trim(),
        Status = status,
        ReviewedBy = reviewedBy.Trim(),
        RecordedDate = recordedDate
    };
}

public sealed class ClassAttendanceSession : AuditableEntity<Guid>, ITenantEntity
{
    private ClassAttendanceSession() { }

    public Guid TenantId { get; private set; }
    public Guid FacultyMemberId { get; private set; }
    public Guid AcademicYearId { get; private set; }
    public Guid SemesterId { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid? SectionId { get; private set; }
    public DateOnly SessionDate { get; private set; }
    public TimeOnly StartTime { get; private set; }
    public TimeOnly EndTime { get; private set; }
    public string TopicCovered { get; private set; } = string.Empty;
    public int PresentCount { get; private set; }
    public int AbsentCount { get; private set; }
    public int LateCount { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ClassAttendanceSession Create(
        Guid tenantId,
        Guid facultyMemberId,
        Guid academicYearId,
        Guid semesterId,
        Guid subjectId,
        Guid? sectionId,
        DateOnly sessionDate,
        TimeOnly startTime,
        TimeOnly endTime,
        string topicCovered,
        int presentCount,
        int absentCount,
        int lateCount) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FacultyMemberId = facultyMemberId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        SubjectId = subjectId,
        SectionId = sectionId,
        SessionDate = sessionDate,
        StartTime = startTime,
        EndTime = endTime,
        TopicCovered = string.IsNullOrWhiteSpace(topicCovered) ? "Class Session" : topicCovered.Trim(),
        PresentCount = presentCount,
        AbsentCount = absentCount,
        LateCount = lateCount
    };
}

public sealed class ClassAttendanceEntry : AuditableEntity<Guid>, ITenantEntity
{
    private ClassAttendanceEntry() { }

    public Guid TenantId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid? CourseRegistrationId { get; private set; }
    public StudentSessionAttendanceStatus Status { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ClassAttendanceEntry Create(
        Guid tenantId,
        Guid sessionId,
        Guid studentId,
        Guid? courseRegistrationId,
        StudentSessionAttendanceStatus status,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        SessionId = sessionId,
        StudentId = studentId,
        CourseRegistrationId = courseRegistrationId,
        Status = status,
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };
}
