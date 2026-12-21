using CollegeERP.Domain.Campus;

namespace CollegeERP.Application.Campus.Dtos;

public sealed record TransportDriverDto(
    Guid Id,
    string EmployeeCode,
    string FullName,
    string PhoneNumber,
    string LicenseNumber,
    DateOnly LicenseExpiryDate,
    bool IsActive);

public sealed record CreateTransportDriverRequest(
    Guid? CollegeId,
    string EmployeeCode,
    string FullName,
    string PhoneNumber,
    string LicenseNumber,
    DateOnly LicenseExpiryDate);

public sealed record TransportVehicleDto(
    Guid Id,
    string RegistrationNumber,
    string VehicleCode,
    string ModelName,
    int SeatingCapacity,
    Guid? PrimaryDriverId,
    string? PrimaryDriverName,
    string? GpsDeviceId,
    decimal? LastLatitude,
    decimal? LastLongitude,
    decimal? LastSpeedKmh,
    DateTimeOffset? LastGpsPingAtUtc,
    VehicleStatus Status);

public sealed record CreateTransportVehicleRequest(
    Guid? CollegeId,
    string RegistrationNumber,
    string VehicleCode,
    string ModelName,
    int SeatingCapacity,
    Guid? PrimaryDriverId,
    string? GpsDeviceId);

public sealed record TransportStopDto(
    Guid Id,
    Guid TransportRouteId,
    string StopName,
    int StopOrder,
    TimeOnly MorningPickupTime,
    TimeOnly EveningDropTime,
    decimal? RouteDistanceKm,
    decimal? OverrideMonthlyFee);

public sealed record TransportRouteDto(
    Guid Id,
    string Code,
    string Name,
    Guid? VehicleId,
    string? VehicleCode,
    Guid? DriverId,
    string? DriverName,
    string StartPoint,
    string EndPoint,
    decimal MonthlyFeeAmount,
    bool IsActive,
    int AssignedStudentsCount,
    IReadOnlyList<TransportStopDto> Stops);

public sealed record CreateTransportRouteRequest(
    Guid? CollegeId,
    string Code,
    string Name,
    Guid? VehicleId,
    Guid? DriverId,
    string StartPoint,
    string EndPoint,
    decimal MonthlyFeeAmount);

public sealed record CreateTransportStopRequest(
    Guid? CollegeId,
    string StopName,
    int StopOrder,
    TimeOnly MorningPickupTime,
    TimeOnly EveningDropTime,
    decimal? RouteDistanceKm,
    decimal? OverrideMonthlyFee);

public sealed record TransportStudentAssignmentDto(
    Guid Id,
    string PassNumber,
    Guid StudentId,
    string StudentIdNumber,
    string StudentName,
    Guid TransportRouteId,
    string RouteName,
    Guid TransportStopId,
    string StopName,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal MonthlyFeeAmount,
    string FeeStatus,
    TransportAssignmentStatus Status);

public sealed record AssignStudentTransportRequest(
    Guid? CollegeId,
    Guid StudentId,
    Guid TransportRouteId,
    Guid TransportStopId,
    DateOnly? StartDate);

public sealed record TransportVehicleMaintenanceDto(
    Guid Id,
    Guid TransportVehicleId,
    string RegistrationNumber,
    string MaintenanceType,
    string? ServiceVendor,
    DateOnly ScheduledDate,
    DateOnly? CompletedDate,
    decimal CostAmount,
    MaintenanceStatus Status,
    string? Notes);

public sealed record CreateVehicleMaintenanceRequest(
    Guid? CollegeId,
    Guid TransportVehicleId,
    string MaintenanceType,
    string? ServiceVendor,
    DateOnly ScheduledDate,
    decimal CostAmount,
    string? Notes);

public sealed record UpdateMaintenanceStatusRequest(
    Guid? CollegeId,
    MaintenanceStatus Status,
    DateOnly? CompletedDate,
    decimal? FinalCost,
    string? Notes);

public sealed record TransportTripScheduleDto(
    Guid Id,
    Guid TransportRouteId,
    string RouteName,
    Guid TransportVehicleId,
    string VehicleCode,
    Guid? TransportDriverId,
    string? DriverName,
    string TripCode,
    TripDirection Direction,
    TimeOnly DepartureTime,
    TimeOnly ArrivalTime,
    string DaysOfWeekCsv,
    bool IsActive);

public sealed record CreateTransportTripRequest(
    Guid? CollegeId,
    Guid TransportRouteId,
    Guid TransportVehicleId,
    Guid? TransportDriverId,
    string TripCode,
    TripDirection Direction,
    TimeOnly DepartureTime,
    TimeOnly ArrivalTime,
    string? DaysOfWeekCsv);

public sealed record GpsTelemetryPingRequest(
    Guid? CollegeId,
    Guid TransportVehicleId,
    decimal Latitude,
    decimal Longitude,
    decimal SpeedKmh);

public sealed record GpsVehicleTelemetryDto(
    Guid VehicleId,
    string RegistrationNumber,
    string VehicleCode,
    string? GpsDeviceId,
    decimal? Latitude,
    decimal? Longitude,
    decimal? SpeedKmh,
    DateTimeOffset? LastPingAtUtc,
    string GatewayProvider);

public sealed record TransportReportDto(
    string CollegeName,
    int TotalVehicles,
    int ActiveVehicles,
    int TotalDrivers,
    int TotalRoutes,
    int ActiveStudentPasses,
    int OpenMaintenanceCount,
    int ScheduledTripsCount,
    decimal MonthlyTransportFeeTotal,
    IReadOnlyList<TransportRouteDto> Routes);
