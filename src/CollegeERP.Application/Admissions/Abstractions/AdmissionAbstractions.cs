using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Common.Models;

namespace CollegeERP.Application.Admissions.Abstractions;

public interface IAdmissionSetupService
{
    Task<IReadOnlyList<AdmissionCycleDto>> GetCyclesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<AdmissionCycleDto> CreateCycleAsync(UpsertAdmissionCycleRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionCycleDto> UpdateCycleAsync(Guid id, UpsertAdmissionCycleRequest request, CancellationToken cancellationToken = default);
    Task DeleteCycleAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdmissionFormConfigDto>> GetFormConfigsAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default);
    Task<AdmissionFormConfigDto> UpsertFormConfigAsync(UpsertAdmissionFormConfigRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AdmissionQuotaRuleDto>> GetQuotaRulesAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default);
    Task<AdmissionQuotaRuleDto> CreateQuotaRuleAsync(UpsertAdmissionQuotaRuleRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionQuotaRuleDto> UpdateQuotaRuleAsync(Guid id, UpsertAdmissionQuotaRuleRequest request, CancellationToken cancellationToken = default);
    Task DeleteQuotaRuleAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<EntranceExamDto>> GetEntranceExamsAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default);
    Task<EntranceExamDto> CreateEntranceExamAsync(UpsertEntranceExamRequest request, CancellationToken cancellationToken = default);
    Task<EntranceExamDto> UpdateEntranceExamAsync(Guid id, UpsertEntranceExamRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EntranceExamScoreDto>> GetExamScoresAsync(Guid examId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<EntranceExamScoreDto> RecordExamScoreAsync(Guid examId, RecordEntranceExamScoreRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CounselingSessionDto>> GetCounselingSessionsAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default);
    Task<CounselingSessionDto> CreateCounselingSessionAsync(UpsertCounselingSessionRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CounselingAppointmentDto>> GetAppointmentsAsync(Guid sessionId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<CounselingAppointmentDto> ScheduleAppointmentAsync(Guid sessionId, ScheduleCounselingAppointmentRequest request, CancellationToken cancellationToken = default);
    Task<CounselingAppointmentDto> MarkAttendanceAsync(Guid appointmentId, MarkCounselingAttendanceRequest request, CancellationToken cancellationToken = default);
}

public interface IAdmissionWorkflowService
{
    Task<PagedResponse<AdmissionApplicationListItemDto>> GetApplicationsAsync(AdmissionApplicationFilterRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionApplicationDetailDto> GetApplicationDetailAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportApplicationsAsync(AdmissionApplicationFilterRequest request, CancellationToken cancellationToken = default);

    Task<AdmissionDocumentDto> UploadDocumentAsync(
        Guid applicationId,
        Guid? collegeId,
        string documentTypeCode,
        string documentName,
        string fileName,
        string contentType,
        long sizeBytes,
        Stream content,
        CancellationToken cancellationToken = default);
    Task<AdmissionDocumentDto> VerifyDocumentAsync(Guid documentId, VerifyAdmissionDocumentRequest request, CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> DownloadDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<AdmissionApplicationDetailDto> EvaluateEligibilityAsync(Guid applicationId, EvaluateEligibilityRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MeritListEntryDto>> GenerateMeritListAsync(GenerateMeritListRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<MeritListEntryDto>> GetMeritListAsync(Guid admissionCycleId, Guid? courseId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<SeatAllocationRunSummaryDto> RunSeatAllocationAsync(RunSeatAllocationRequest request, CancellationToken cancellationToken = default);
    Task<SeatAllocationDto> PromoteWaitlistedAsync(Guid allocationId, PromoteWaitlistedRequest request, CancellationToken cancellationToken = default);

    Task<AdmissionApplicationDetailDto> AdvanceStageAsync(Guid applicationId, AdvanceStageRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionApplicationDetailDto> DecideApplicationAsync(Guid applicationId, DecideApplicationRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionOfferLetterDto> IssueOfferLetterAsync(Guid applicationId, IssueOfferLetterRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionPaymentDto> RecordPaymentAsync(Guid applicationId, RecordAdmissionPaymentRequest request, CancellationToken cancellationToken = default);
    Task<EnrolledStudentRecordDto> ConfirmEnrollmentAsync(Guid applicationId, ConfirmEnrollmentRequest request, CancellationToken cancellationToken = default);

    Task<AdmissionReportDto> GetReportAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportReportAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default);
}

public interface IPublicAdmissionService
{
    Task<IReadOnlyList<PublicCollegeAnnouncementDto>> GetCollegeAnnouncementsAsync(CancellationToken cancellationToken = default);
    Task<PublicCollegePortalDto> GetCollegePortalAsync(string collegeSlug, CancellationToken cancellationToken = default);
    Task<SubmitPublicApplicationResponse> SubmitApplicationAsync(string collegeSlug, SubmitPublicApplicationRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionDocumentDto> UploadDocumentAsync(
        Guid applicationId,
        string trackingAccessCode,
        string documentTypeCode,
        string documentName,
        string fileName,
        string contentType,
        long sizeBytes,
        Stream content,
        CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> DownloadDocumentAsync(
        Guid applicationId,
        Guid documentId,
        string trackingAccessCode,
        CancellationToken cancellationToken = default);
    Task<AdmissionPaymentDto> RecordPaymentAsync(PublicAdmissionPaymentRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionApplicationDetailDto> TrackApplicationAsync(TrackPublicApplicationRequest request, CancellationToken cancellationToken = default);
    Task<AdmissionOfferLetterDto> RespondToOfferAsync(PublicOfferResponseRequest request, CancellationToken cancellationToken = default);
}
