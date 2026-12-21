using CollegeERP.Domain.Exams;

namespace CollegeERP.Application.Exams.Dtos;

public sealed record GradingBandDto(
    Guid Id,
    string LetterGrade,
    decimal MinPercentage,
    decimal MaxPercentage,
    decimal GradePoints,
    bool IsPassingGrade,
    string? PerformanceLabel,
    int DisplayOrder);

public sealed record GradingSystemDto(
    Guid Id,
    string Code,
    string Name,
    decimal ScaleMaxPoints,
    decimal PassingPercentage,
    decimal PassingGradePoints,
    bool IsDefault,
    bool IsActive,
    string? Description,
    IReadOnlyList<GradingBandDto> Bands);

public sealed record UpsertGradingBandInput(
    string LetterGrade,
    decimal MinPercentage,
    decimal MaxPercentage,
    decimal GradePoints,
    bool IsPassingGrade,
    string? PerformanceLabel,
    int DisplayOrder);

public sealed record UpsertGradingSystemRequest(
    Guid? CollegeId,
    Guid? Id,
    string Code,
    string Name,
    decimal ScaleMaxPoints,
    decimal PassingPercentage,
    decimal PassingGradePoints,
    bool IsDefault,
    string? Description,
    IReadOnlyList<UpsertGradingBandInput> Bands,
    bool IsActive = true);

public sealed record ExamTypeConfigDto(
    Guid Id,
    string Code,
    string Name,
    ExamCategory Category,
    decimal DefaultWeightagePercentage,
    decimal DefaultInternalMaxMarks,
    decimal DefaultExternalMaxMarks,
    decimal DefaultPracticalMaxMarks,
    decimal PassingPercentage,
    bool RequiresHallTicket,
    bool AllowsRevaluation,
    bool IsActive);

public sealed record UpsertExamTypeRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    ExamCategory Category,
    decimal DefaultWeightagePercentage,
    decimal DefaultInternalMaxMarks,
    decimal DefaultExternalMaxMarks,
    decimal DefaultPracticalMaxMarks,
    decimal PassingPercentage,
    bool RequiresHallTicket,
    bool AllowsRevaluation,
    bool IsActive = true);

