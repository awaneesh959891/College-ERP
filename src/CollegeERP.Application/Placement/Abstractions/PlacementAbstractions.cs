using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Placement.Dtos;

namespace CollegeERP.Application.Placement.Abstractions;

public interface IPlacementService
{
    Task<IReadOnlyList<PlacementCompanyDto>> GetCompaniesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<PlacementCompanyDto> CreateCompanyAsync(CreatePlacementCompanyRequest request, CancellationToken cancellationToken = default);
    Task<PlacementRecruiterDto> AddRecruiterAsync(Guid companyId, CreatePlacementRecruiterRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlacementDriveDto>> GetDrivesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<PlacementDriveDto> CreateDriveAsync(CreatePlacementDriveRequest request, CancellationToken cancellationToken = default);
    Task<DriveEligibilityCheckDto> CheckDriveEligibilityAsync(Guid driveId, Guid? studentId, Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentResumeDto>> GetResumesAsync(Guid? collegeId, Guid? studentId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<StudentResumeDto> UploadResumeAsync(Guid? collegeId, Guid? studentId, string title, string? skillsCsv, string? portfolioUrl, bool isDefault, string fileName, string contentType, Stream content, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> DownloadResumeAsync(Guid resumeId, Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlacementApplicationDto>> GetApplicationsAsync(Guid? collegeId, Guid? driveId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<PlacementApplicationDto> SubmitApplicationAsync(SubmitPlacementApplicationRequest request, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<PlacementApplicationDto> AdvanceApplicationStageAsync(Guid applicationId, AdvancePlacementApplicationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlacementInterviewScheduleDto>> GetInterviewsAsync(Guid? collegeId, Guid? driveId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<PlacementInterviewScheduleDto> ScheduleInterviewAsync(ScheduleInterviewRequest request, CancellationToken cancellationToken = default);
    Task<PlacementInterviewScheduleDto> RecordInterviewOutcomeAsync(Guid interviewId, RecordInterviewOutcomeRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PlacementOfferLetterDto>> GetOfferLettersAsync(Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<PlacementOfferLetterDto> IssueOfferLetterAsync(IssueOfferLetterRequest request, CancellationToken cancellationToken = default);
    Task<PlacementOfferLetterDto> UploadOfferLetterDocumentAsync(Guid offerId, Guid? collegeId, string fileName, string contentType, Stream content, CancellationToken cancellationToken = default);
    Task<TenantFileStreamResult> DownloadOfferLetterDocumentAsync(Guid offerId, Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<PlacementOfferLetterDto> RespondOfferLetterAsync(Guid offerId, RespondOfferLetterRequest request, bool enforceSelf, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentInternshipDto>> GetInternshipsAsync(Guid? collegeId, bool enforceSelf, CancellationToken cancellationToken = default);
    Task<StudentInternshipDto> CreateInternshipAsync(CreateStudentInternshipRequest request, CancellationToken cancellationToken = default);
    Task<StudentInternshipDto> UpdateInternshipStatusAsync(Guid internshipId, UpdateInternshipStatusRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<AlumniPlacementRecordDto>> GetAlumniPlacementsAsync(Guid? collegeId, int? graduationYear, CancellationToken cancellationToken = default);
    Task<AlumniPlacementRecordDto> CreateAlumniPlacementAsync(CreateAlumniPlacementRequest request, CancellationToken cancellationToken = default);

    Task<PlacementStatisticsDto> GetStatisticsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportStatisticsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}
