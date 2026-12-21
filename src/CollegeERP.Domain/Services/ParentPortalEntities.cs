using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Services;

public sealed class ParentStudentLink : AuditableEntity<Guid>, ITenantEntity
{
    private ParentStudentLink() { }

    public Guid TenantId { get; private set; }
    public Guid ParentUserId { get; private set; }
    public string ParentEmail { get; private set; } = string.Empty;
    public string ParentName { get; private set; } = string.Empty;
    public Guid StudentId { get; private set; }
    public string Relationship { get; private set; } = "Parent";
    public bool CanViewAcademics { get; private set; } = true;
    public bool CanPayFees { get; private set; } = true;
    public bool CanRequestMeetings { get; private set; } = true;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ParentStudentLink Create(
        Guid tenantId,
        Guid parentUserId,
        string parentEmail,
        string parentName,
        Guid studentId,
        string relationship,
        bool canViewAcademics = true,
        bool canPayFees = true,
        bool canRequestMeetings = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ParentUserId = parentUserId,
        ParentEmail = parentEmail.Trim().ToLowerInvariant(),
        ParentName = parentName.Trim(),
        StudentId = studentId,
        Relationship = string.IsNullOrWhiteSpace(relationship) ? "Parent" : relationship.Trim(),
        CanViewAcademics = canViewAcademics,
        CanPayFees = canPayFees,
        CanRequestMeetings = canRequestMeetings,
        IsActive = true
    };

    public void UpdatePermissions(
        string relationship,
        bool canViewAcademics,
        bool canPayFees,
        bool canRequestMeetings,
        bool isActive)
    {
        Relationship = string.IsNullOrWhiteSpace(relationship) ? Relationship : relationship.Trim();
        CanViewAcademics = canViewAcademics;
        CanPayFees = canPayFees;
        CanRequestMeetings = canRequestMeetings;
        IsActive = isActive;
    }
}

public sealed class ParentFacultyMessage : AuditableEntity<Guid>, ITenantEntity
{
    private ParentFacultyMessage() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid ParentUserId { get; private set; }
    public string ParentName { get; private set; } = string.Empty;
    public Guid? FacultyId { get; private set; }
    public string FacultyName { get; private set; } = string.Empty;
    public string Subject { get; private set; } = string.Empty;
    public string MessageBody { get; private set; } = string.Empty;
    public string? FacultyReply { get; private set; }
    public string? RepliedBy { get; private set; }
    public DateTimeOffset? RepliedAtUtc { get; private set; }
    public ParentCommunicationStatus Status { get; private set; } = ParentCommunicationStatus.Open;
    public DateTimeOffset SentAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ParentFacultyMessage Create(
        Guid tenantId,
        Guid studentId,
        Guid parentUserId,
        string parentName,
        Guid? facultyId,
        string facultyName,
        string subject,
        string messageBody,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        ParentUserId = parentUserId,
        ParentName = parentName.Trim(),
        FacultyId = facultyId,
        FacultyName = string.IsNullOrWhiteSpace(facultyName) ? "Class Advisor" : facultyName.Trim(),
        Subject = subject.Trim(),
        MessageBody = messageBody.Trim(),
        Status = ParentCommunicationStatus.Open,
        SentAtUtc = now
    };

    public void Reply(string replyBody, string actor, bool markResolved, DateTimeOffset now)
    {
        FacultyReply = replyBody.Trim();
        RepliedBy = actor.Trim();
        RepliedAtUtc = now;
        Status = markResolved ? ParentCommunicationStatus.Resolved : ParentCommunicationStatus.Replied;
    }
}

public sealed class ParentMeetingRequest : AuditableEntity<Guid>, ITenantEntity
{
    private ParentMeetingRequest() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid ParentUserId { get; private set; }
    public string ParentName { get; private set; } = string.Empty;
    public Guid? FacultyId { get; private set; }
    public string FacultyName { get; private set; } = string.Empty;
    public string Topic { get; private set; } = string.Empty;
    public string? Notes { get; private set; }
    public DateTimeOffset PreferredDateTimeUtc { get; private set; }
    public DateTimeOffset? ConfirmedDateTimeUtc { get; private set; }
    public string MeetingMode { get; private set; } = "In-Person";
    public string? MeetingLocationOrLink { get; private set; }
    public ParentMeetingStatus Status { get; private set; } = ParentMeetingStatus.Requested;
    public string? ResponseNotes { get; private set; }
    public string? RespondedBy { get; private set; }
    public DateTimeOffset? RespondedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ParentMeetingRequest Create(
        Guid tenantId,
        Guid studentId,
        Guid parentUserId,
        string parentName,
        Guid? facultyId,
        string facultyName,
        string topic,
        string? notes,
        DateTimeOffset preferredDateTimeUtc,
        string meetingMode) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        ParentUserId = parentUserId,
        ParentName = parentName.Trim(),
        FacultyId = facultyId,
        FacultyName = string.IsNullOrWhiteSpace(facultyName) ? "Academic Mentor" : facultyName.Trim(),
        Topic = topic.Trim(),
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
        PreferredDateTimeUtc = preferredDateTimeUtc,
        MeetingMode = string.IsNullOrWhiteSpace(meetingMode) ? "In-Person" : meetingMode.Trim(),
        Status = ParentMeetingStatus.Requested
    };

    public void Respond(
        ParentMeetingStatus status,
        DateTimeOffset? confirmedDateTimeUtc,
        string? meetingLocationOrLink,
        string? responseNotes,
        string actor,
        DateTimeOffset now)
    {
        Status = status;
        ConfirmedDateTimeUtc = confirmedDateTimeUtc ?? ConfirmedDateTimeUtc ?? PreferredDateTimeUtc;
        if (!string.IsNullOrWhiteSpace(meetingLocationOrLink))
        {
            MeetingLocationOrLink = meetingLocationOrLink.Trim();
        }
        ResponseNotes = string.IsNullOrWhiteSpace(responseNotes) ? null : responseNotes.Trim();
        RespondedBy = actor.Trim();
        RespondedAtUtc = now;
    }
}
