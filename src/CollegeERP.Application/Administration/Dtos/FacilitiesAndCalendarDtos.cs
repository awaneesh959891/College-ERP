using CollegeERP.Domain.Administration;

namespace CollegeERP.Application.Administration.Dtos;

public sealed record BuildingDto(
    Guid Id,
    Guid CampusId,
    string CampusName,
    string Code,
    string Name,
    int FloorsCount,
    BuildingBlockType BlockType,
    string? LocationNotes,
    bool IsActive,
    int ClassroomCount,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertBuildingRequest(
    Guid? CollegeId,
    Guid CampusId,
    string Code,
    string Name,
    int FloorsCount,
    BuildingBlockType BlockType,
    string? LocationNotes,
    bool IsActive = true);

public sealed record ClassroomDto(
    Guid Id,
    Guid BuildingId,
    string BuildingName,
    string RoomNumber,
    string Name,
    int FloorNumber,
    ClassroomType RoomType,
    int SeatingCapacity,
    bool HasProjector,
    bool HasSmartBoard,
    bool HasAirConditioning,
    bool IsActive,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertClassroomRequest(
    Guid? CollegeId,
    Guid BuildingId,
    string RoomNumber,
    string Name,
    int FloorNumber,
    ClassroomType RoomType,
    int SeatingCapacity,
    bool HasProjector,
    bool HasSmartBoard,
    bool HasAirConditioning,
    bool IsActive = true);

public sealed record AcademicYearDto(
    Guid Id,
    string Code,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsCurrent,
    AcademicPeriodStatus Status,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertAcademicYearRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    DateOnly StartDate,
    DateOnly EndDate,
    bool IsCurrent,
    AcademicPeriodStatus Status);

public sealed record SemesterDto(
    Guid Id,
    Guid AcademicYearId,
    string AcademicYearName,
    string Code,
    string Name,
    int SequenceNumber,
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly? RegistrationDeadline,
    DateOnly? ExamStartDate,
    bool IsCurrent,
    AcademicPeriodStatus Status,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertSemesterRequest(
    Guid? CollegeId,
    Guid AcademicYearId,
    string Code,
    string Name,
    int SequenceNumber,
    DateOnly StartDate,
    DateOnly EndDate,
    DateOnly? RegistrationDeadline,
    DateOnly? ExamStartDate,
    bool IsCurrent,
    AcademicPeriodStatus Status);

public sealed record HolidayDto(
    Guid Id,
    Guid? AcademicYearId,
    string? AcademicYearName,
    Guid? CampusId,
    string? CampusName,
    string Name,
    DateOnly Date,
    DateOnly? EndDate,
    HolidayType HolidayType,
    bool IsRecurring,
    string? Description,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertHolidayRequest(
    Guid? CollegeId,
    Guid? AcademicYearId,
    Guid? CampusId,
    string Name,
    DateOnly Date,
    DateOnly? EndDate,
    HolidayType HolidayType,
    bool IsRecurring,
    string? Description);

public sealed record WorkingDayDto(
    Guid Id,
    Guid? CampusId,
    int DayOfWeek,
    string DayName,
    bool IsWorkingDay,
    bool IsHalfDay,
    string StartTime,
    string EndTime,
    string? Notes);

public sealed record WorkingDayItemRequest(
    int DayOfWeek,
    bool IsWorkingDay,
    bool IsHalfDay,
    string StartTime,
    string EndTime,
    string? Notes);

public sealed record BulkUpsertWorkingDaysRequest(
    Guid? CollegeId,
    Guid? CampusId,
    IReadOnlyList<WorkingDayItemRequest> Days);

public sealed record AcademicCalendarEventDto(
    Guid Id,
    Guid AcademicYearId,
    string AcademicYearName,
    Guid? SemesterId,
    string? SemesterName,
    string Title,
    CalendarEventType EventType,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? Description,
    bool IsPublished,
    DateTimeOffset CreatedAtUtc);

public sealed record UpsertAcademicCalendarEventRequest(
    Guid? CollegeId,
    Guid AcademicYearId,
    Guid? SemesterId,
    string Title,
    CalendarEventType EventType,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? Description,
    bool IsPublished = true);
