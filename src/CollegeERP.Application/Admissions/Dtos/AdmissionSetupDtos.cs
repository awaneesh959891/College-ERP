using CollegeERP.Domain.Admissions;

namespace CollegeERP.Application.Admissions.Dtos;

public sealed record AdmissionWorkflowStageConfigDto(
    int Order,
    AdmissionStage Stage,
    string Label,
    bool IsRequired,
    string? ResponsibleRole);

public sealed record AdmissionFormFieldSpecDto(
    string Key,
    string Label,
    string FieldType,
    bool Required,
    string? Placeholder,
    IReadOnlyList<string>? Options);

public sealed record AdmissionRequiredDocumentSpecDto(
    string Code,
    string Name,
    bool Required,
    string AcceptedTypes,
    int MaxSizeMb);

public sealed record AdmissionCycleDto(
    Guid Id,
    Guid AcademicYearId,
    string AcademicYearName,
    string Code,
    string Title,
    string AnnouncementSummary,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal ApplicationFeeAmount,
    decimal AdmissionFeeAmount,
    string CurrencyCode,
    decimal DefaultMinimumPercentage,
    bool RequiresEntranceExam,
    bool RequiresCounseling,
    IReadOnlyList<AdmissionWorkflowStageConfigDto> WorkflowStages,
    string StudentIdPrefix,
    int StudentIdSequence,
    bool IsPublished,
    bool IsActive,
    int ApplicationCount,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertAdmissionCycleRequest(
    Guid? CollegeId,
    Guid AcademicYearId,
    string Code,
    string Title,
    string AnnouncementSummary,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal ApplicationFeeAmount,
    decimal AdmissionFeeAmount,
    string CurrencyCode,
    decimal DefaultMinimumPercentage,
    bool RequiresEntranceExam,
    bool RequiresCounseling,
    IReadOnlyList<AdmissionWorkflowStageConfigDto>? WorkflowStages,
    string StudentIdPrefix,
    bool IsPublished,
    bool IsActive = true);

public sealed record AdmissionFormConfigDto(
    Guid Id,
    Guid AdmissionCycleId,
    string AdmissionCycleTitle,
    string Name,
    IReadOnlyList<AdmissionFormFieldSpecDto> Fields,
    IReadOnlyList<AdmissionRequiredDocumentSpecDto> RequiredDocuments,
    string? Instructions,
    int Version,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertAdmissionFormConfigRequest(
    Guid? CollegeId,
    Guid AdmissionCycleId,
    string Name,
    IReadOnlyList<AdmissionFormFieldSpecDto> Fields,
    IReadOnlyList<AdmissionRequiredDocumentSpecDto> RequiredDocuments,
    string? Instructions,
    bool IsActive = true);

public sealed record AdmissionQuotaRuleDto(
    Guid Id,
    Guid AdmissionCycleId,
    string AdmissionCycleTitle,
    Guid CourseId,
    string CourseName,
    Guid? BranchId,
    string? BranchName,
    ReservationCategory Category,
    int TotalSeats,
    int OccupiedSeats,
    decimal ReservedPercentage,
    decimal MinimumQualificationPercentage,
    decimal MinimumEntranceScore,
    int? MaxAgeYears,
    bool IsActive);

public sealed record UpsertAdmissionQuotaRuleRequest(
    Guid? CollegeId,
    Guid AdmissionCycleId,
    Guid CourseId,
    Guid? BranchId,
    ReservationCategory Category,
    int TotalSeats,
    decimal ReservedPercentage,
    decimal MinimumQualificationPercentage,
    decimal MinimumEntranceScore,
    int? MaxAgeYears,
    bool IsActive = true);

public sealed record EntranceExamDto(
    Guid Id,
    Guid AdmissionCycleId,
    string AdmissionCycleTitle,
    Guid? CourseId,
    string? CourseName,
    string Code,
    string Title,
    DateOnly ExamDate,
    string StartTime,
    int DurationMinutes,
    string Venue,
    decimal MaxMarks,
    decimal PassingMarks,
    decimal WeightagePercentage,
    EntranceExamStatus Status,
    string? Instructions,
    int CandidateScoreCount);

public sealed record UpsertEntranceExamRequest(
    Guid? CollegeId,
    Guid AdmissionCycleId,
    Guid? CourseId,
    string Code,
    string Title,
    DateOnly ExamDate,
    string StartTime,
    int DurationMinutes,
    string Venue,
    decimal MaxMarks,
    decimal PassingMarks,
    decimal WeightagePercentage,
    EntranceExamStatus Status,
    string? Instructions);

public sealed record EntranceExamScoreDto(
    Guid Id,
    Guid EntranceExamId,
    Guid ApplicationId,
    string ApplicationNumber,
    string ApplicantName,
    string HallTicketNumber,
    decimal MarksObtained,
    decimal Percentage,
    bool IsPresent,
    bool IsQualified,
    string? Remarks,
    DateTimeOffset RecordedAtUtc);

public sealed record RecordEntranceExamScoreRequest(
    Guid? CollegeId,
    Guid ApplicationId,
    string HallTicketNumber,
    decimal MarksObtained,
    bool IsPresent,
    string? Remarks);

public sealed record CounselingSessionDto(
    Guid Id,
    Guid AdmissionCycleId,
    string AdmissionCycleTitle,
    string Title,
    DateOnly SessionDate,
    string StartTime,
    string EndTime,
    string VenueOrMeetingLink,
    string CounselorName,
    int MaxSlots,
    int BookedSlots,
    CounselingSessionStatus Status,
    string? Notes);

public sealed record UpsertCounselingSessionRequest(
    Guid? CollegeId,
    Guid AdmissionCycleId,
    string Title,
    DateOnly SessionDate,
    string StartTime,
    string EndTime,
    string VenueOrMeetingLink,
    string CounselorName,
    int MaxSlots,
    CounselingSessionStatus Status,
    string? Notes);

public sealed record CounselingAppointmentDto(
    Guid Id,
    Guid CounselingSessionId,
    string SessionTitle,
    Guid ApplicationId,
    string ApplicationNumber,
    string ApplicantName,
    int SlotNumber,
    bool Attended,
    string? CounselorNotes,
    DateTimeOffset ScheduledAtUtc);

public sealed record ScheduleCounselingAppointmentRequest(
    Guid? CollegeId,
    Guid ApplicationId,
    string? CounselorNotes);

public sealed record MarkCounselingAttendanceRequest(
    Guid? CollegeId,
    bool Attended,
    string? CounselorNotes);