public sealed record ExamCycleFilterRequest(
    Guid? CollegeId = null,
    Guid? AcademicYearId = null,
    Guid? SemesterId = null,
    Guid? CourseId = null,
    ExamCycleStatus? Status = null,
    string? SearchTerm = null,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record ExamCycleListItemDto(
    Guid Id,
    Guid TenantId,
    string Code,
    string Name,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid SemesterId,
    string SemesterName,
    Guid CourseId,
    string CourseName,
    Guid? BranchId,
    string? BranchName,
    Guid ExamTypeConfigId,
    string ExamTypeName,
    ExamCategory ExamCategory,
    Guid GradingSystemId,
    string GradingSystemName,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal MinimumAttendanceForHallTicket,
    DateOnly? RevaluationDeadline,
    ExamCycleStatus Status,
    int CurrentResultVersion,
    int SlotCount,
    int HallTicketsCount,
    DateTimeOffset? ResultsPublishedAtUtc,
    string? ResultsPublishedBy);

public sealed record ExamScheduleSlotDto(
    Guid Id,
    Guid ExamCycleId,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    bool IsPracticalExam,
    DateOnly ExamDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal InternalMaxMarks,
    decimal ExternalMaxMarks,
    decimal PracticalMaxMarks,
    decimal TotalMaxMarks,
    decimal PassingMarks,
    Guid? QuestionPaperId,
    string? QuestionPaperCode,
    string? Instructions);

public sealed record ExamHallAllocationDto(
    Guid Id,
    Guid ExamCycleId,
    Guid ExamScheduleSlotId,
    string SubjectName,
    DateOnly ExamDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    Guid ClassroomId,
    string RoomLabel,
    int AllocatedCapacity,
    int AssignedSeatsCount,
    Guid? ChiefInvigilatorFacultyId,
    string? ChiefInvigilatorName,
    Guid? AssistantInvigilatorFacultyId,
    string? AssistantInvigilatorName,
    string? Notes);

public sealed record ExamSeatAssignmentDto(
    Guid Id,
    Guid ExamScheduleSlotId,
    string SubjectName,
    Guid HallAllocationId,
    string RoomLabel,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string? RollNumber,
    string SeatNumber,
    int RowNumber,
    int ColumnNumber);

public sealed record ExamHallTicketDto(
    Guid Id,
    Guid ExamCycleId,
    string ExamCycleName,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string CourseName,
    string SemesterName,
    string TicketNumber,
    decimal AttendancePercentageAtIssue,
    bool IsEligible,
    string? IneligibilityReason,
    string VerificationHash,
    DateTimeOffset IssuedAtUtc,
    IReadOnlyList<ExamScheduleSlotDto> ScheduleSlots,
    IReadOnlyList<ExamSeatAssignmentDto> SeatAssignments,
    string? RollNumber,
    string? StudentPhotoUrl,
    string? ProgramName,
    string? DepartmentName,
    string? BranchName,
    string AcademicYearName,
    string ExamTypeName,
    ExamCategory ExamCategory,
    string ExamSessionLabel,
    string? ExamCentreCode,
    string? ExamCentreAddress,
    string InstitutionName,
    string? InstitutionAddress,
    string? UniversityAffiliation,
    Guid CollegeId,
    bool InstitutionHasLogo,
    bool IsRevoked,
    string VerificationReference,
    int DocumentVersion,
    DateTimeOffset? OriginalIssuedAtUtc,
    bool IsPostExamIssue);

public sealed record PublicHallTicketVerificationDto(
    bool Found,
    bool IsValid,
    string StatusLabel,
    string VerificationMessage,
    string TicketNumber,
    string? VerificationReference,
    string? StudentName,
    string? StudentIdNumber,
    string? RollNumber,
    string? CourseName,
    string? SemesterName,
    string? ExamCycleName,
    string? ExamSessionLabel,
    string? InstitutionName,
    bool IsEligible,
    bool IsRevoked,
    int DocumentVersion,
    DateTimeOffset? IssuedAtUtc,
    int ScheduledPapersCount);

public sealed record RevokeHallTicketRequest(
    Guid? CollegeId,
    string? Reason);

public sealed record ReissueHallTicketRequest(
    Guid? CollegeId,
    bool EnforceAttendanceThreshold = true,
    string? Reason = null);

public sealed record ExamCycleDetailDto(
    ExamCycleListItemDto Cycle,
    IReadOnlyList<ExamScheduleSlotDto> Slots,
    IReadOnlyList<ExamHallAllocationDto> HallAllocations,
    IReadOnlyList<ExamSeatAssignmentDto> SeatAssignments,
    IReadOnlyList<ExamHallTicketDto> HallTickets);

public sealed record CreateExamCycleRequest(
    Guid? CollegeId,
    string? Code,
    string Name,
    Guid AcademicYearId,
    Guid SemesterId,
    Guid CourseId,
    Guid? BranchId,
    Guid ExamTypeConfigId,
    Guid GradingSystemId,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal MinimumAttendanceForHallTicket,
    DateOnly? RevaluationDeadline,
    string? Notes);

public sealed record CreateExamSlotRequest(
    Guid? CollegeId,
    Guid SubjectId,
    bool IsPracticalExam,
    DateOnly ExamDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal InternalMaxMarks,
    decimal ExternalMaxMarks,
    decimal PracticalMaxMarks,
    decimal PassingMarks,
    Guid? QuestionPaperId,
    string? Instructions,
    bool SyncToStudentPortal = true);

public sealed record AllocateExamHallRequest(
    Guid? CollegeId,
    Guid ExamScheduleSlotId,
    Guid ClassroomId,
    int? AllocatedCapacity,
    Guid? ChiefInvigilatorFacultyId,
    Guid? AssistantInvigilatorFacultyId,
    string? Notes);

public sealed record AutoGenerateSeatingRequest(
    Guid? CollegeId,
    Guid ExamScheduleSlotId,
    int SeatsPerRow = 6);

public sealed record GenerateHallTicketsRequest(
    Guid? CollegeId,
    bool EnforceAttendanceThreshold = true);

public sealed record QuestionBankItemDto(
    Guid Id,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    string UnitOrTopic,
    string QuestionText,
    QuestionType QuestionType,
    QuestionDifficulty Difficulty,
    decimal Marks,
    string? BloomsLevel,
    string? ModelAnswer,
    Guid? AuthoredByFacultyId,
    string? AuthoredByName,
    bool IsActive);

public sealed record CreateQuestionBankItemRequest(
    Guid? CollegeId,
    Guid SubjectId,
    string UnitOrTopic,
    string QuestionText,
    QuestionType QuestionType,
    QuestionDifficulty Difficulty,
    decimal Marks,
    string? BloomsLevel,
    string? ModelAnswer,
    Guid? AuthoredByFacultyId);

public sealed record QuestionPaperQuestionDto(
    Guid Id,
    Guid QuestionBankItemId,
    int QuestionOrder,
    string SectionLabel,
    decimal AllocatedMarks,
    bool IsCompulsory,
    string QuestionText,
    QuestionType QuestionType,
    QuestionDifficulty Difficulty);

public sealed record QuestionPaperDto(
    Guid Id,
    Guid? ExamCycleId,
    Guid SubjectId,
    string SubjectCode,
    string SubjectName,
    string PaperCode,
    string Title,
    string? SetLabel,
    decimal TotalMarks,
    int DurationMinutes,
    string? Instructions,
    QuestionPaperStatus Status,
    string? ModeratedBy,
    DateTimeOffset? ModeratedAtUtc,
    string? ApprovedBy,
    DateTimeOffset? ApprovedAtUtc,
    IReadOnlyList<QuestionPaperQuestionDto> Questions);

public sealed record QuestionPaperItemInput(
    Guid QuestionBankItemId,
    string SectionLabel,
    decimal AllocatedMarks,
    bool IsCompulsory = true);

public sealed record CreateQuestionPaperRequest(
    Guid? CollegeId,
    Guid? ExamCycleId,
    Guid SubjectId,
    string PaperCode,
    string Title,
    string? SetLabel,
    decimal TotalMarks,
    int DurationMinutes,
    string? Instructions,
    IReadOnlyList<QuestionPaperItemInput> Items);
