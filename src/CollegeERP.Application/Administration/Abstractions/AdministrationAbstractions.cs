using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Models;

namespace CollegeERP.Application.Administration.Abstractions;

public interface IAcademicStructureService
{
    Task<PagedResponse<DepartmentDto>> GetDepartmentsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<DepartmentDto> CreateDepartmentAsync(UpsertDepartmentRequest request, CancellationToken cancellationToken = default);
    Task<DepartmentDto> UpdateDepartmentAsync(Guid id, UpsertDepartmentRequest request, CancellationToken cancellationToken = default);
    Task DeleteDepartmentAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportDepartmentsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportDepartmentsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<AcademicProgramDto>> GetProgramsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<AcademicProgramDto> CreateProgramAsync(UpsertAcademicProgramRequest request, CancellationToken cancellationToken = default);
    Task<AcademicProgramDto> UpdateProgramAsync(Guid id, UpsertAcademicProgramRequest request, CancellationToken cancellationToken = default);
    Task DeleteProgramAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportProgramsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportProgramsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<CourseDto>> GetCoursesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<CourseDto> CreateCourseAsync(UpsertCourseRequest request, CancellationToken cancellationToken = default);
    Task<CourseDto> UpdateCourseAsync(Guid id, UpsertCourseRequest request, CancellationToken cancellationToken = default);
    Task DeleteCourseAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportCoursesAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportCoursesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<BranchDto>> GetBranchesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<BranchDto> CreateBranchAsync(UpsertBranchRequest request, CancellationToken cancellationToken = default);
    Task<BranchDto> UpdateBranchAsync(Guid id, UpsertBranchRequest request, CancellationToken cancellationToken = default);
    Task DeleteBranchAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportBranchesAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportBranchesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<SubjectDto>> GetSubjectsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<SubjectDto> CreateSubjectAsync(UpsertSubjectRequest request, CancellationToken cancellationToken = default);
    Task<SubjectDto> UpdateSubjectAsync(Guid id, UpsertSubjectRequest request, CancellationToken cancellationToken = default);
    Task DeleteSubjectAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportSubjectsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportSubjectsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<SectionDto>> GetSectionsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<SectionDto> CreateSectionAsync(UpsertSectionRequest request, CancellationToken cancellationToken = default);
    Task<SectionDto> UpdateSectionAsync(Guid id, UpsertSectionRequest request, CancellationToken cancellationToken = default);
    Task DeleteSectionAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportSectionsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
}

public interface IFacilitiesAndCalendarService
{
    Task<PagedResponse<BuildingDto>> GetBuildingsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<BuildingDto> CreateBuildingAsync(UpsertBuildingRequest request, CancellationToken cancellationToken = default);
    Task<BuildingDto> UpdateBuildingAsync(Guid id, UpsertBuildingRequest request, CancellationToken cancellationToken = default);
    Task DeleteBuildingAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportBuildingsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportBuildingsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<ClassroomDto>> GetClassroomsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<ClassroomDto> CreateClassroomAsync(UpsertClassroomRequest request, CancellationToken cancellationToken = default);
    Task<ClassroomDto> UpdateClassroomAsync(Guid id, UpsertClassroomRequest request, CancellationToken cancellationToken = default);
    Task DeleteClassroomAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportClassroomsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportClassroomsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<AcademicYearDto>> GetAcademicYearsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<AcademicYearDto> CreateAcademicYearAsync(UpsertAcademicYearRequest request, CancellationToken cancellationToken = default);
    Task<AcademicYearDto> UpdateAcademicYearAsync(Guid id, UpsertAcademicYearRequest request, CancellationToken cancellationToken = default);
    Task DeleteAcademicYearAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportAcademicYearsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<SemesterDto>> GetSemestersAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<SemesterDto> CreateSemesterAsync(UpsertSemesterRequest request, CancellationToken cancellationToken = default);
    Task<SemesterDto> UpdateSemesterAsync(Guid id, UpsertSemesterRequest request, CancellationToken cancellationToken = default);
    Task DeleteSemesterAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportSemestersAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<HolidayDto>> GetHolidaysAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<HolidayDto> CreateHolidayAsync(UpsertHolidayRequest request, CancellationToken cancellationToken = default);
    Task<HolidayDto> UpdateHolidayAsync(Guid id, UpsertHolidayRequest request, CancellationToken cancellationToken = default);
    Task DeleteHolidayAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportHolidaysAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportHolidaysAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<WorkingDayDto>> GetWorkingDaysAsync(Guid? collegeId, Guid? campusId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<WorkingDayDto>> UpsertWorkingDaysAsync(BulkUpsertWorkingDaysRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<AcademicCalendarEventDto>> GetCalendarEventsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<AcademicCalendarEventDto> CreateCalendarEventAsync(UpsertAcademicCalendarEventRequest request, CancellationToken cancellationToken = default);
    Task<AcademicCalendarEventDto> UpdateCalendarEventAsync(Guid id, UpsertAcademicCalendarEventRequest request, CancellationToken cancellationToken = default);
    Task DeleteCalendarEventAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<BulkImportResultDto> ImportCalendarEventsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportCalendarEventsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
}

public interface ICollegeGovernanceService
{
    Task<AdminOverviewDto> GetOverviewAsync(Guid? collegeId, CancellationToken cancellationToken = default);

    Task<PagedResponse<CollegeNoticeDto>> GetNoticesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<CollegeNoticeDto> CreateNoticeAsync(UpsertCollegeNoticeRequest request, CancellationToken cancellationToken = default);
    Task<CollegeNoticeDto> UpdateNoticeAsync(Guid id, UpsertCollegeNoticeRequest request, CancellationToken cancellationToken = default);
    Task DeleteNoticeAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportNoticesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<DocumentTemplateDto>> GetDocumentTemplatesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<DocumentTemplateDto> CreateDocumentTemplateAsync(UpsertDocumentTemplateRequest request, CancellationToken cancellationToken = default);
    Task<DocumentTemplateDto> UpdateDocumentTemplateAsync(Guid id, UpsertDocumentTemplateRequest request, CancellationToken cancellationToken = default);
    Task DeleteDocumentTemplateAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportDocumentTemplatesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<ApprovalWorkflowDto>> GetApprovalWorkflowsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
    Task<ApprovalWorkflowDto> CreateApprovalWorkflowAsync(UpsertApprovalWorkflowRequest request, CancellationToken cancellationToken = default);
    Task<ApprovalWorkflowDto> UpdateApprovalWorkflowAsync(Guid id, UpsertApprovalWorkflowRequest request, CancellationToken cancellationToken = default);
    Task DeleteApprovalWorkflowAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportApprovalWorkflowsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default);
}
