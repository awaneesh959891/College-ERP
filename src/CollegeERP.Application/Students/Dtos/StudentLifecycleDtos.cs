using CollegeERP.Domain.Students;

namespace CollegeERP.Application.Students.Dtos;

public sealed record StudentSemesterRegistrationDto(
    Guid Id,
    Guid StudentId,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid SemesterId,
    string SemesterName,
    Guid? SectionId,
    string? SectionName,
    int YearOfStudy,
    RegistrationStatus Status,
    decimal TotalCredits,
    decimal? SemesterGpa,
    decimal? AttendancePercentage,
    DateTimeOffset RegisteredAtUtc,
    string? Remarks);

public sealed record CreateSemesterRegistrationRequest(
    Guid? CollegeId,
    Guid AcademicYearId,
    Guid SemesterId,
    Guid? SectionId,
    int YearOfStudy,
    string? Remarks);

public sealed record UpdateRegistrationStatusRequest(
    Guid? CollegeId,
    RegistrationStatus Status,
    decimal? SemesterGpa,
    decimal? AttendancePercentage,
    string? Remarks);

public sealed record StudentCourseRegistrationDto(
    Guid Id,
    Guid StudentId,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid SemesterId,
    string SemesterName,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    Guid? SectionId,
    string? SectionName,
    decimal Credits,
    RegistrationStatus Status,
    bool IsRepeatAttempt,
    decimal? AttendancePercentage,
    decimal? InternalMarks,
    decimal? ExternalMarks,
    decimal? TotalMarks,
    string? LetterGrade,
    decimal? GradePoints,
    DateTimeOffset RegisteredAtUtc);

public sealed record CreateCourseRegistrationRequest(
    Guid? CollegeId,
    Guid AcademicYearId,
    Guid SemesterId,
    Guid SubjectId,
    Guid? SectionId,
    bool IsRepeatAttempt);

public sealed record UpdateCourseAcademicsRequest(
    Guid? CollegeId,
    RegistrationStatus Status,
    decimal? AttendancePercentage,
    decimal? InternalMarks,
    decimal? ExternalMarks,
    string? LetterGrade,
    decimal? GradePoints);

public sealed record StudentLifecycleEventDto(
    Guid Id,
    Guid StudentId,
    LifecycleActionType ActionType,
    string Title,
    string Details,
    string? PreviousState,
    string? NewState,
    string PerformedBy,
    DateTimeOffset OccurredAtUtc);

public sealed record PromoteStudentRequest(
    Guid? CollegeId,
    Guid TargetAcademicYearId,
    Guid? TargetSemesterId,
    Guid? TargetSectionId,
    int TargetYearOfStudy,
    string? Remarks);

public sealed record BatchPromoteStudentsRequest(
    Guid? CollegeId,
    IReadOnlyList<Guid> StudentIds,
    Guid TargetAcademicYearId,
    Guid? TargetSemesterId,
    Guid? TargetSectionId,
    int TargetYearOfStudy,
    string? Remarks);

public sealed record BatchPromoteResultDto(
    int PromotedCount,
    int SkippedCount,
    IReadOnlyList<string> Messages);

public sealed record TransferBranchRequest(
    Guid? CollegeId,
    Guid NewDepartmentId,
    Guid NewCourseId,
    Guid? NewBranchId,
    Guid? NewSectionId,
    string Reason);

public sealed record TransferCollegeRequest(
    Guid? CollegeId,
    string DestinationCollegeName,
    DateOnly TransferDate,
    string Reason);

public sealed record SuspendStudentRequest(
    Guid? CollegeId,
    string Reason,
    DateTimeOffset? SuspendedUntilUtc);

public sealed record ReinstateStudentRequest(
    Guid? CollegeId,
    string Remarks);

public sealed record WithdrawStudentRequest(
    Guid? CollegeId,
    DateOnly WithdrawalDate,
    string Reason);

public sealed record ConvertToAlumniRequest(
    Guid? CollegeId,
    DateOnly GraduationDate,
    string? AlumniEmail,
    string? CurrentEmployer,
    string Remarks);

public sealed record DisciplinaryFilterRequest(
    Guid? CollegeId = null,
    Guid? StudentId = null,
    DisciplinaryStatus? Status = null,
    DisciplinarySeverity? Severity = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record StudentDisciplinaryRecordDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string IncidentCode,
    string Title,
    string Description,
    DateOnly IncidentDate,
    DisciplinarySeverity Severity,
    DisciplinaryStatus Status,
    string? ActionTaken,
    string ReportedBy,
    string? ResolvedBy,
    DateTimeOffset? ResolvedAtUtc);

public sealed record CreateDisciplinaryRecordRequest(
    Guid? CollegeId,
    string Title,
    string Description,
    DateOnly IncidentDate,
    DisciplinarySeverity Severity,
    string? ActionTaken);

public sealed record UpdateDisciplinaryRecordRequest(
    Guid? CollegeId,
    DisciplinaryStatus Status,
    string? ActionTaken);

public sealed record StudentRequestFilterRequest(
    Guid? CollegeId = null,
    Guid? StudentId = null,
    StudentRequestStatus? Status = null,
    StudentRequestCategory? Category = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record StudentRequestDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string RequestNumber,
    StudentRequestCategory Category,
    StudentRequestPriority Priority,
    string Subject,
    string Description,
    StudentRequestStatus Status,
    string? ResolutionNotes,
    string? AssignedTo,
    DateTimeOffset SubmittedAtUtc,
    DateTimeOffset? ResolvedAtUtc);

public sealed record CreateStudentRequestCommand(
    Guid? CollegeId,
    StudentRequestCategory Category,
    StudentRequestPriority Priority,
    string Subject,
    string Description);

public sealed record UpdateStudentRequestStatusCommand(
    Guid? CollegeId,
    StudentRequestStatus Status,
    string? ResolutionNotes,
    string? AssignedTo);

public sealed record CertificateFilterRequest(
    Guid? CollegeId = null,
    Guid? StudentId = null,
    CertificateType? CertificateType = null,
    CertificateStatus? Status = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record StudentCertificateDto(
    Guid Id,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string CertificateNumber,
    CertificateType CertificateType,
    string Title,
    string Purpose,
    string RenderedBody,
    string VerificationCode,
    CertificateStatus Status,
    DateOnly IssuedDate,
    string IssuedBy,
    string? RevocationReason,
    DateTimeOffset? RevokedAtUtc);

public sealed record IssueStudentCertificateRequest(
    Guid? CollegeId,
    CertificateType CertificateType,
    string Title,
    string Purpose,
    Guid? DocumentTemplateId,
    string? CustomBody);

public sealed record RevokeCertificateRequest(
    Guid? CollegeId,
    string Reason);

public sealed record StudentCommunicationDto(
    Guid Id,
    Guid StudentId,
    CommunicationChannel Channel,
    string Subject,
    string MessageBody,
    string RecipientAddress,
    string SentBy,
    DateTimeOffset SentAtUtc,
    bool IsRead,
    DateTimeOffset? ReadAtUtc);

public sealed record SendStudentCommunicationRequest(
    Guid? CollegeId,
    CommunicationChannel Channel,
    string Subject,
    string MessageBody);
