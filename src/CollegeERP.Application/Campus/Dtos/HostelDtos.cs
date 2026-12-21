using CollegeERP.Domain.Campus;

namespace CollegeERP.Application.Campus.Dtos;

public sealed record HostelBuildingDto(
    Guid Id,
    Guid? CampusId,
    string Code,
    string Name,
    HostelGenderPolicy GenderPolicy,
    int TotalFloors,
    string WardenName,
    string WardenPhone,
    bool IsActive,
    int RoomsCount,
    int TotalBedsCount,
    int OccupiedBedsCount);

public sealed record CreateHostelBuildingRequest(
    Guid? CollegeId,
    Guid? CampusId,
    string Code,
    string Name,
    HostelGenderPolicy GenderPolicy,
    int TotalFloors,
    string WardenName,
    string WardenPhone);

public sealed record HostelBedDto(
    Guid Id,
    Guid HostelBuildingId,
    Guid HostelRoomId,
    string RoomNumber,
    string BedCode,
    HostelBedStatus Status,
    Guid? CurrentStudentId,
    string? CurrentStudentName);

public sealed record HostelRoomDto(
    Guid Id,
    Guid HostelBuildingId,
    string BuildingName,
    string RoomNumber,
    int FloorNumber,
    HostelRoomType RoomType,
    int Capacity,
    decimal MonthlyFeeAmount,
    bool HasAc,
    bool IsActive,
    int AvailableBedsCount,
    IReadOnlyList<HostelBedDto> Beds);

public sealed record CreateHostelRoomRequest(
    Guid? CollegeId,
    Guid HostelBuildingId,
    string RoomNumber,
    int FloorNumber,
    HostelRoomType RoomType,
    int Capacity,
    decimal MonthlyFeeAmount,
    bool HasAc);

public sealed record HostelAllocationDto(
    Guid Id,
    string AllocationNumber,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid HostelBuildingId,
    string BuildingName,
    Guid HostelRoomId,
    string RoomNumber,
    Guid HostelBedId,
    string BedCode,
    DateOnly CheckInDate,
    DateOnly? CheckOutDate,
    decimal MonthlyFeeAmount,
    string FeeStatus,
    HostelAllocationStatus Status,
    string? Remarks);

public sealed record AllocateHostelBedRequest(
    Guid? CollegeId,
    Guid StudentId,
    Guid HostelBedId,
    DateOnly? CheckInDate,
    string? Remarks);

public sealed record CheckoutHostelAllocationRequest(
    Guid? CollegeId,
    DateOnly? CheckOutDate,
    string? Remarks);

public sealed record HostelVisitorLogDto(
    Guid Id,
    Guid HostelBuildingId,
    string BuildingName,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string VisitorName,
    string Relationship,
    string VisitorPhone,
    string Purpose,
    DateTimeOffset CheckedInAtUtc,
    DateTimeOffset? CheckedOutAtUtc,
    string RecordedBy);

public sealed record CreateHostelVisitorRequest(
    Guid? CollegeId,
    Guid HostelBuildingId,
    Guid StudentId,
    string VisitorName,
    string Relationship,
    string VisitorPhone,
    string Purpose);

public sealed record HostelComplaintDto(
    Guid Id,
    string ComplaintNumber,
    Guid HostelBuildingId,
    string BuildingName,
    Guid? HostelRoomId,
    string? RoomNumber,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    string Category,
    string Title,
    string Description,
    HostelComplaintStatus Status,
    string? ResolutionNotes,
    string? ResolvedBy,
    DateTimeOffset? ResolvedAtUtc);

public sealed record CreateHostelComplaintRequest(
    Guid? CollegeId,
    Guid HostelBuildingId,
    Guid? HostelRoomId,
    Guid? StudentId,
    string Category,
    string Title,
    string Description);

public sealed record ResolveHostelComplaintRequest(
    Guid? CollegeId,
    HostelComplaintStatus Status,
    string? ResolutionNotes);

public sealed record HostelMovementLogDto(
    Guid Id,
    Guid HostelBuildingId,
    string BuildingName,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    HostelCheckMovementType MovementType,
    DateTimeOffset RecordedAtUtc,
    string? Notes,
    string RecordedBy);

public sealed record RecordHostelMovementRequest(
    Guid? CollegeId,
    Guid HostelBuildingId,
    Guid StudentId,
    HostelCheckMovementType MovementType,
    string? Notes);

public sealed record HostelReportDto(
    string CollegeName,
    int TotalBuildings,
    int TotalRooms,
    int TotalBeds,
    int OccupiedBeds,
    int AvailableBeds,
    decimal OccupancyRatePercent,
    int OpenComplaintsCount,
    int ActiveVisitorsCount,
    decimal MonthlyFeeBillingTotal,
    IReadOnlyList<HostelBuildingDto> Buildings);
