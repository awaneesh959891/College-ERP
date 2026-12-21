using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Faculty.Dtos;

namespace CollegeERP.Application.Faculty.Abstractions;

public interface IFacultyDirectoryService
{
    Task<PagedResponse<FacultyListItemDto>> GetFacultyAsync(FacultyFilterRequest request, CancellationToken cancellationToken = default);
    Task<FacultyDetailDto> GetFacultyDetailAsync(Guid facultyMemberId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<FacultyDetailDto> CreateFacultyAsync(CreateFacultyRequest request, CancellationToken cancellationToken = default);
    Task<FacultyDetailDto> UpdateProfileAsync(Guid facultyMemberId, UpdateFacultyProfileRequest request, CancellationToken cancellationToken = default);
    Task<FacultyDetailDto> UpdateEmploymentAsync(Guid facultyMemberId, UpdateFacultyEmploymentRequest request, CancellationToken cancellationToken = default);
    Task<FacultyDetailDto> CompleteOnboardingAsync(Guid facultyMemberId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<FacultyDetailDto> UpdateStatusAsync(Guid facultyMemberId, UpdateFacultyStatusRequest request, CancellationToken cancellationToken = default);
    Task<FacultyDetailDto> LinkUserAsync(Guid facultyMemberId, LinkFacultyUserRequest request, CancellationToken cancellationToken = default);
    Task DeleteFacultyAsync(Guid facultyMemberId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<FacultyQualificationDto> UpsertQualificationAsync(Guid facultyMemberId, UpsertFacultyQualificationRequest request, CancellationToken cancellationToken = default);
    Task DeleteQualificationAsync(Guid facultyMemberId, Guid qualificationId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<FacultyEmploymentHistoryDto> UpsertEmploymentHistoryAsync(Guid facultyMemberId, UpsertFacultyEmploymentHistoryRequest request, CancellationToken cancellationToken = default);
    Task DeleteEmploymentHistoryAsync(Guid facultyMemberId, Guid historyId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<FacultyDepartmentAssignmentDto> AddDepartmentAssignmentAsync(Guid facultyMemberId, CreateFacultyDepartmentAssignmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteDepartmentAssignmentAsync(Guid facultyMemberId, Guid assignmentId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<FacultyDocumentDto> UploadDocumentAsync(
        Guid facultyMemberId,
        Guid? collegeId,
        string documentCategory,
        string documentName,
        DateOnly? expiresOn,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default);
    Task<FacultyDocumentDto> VerifyDocumentAsync(Guid documentId, VerifyFacultyDocumentRequest request, CancellationToken cancellationToken = default);
    Task<(Stream Content, string FileName, string ContentType)> DownloadDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task DeleteDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<BulkImportResultDto> BulkImportFacultyAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportFacultyAsync(FacultyFilterRequest request, CancellationToken cancellationToken = default);
    Task<FacultyReportDto> GetReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}

public interface IFacultyOperationsService
{
    Task<IReadOnlyList<FacultySubjectAllocationDto>> GetSubjectAllocationsAsync(Guid? collegeId, Guid? facultyMemberId, CancellationToken cancellationToken = default);
    Task<FacultySubjectAllocationDto> CreateSubjectAllocationAsync(Guid facultyMemberId, CreateFacultySubjectAllocationRequest request, CancellationToken cancellationToken = default);
    Task DeleteSubjectAllocationAsync(Guid allocationId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyClassAllocationDto>> GetClassAllocationsAsync(Guid? collegeId, Guid? facultyMemberId, CancellationToken cancellationToken = default);
    Task<FacultyClassAllocationDto> CreateClassAllocationAsync(Guid facultyMemberId, CreateFacultyClassAllocationRequest request, CancellationToken cancellationToken = default);
    Task DeleteClassAllocationAsync(Guid allocationId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyTimetableSlotDto>> GetTimetableSlotsAsync(Guid? collegeId, Guid? facultyMemberId, CancellationToken cancellationToken = default);
    Task<FacultyTimetableSlotDto> CreateTimetableSlotAsync(Guid facultyMemberId, CreateFacultyTimetableSlotRequest request, CancellationToken cancellationToken = default);
    Task DeleteTimetableSlotAsync(Guid slotId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyWorkloadSummaryDto>> GetWorkloadSummaryAsync(Guid? collegeId, CancellationToken cancellationToken = default);

    Task<PagedResponse<FacultyAttendanceRecordDto>> GetAttendanceAsync(FacultyAttendanceFilterRequest request, CancellationToken cancellationToken = default);
    Task<FacultyAttendanceRecordDto> UpsertAttendanceAsync(UpsertFacultyAttendanceRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<FacultyLeaveRequestDto>> GetLeaveRequestsAsync(FacultyLeaveFilterRequest request, CancellationToken cancellationToken = default);
    Task<FacultyLeaveRequestDto> CreateLeaveRequestAsync(Guid facultyMemberId, CreateFacultyLeaveRequestCommand command, CancellationToken cancellationToken = default);
    Task<FacultyLeaveRequestDto> ReviewLeaveRequestAsync(Guid leaveRequestId, ReviewFacultyLeaveRequestCommand command, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultySubstitutionDto>> GetSubstitutionsAsync(Guid? collegeId, Guid? facultyMemberId, CancellationToken cancellationToken = default);
    Task<FacultySubstitutionDto> CreateSubstitutionAsync(CreateFacultySubstitutionRequest request, CancellationToken cancellationToken = default);
    Task<FacultySubstitutionDto> RespondSubstitutionAsync(Guid substitutionId, RespondSubstitutionRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyExamResponsibilityDto>> GetExamResponsibilitiesAsync(Guid? collegeId, Guid? facultyMemberId, CancellationToken cancellationToken = default);
    Task<FacultyExamResponsibilityDto> CreateExamResponsibilityAsync(Guid facultyMemberId, CreateFacultyExamResponsibilityRequest request, CancellationToken cancellationToken = default);
    Task DeleteExamResponsibilityAsync(Guid examDutyId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyAnnouncementDto>> GetAnnouncementsAsync(Guid? collegeId, Guid? departmentId, CancellationToken cancellationToken = default);
    Task<FacultyAnnouncementDto> CreateAnnouncementAsync(CreateFacultyAnnouncementRequest request, CancellationToken cancellationToken = default);
    Task DeleteAnnouncementAsync(Guid announcementId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyPerformanceRecordDto>> GetPerformanceRecordsAsync(Guid? collegeId, Guid? facultyMemberId, CancellationToken cancellationToken = default);
    Task<FacultyPerformanceRecordDto> CreatePerformanceRecordAsync(Guid facultyMemberId, CreateFacultyPerformanceRecordRequest request, CancellationToken cancellationToken = default);
}

public interface IFacultyPortalService
{
    Task<FacultyPortalDashboardDto> GetDashboardAsync(Guid? facultyMemberId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FacultyStudentListItemDto>> GetSubjectStudentsAsync(
        Guid subjectId,
        Guid? semesterId,
        Guid? sectionId,
        Guid? facultyMemberId,
        Guid? collegeId,
        CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ClassAttendanceSessionDto>> GetAttendanceSessionsAsync(Guid? facultyMemberId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ClassAttendanceSessionDto> SubmitClassAttendanceAsync(SubmitClassAttendanceRequest request, Guid? facultyMemberId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyStudentAssignmentDto>> GetClassAssignmentsAsync(Guid? subjectId, Guid? facultyMemberId, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FacultyStudentAssignmentDto>> CreateClassAssignmentAsync(CreateClassAssignmentRequest request, Guid? facultyMemberId, CancellationToken cancellationToken = default);
    Task<FacultyStudentAssignmentDto> GradeStudentAssignmentAsync(Guid assignmentId, decimal score, string? feedback, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FacultyStudentListItemDto>> BatchEnterMarksAsync(BatchMarksEntryRequest request, Guid? facultyMemberId, CancellationToken cancellationToken = default);

    Task<FacultyLeaveRequestDto> SubmitSelfLeaveRequestAsync(CreateFacultyLeaveRequestCommand command, CancellationToken cancellationToken = default);
    Task<FacultyLeaveRequestDto> CancelSelfLeaveRequestAsync(Guid leaveRequestId, CancellationToken cancellationToken = default);
    Task<FacultySubstitutionDto> RespondSelfSubstitutionAsync(Guid substitutionId, RespondSubstitutionRequest request, CancellationToken cancellationToken = default);
    Task MarkAnnouncementReadAsync(Guid announcementId, CancellationToken cancellationToken = default);
    Task<FacultyDetailDto> UpdateSelfProfileAsync(FacultySelfProfileUpdateRequest request, CancellationToken cancellationToken = default);
}
