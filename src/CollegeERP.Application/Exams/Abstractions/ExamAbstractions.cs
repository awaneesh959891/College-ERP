using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Exams.Dtos;

namespace CollegeERP.Application.Exams.Abstractions;

public interface IExamSetupService
{
    Task<IReadOnlyList<GradingSystemDto>> GetGradingSystemsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<GradingSystemDto> UpsertGradingSystemAsync(UpsertGradingSystemRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ExamTypeConfigDto>> GetExamTypesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExamTypeConfigDto> CreateExamTypeAsync(UpsertExamTypeRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<ExamCycleListItemDto>> GetExamCyclesAsync(ExamCycleFilterRequest request, CancellationToken cancellationToken = default);
    Task<ExamCycleDetailDto> GetExamCycleDetailAsync(Guid examCycleId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExamCycleDetailDto> CreateExamCycleAsync(CreateExamCycleRequest request, CancellationToken cancellationToken = default);

    Task<ExamScheduleSlotDto> CreateScheduleSlotAsync(Guid examCycleId, CreateExamSlotRequest request, CancellationToken cancellationToken = default);
    Task<ExamHallAllocationDto> AllocateHallAndInvigilatorsAsync(Guid examCycleId, AllocateExamHallRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExamSeatAssignmentDto>> AutoGenerateSeatingAsync(Guid examCycleId, AutoGenerateSeatingRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExamHallTicketDto>> GenerateHallTicketsAsync(Guid examCycleId, GenerateHallTicketsRequest request, CancellationToken cancellationToken = default);
    Task<ExamHallTicketDto> RevokeHallTicketAsync(Guid examCycleId, Guid ticketId, RevokeHallTicketRequest request, CancellationToken cancellationToken = default);
    Task<ExamHallTicketDto> ReissueHallTicketAsync(Guid examCycleId, Guid ticketId, ReissueHallTicketRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExamHallTicketDto>> GetMyHallTicketsAsync(Guid? collegeId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<PublicHallTicketVerificationDto> VerifyHallTicketPublicAsync(string ticketNumber, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<QuestionBankItemDto>> GetQuestionBankAsync(Guid? collegeId, Guid? subjectId, CancellationToken cancellationToken = default);
    Task<QuestionBankItemDto> CreateQuestionBankItemAsync(CreateQuestionBankItemRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<QuestionPaperDto>> GetQuestionPapersAsync(Guid? collegeId, Guid? subjectId, CancellationToken cancellationToken = default);
    Task<QuestionPaperDto> CreateQuestionPaperAsync(CreateQuestionPaperRequest request, CancellationToken cancellationToken = default);
    Task<QuestionPaperDto> AdvanceQuestionPaperStatusAsync(Guid paperId, Guid? collegeId, string action, CancellationToken cancellationToken = default);
}

public interface IExamResultsService
{
    Task<IReadOnlyList<MarksGridRowDto>> GetMarksGridAsync(Guid examScheduleSlotId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MarksGridRowDto>> BatchEnterMarksAsync(BatchEnterExamMarksRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MarksGridRowDto>> VerifyMarksAsync(VerifyOrApproveMarksRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MarksGridRowDto>> ApproveMarksAsync(VerifyOrApproveMarksRequest request, CancellationToken cancellationToken = default);
    Task<ExamResultVersionDto> PublishCycleResultsAsync(Guid examCycleId, PublishExamResultsRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentSemesterResultDto>> GetCycleResultsAsync(Guid examCycleId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExamResultVersionDto>> GetResultVersionsAsync(Guid examCycleId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ExamResultAuditLogDto>> GetResultAuditLogsAsync(Guid examCycleId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RevaluationRequestDto>> GetRevaluationRequestsAsync(Guid? collegeId, Guid? examCycleId, CancellationToken cancellationToken = default);
    Task<RevaluationRequestDto> SubmitRevaluationAsync(SubmitRevaluationRequest request, CancellationToken cancellationToken = default);
    Task<RevaluationRequestDto> ReviewRevaluationAsync(Guid revaluationId, ReviewRevaluationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentBacklogDto>> GetBacklogsAsync(Guid? collegeId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<StudentBacklogDto> RegisterSupplementaryAsync(Guid backlogId, RegisterSupplementaryExamRequest request, CancellationToken cancellationToken = default);

    Task<StudentTranscriptDto> GetStudentTranscriptAsync(Guid? collegeId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<ExamAnalyticsDto> GetAnalyticsAsync(Guid? collegeId, Guid? examCycleId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportAnalyticsAsync(Guid? collegeId, Guid? examCycleId, CancellationToken cancellationToken = default);
}
