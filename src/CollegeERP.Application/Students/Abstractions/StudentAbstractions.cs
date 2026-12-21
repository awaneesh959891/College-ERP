using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Students.Dtos;

namespace CollegeERP.Application.Students.Abstractions;

public interface IStudentDirectoryService
{
    Task<PagedResponse<StudentListItemDto>> GetStudentsAsync(StudentFilterRequest request, CancellationToken cancellationToken = default);
    Task<StudentAnalyticsDto> GetAnalyticsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> GetStudentDetailAsync(Guid studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> CreateStudentAsync(CreateStudentRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> UpdatePersonalInfoAsync(Guid studentId, UpdateStudentPersonalRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> UpdateEnrollmentAsync(Guid studentId, UpdateStudentEnrollmentRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> UpdateCampusServicesAsync(Guid studentId, UpdateStudentCampusServicesRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> LinkUserAsync(Guid studentId, LinkStudentUserRequest request, CancellationToken cancellationToken = default);
    Task DeleteStudentAsync(Guid studentId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<StudentGuardianDto> UpsertGuardianAsync(Guid studentId, UpsertStudentGuardianRequest request, CancellationToken cancellationToken = default);
    Task DeleteGuardianAsync(Guid studentId, Guid guardianId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<StudentEmergencyContactDto> UpsertEmergencyContactAsync(Guid studentId, UpsertStudentEmergencyContactRequest request, CancellationToken cancellationToken = default);
    Task DeleteEmergencyContactAsync(Guid studentId, Guid contactId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<StudentAcademicHistoryDto> UpsertAcademicHistoryAsync(Guid studentId, UpsertStudentAcademicHistoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteAcademicHistoryAsync(Guid studentId, Guid historyId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<StudentDocumentDto> UploadDocumentAsync(
        Guid studentId,
        Guid? collegeId,
        string documentCategory,
        string documentName,
        DateOnly? expiresOn,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default);
    Task<StudentDocumentDto> VerifyDocumentAsync(Guid documentId, VerifyStudentDocumentRequest request, CancellationToken cancellationToken = default);
    Task<(Stream Content, string FileName, string ContentType)> DownloadDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task DeleteDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<StudentIdCardDto> IssueIdCardAsync(Guid studentId, IssueStudentIdCardRequest request, CancellationToken cancellationToken = default);
    Task<StudentIdCardDto> UpdateIdCardStatusAsync(Guid cardId, UpdateStudentIdCardStatusRequest request, CancellationToken cancellationToken = default);

    Task<BulkImportResultDto> BulkImportStudentsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportStudentsAsync(StudentFilterRequest request, CancellationToken cancellationToken = default);
}

public interface IStudentLifecycleService
{
    Task<IReadOnlyList<StudentSemesterRegistrationDto>> GetSemesterRegistrationsAsync(Guid studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentSemesterRegistrationDto> RegisterSemesterAsync(Guid studentId, CreateSemesterRegistrationRequest request, CancellationToken cancellationToken = default);
    Task<StudentSemesterRegistrationDto> UpdateSemesterRegistrationStatusAsync(Guid registrationId, UpdateRegistrationStatusRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentCourseRegistrationDto>> GetCourseRegistrationsAsync(Guid studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentCourseRegistrationDto> RegisterCourseAsync(Guid studentId, CreateCourseRegistrationRequest request, CancellationToken cancellationToken = default);
    Task<StudentCourseRegistrationDto> UpdateCourseAcademicsAsync(Guid courseRegistrationId, UpdateCourseAcademicsRequest request, CancellationToken cancellationToken = default);
    Task DropCourseAsync(Guid courseRegistrationId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentLifecycleEventDto>> GetLifecycleEventsAsync(Guid studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> PromoteStudentAsync(Guid studentId, PromoteStudentRequest request, CancellationToken cancellationToken = default);
    Task<BatchPromoteResultDto> BatchPromoteStudentsAsync(BatchPromoteStudentsRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> TransferBranchAsync(Guid studentId, TransferBranchRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> TransferCollegeAsync(Guid studentId, TransferCollegeRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> SuspendStudentAsync(Guid studentId, SuspendStudentRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> ReinstateStudentAsync(Guid studentId, ReinstateStudentRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> WithdrawStudentAsync(Guid studentId, WithdrawStudentRequest request, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> ConvertToAlumniAsync(Guid studentId, ConvertToAlumniRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<StudentDisciplinaryRecordDto>> GetDisciplinaryRecordsAsync(DisciplinaryFilterRequest request, CancellationToken cancellationToken = default);
    Task<StudentDisciplinaryRecordDto> CreateDisciplinaryRecordAsync(Guid studentId, CreateDisciplinaryRecordRequest request, CancellationToken cancellationToken = default);
    Task<StudentDisciplinaryRecordDto> UpdateDisciplinaryRecordAsync(Guid recordId, UpdateDisciplinaryRecordRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<StudentRequestDto>> GetRequestsAsync(StudentRequestFilterRequest request, CancellationToken cancellationToken = default);
    Task<StudentRequestDto> CreateRequestAsync(Guid studentId, CreateStudentRequestCommand command, CancellationToken cancellationToken = default);
    Task<StudentRequestDto> UpdateRequestStatusAsync(Guid requestId, UpdateStudentRequestStatusCommand command, CancellationToken cancellationToken = default);

    Task<PagedResponse<StudentCertificateDto>> GetCertificatesAsync(CertificateFilterRequest request, CancellationToken cancellationToken = default);
    Task<StudentCertificateDto> IssueCertificateAsync(Guid studentId, IssueStudentCertificateRequest request, CancellationToken cancellationToken = default);
    Task<StudentCertificateDto> RevokeCertificateAsync(Guid certificateId, RevokeCertificateRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentCommunicationDto>> GetCommunicationsAsync(Guid studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentCommunicationDto> SendCommunicationAsync(Guid studentId, SendStudentCommunicationRequest request, CancellationToken cancellationToken = default);
}

public interface IStudentPortalService
{
    Task<StudentPortalDashboardDto> GetDashboardAsync(Guid? studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentRequestDto> SubmitSelfRequestAsync(CreateStudentRequestCommand command, CancellationToken cancellationToken = default);
    Task<StudentRequestDto> CancelSelfRequestAsync(Guid requestId, CancellationToken cancellationToken = default);
    Task<StudentAssignmentDto> SubmitAssignmentAsync(Guid assignmentId, SubmitAssignmentRequest request, CancellationToken cancellationToken = default);
    Task MarkCommunicationReadAsync(Guid communicationId, CancellationToken cancellationToken = default);
    Task<StudentDetailDto> UpdateSelfProfileAsync(UpdateSelfProfileRequest request, CancellationToken cancellationToken = default);
    Task<(Stream Content, string FileName, string ContentType)> DownloadOwnDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentTimetableEntryDto>> GetTimetableEntriesAsync(Guid? collegeId, Guid? courseId, Guid? sectionId, CancellationToken cancellationToken = default);
    Task<StudentTimetableEntryDto> CreateTimetableEntryAsync(CreateTimetableEntryRequest request, CancellationToken cancellationToken = default);
    Task DeleteTimetableEntryAsync(Guid entryId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentExamScheduleDto>> GetExamSchedulesAsync(Guid? collegeId, Guid? courseId, CancellationToken cancellationToken = default);
    Task<StudentExamScheduleDto> CreateExamScheduleAsync(CreateExamScheduleRequest request, CancellationToken cancellationToken = default);
    Task DeleteExamScheduleAsync(Guid examId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<StudentAssignmentDto> CreateAssignmentAsync(Guid studentId, CreateAssignmentRequest request, CancellationToken cancellationToken = default);
    Task<StudentAssignmentDto> GradeAssignmentAsync(Guid assignmentId, GradeAssignmentRequest request, CancellationToken cancellationToken = default);

    Task<StudentFeeSummaryDto> GetStudentFeesAsync(Guid studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentFeeItemDto> CreateFeeItemAsync(Guid studentId, CreateFeeItemRequest request, CancellationToken cancellationToken = default);
    Task<StudentFeePaymentDto> RecordFeePaymentAsync(Guid studentId, RecordFeePaymentRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentLibraryLoanDto>> GetStudentLibraryLoansAsync(Guid studentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<StudentLibraryLoanDto> CreateLibraryLoanAsync(Guid studentId, CreateLibraryLoanRequest request, CancellationToken cancellationToken = default);
    Task<StudentLibraryLoanDto> ReturnLibraryLoanAsync(Guid loanId, ReturnLibraryLoanRequest request, CancellationToken cancellationToken = default);
}
