namespace CollegeERP.Application.Administration.Dtos;

public sealed class AdminPagedFilterRequest
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 20;
    public string? SearchTerm { get; init; }
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; }
    public Guid? CollegeId { get; init; }
    public bool? IsActive { get; init; }
    public Guid? ParentId { get; init; }
    public Guid? SecondaryParentId { get; init; }
    public string? Category { get; init; }
    public string? Status { get; init; }
}

public sealed record BulkImportRowErrorDto(
    int RowNumber,
    string Identifier,
    string Error);

public sealed record BulkImportResultDto(
    int TotalRows,
    int ImportedCount,
    int SkippedCount,
    IReadOnlyList<BulkImportRowErrorDto> Errors);

public sealed record ExcelExportFileDto(
    string FileName,
    string ContentType,
    byte[] Content);

public sealed record AdminOverviewDto(
    Guid CollegeId,
    string CollegeName,
    int CampusCount,
    int DepartmentCount,
    int ProgramCount,
    int CourseCount,
    int BranchCount,
    int SubjectCount,
    int SectionCount,
    int BuildingCount,
    int ClassroomCount,
    int HolidayCount,
    int CalendarEventCount,
    int PublishedNoticeCount,
    int DocumentTemplateCount,
    int ActiveWorkflowCount,
    int ConfiguredWorkingDaysCount,
    string? CurrentAcademicYearName,
    string? CurrentSemesterName);
