using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Campus.Dtos;

namespace CollegeERP.Application.Campus.Abstractions;

public interface ILibraryService
{
    Task<IReadOnlyList<LibraryBookDto>> GetBooksAsync(Guid? collegeId, string? search, CancellationToken cancellationToken = default);
    Task<LibraryBookDto> CreateBookAsync(CreateLibraryBookRequest request, CancellationToken cancellationToken = default);
    Task<LibraryBookCopyDto> GetCopyByBarcodeAsync(string barcode, Guid? collegeId, CancellationToken cancellationToken = default);
    Task<LibraryBookCopyDto> AddBookCopyAsync(Guid bookId, AddBookCopyRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LibraryBookIssueDto>> GetIssuesAsync(Guid? collegeId, Guid? studentId, bool activeOnly, CancellationToken cancellationToken = default);
    Task<LibraryBookIssueDto> IssueBookAsync(IssueBookRequest request, CancellationToken cancellationToken = default);
    Task<LibraryBookIssueDto> RenewBookIssueAsync(Guid issueId, RenewBookIssueRequest request, CancellationToken cancellationToken = default);
    Task<LibraryBookIssueDto> ReturnBookIssueAsync(Guid issueId, ReturnBookIssueRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<LibraryBookReservationDto>> GetReservationsAsync(Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<LibraryBookReservationDto> CreateReservationAsync(CreateBookReservationRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<LibraryBookReservationDto> CancelReservationAsync(Guid reservationId, Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);

    Task<LibraryReportDto> GetReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}

public interface IHostelService
{
    Task<IReadOnlyList<HostelBuildingDto>> GetBuildingsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<HostelBuildingDto> CreateBuildingAsync(CreateHostelBuildingRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HostelRoomDto>> GetRoomsAsync(Guid? collegeId, Guid? buildingId, CancellationToken cancellationToken = default);
    Task<HostelRoomDto> CreateRoomAsync(CreateHostelRoomRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<HostelBedDto>> GetRoomBedsAsync(Guid roomId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HostelAllocationDto>> GetAllocationsAsync(Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<HostelAllocationDto> AllocateBedAsync(AllocateHostelBedRequest request, CancellationToken cancellationToken = default);
    Task<HostelAllocationDto> CheckOutAllocationAsync(Guid allocationId, CheckoutHostelAllocationRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HostelVisitorLogDto>> GetVisitorsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<HostelVisitorLogDto> RecordVisitorAsync(CreateHostelVisitorRequest request, CancellationToken cancellationToken = default);
    Task<HostelVisitorLogDto> CheckOutVisitorAsync(Guid visitorId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HostelMovementLogDto>> GetMovementLogsAsync(Guid? collegeId, Guid? studentId, CancellationToken cancellationToken = default);
    Task<HostelMovementLogDto> RecordMovementAsync(RecordHostelMovementRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<HostelComplaintDto>> GetComplaintsAsync(Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<HostelComplaintDto> CreateComplaintAsync(CreateHostelComplaintRequest request, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<HostelComplaintDto> ResolveComplaintAsync(Guid complaintId, ResolveHostelComplaintRequest request, CancellationToken cancellationToken = default);

    Task<HostelReportDto> GetReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}

/// <summary>Replaceable GPS integration interface for college transport fleets.</summary>
public interface ITransportGpsGateway
{
    string ProviderName { get; }

    Task<GpsVehicleTelemetryDto> IngestTelemetryPingAsync(
        Guid tenantId,
        GpsTelemetryPingRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<GpsVehicleTelemetryDto>> GetLiveFleetTelemetryAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);
}

public interface ITransportService
{
    Task<IReadOnlyList<TransportDriverDto>> GetDriversAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TransportDriverDto> CreateDriverAsync(CreateTransportDriverRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TransportVehicleDto>> GetVehiclesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TransportVehicleDto> CreateVehicleAsync(CreateTransportVehicleRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TransportRouteDto>> GetRoutesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TransportRouteDto> CreateRouteAsync(CreateTransportRouteRequest request, CancellationToken cancellationToken = default);
    Task<TransportStopDto> AddStopAsync(Guid routeId, CreateTransportStopRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TransportStudentAssignmentDto>> GetAssignmentsAsync(Guid? collegeId, bool enforceSelfStudentScope, CancellationToken cancellationToken = default);
    Task<TransportStudentAssignmentDto> AssignStudentAsync(AssignStudentTransportRequest request, CancellationToken cancellationToken = default);
    Task<TransportStudentAssignmentDto> EndAssignmentAsync(Guid assignmentId, Guid? collegeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TransportVehicleMaintenanceDto>> GetMaintenancesAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TransportVehicleMaintenanceDto> CreateMaintenanceAsync(CreateVehicleMaintenanceRequest request, CancellationToken cancellationToken = default);
    Task<TransportVehicleMaintenanceDto> UpdateMaintenanceStatusAsync(Guid maintenanceId, UpdateMaintenanceStatusRequest request, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TransportTripScheduleDto>> GetTripsAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<TransportTripScheduleDto> CreateTripAsync(CreateTransportTripRequest request, CancellationToken cancellationToken = default);

    Task<GpsVehicleTelemetryDto> PushGpsTelemetryAsync(GpsTelemetryPingRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<GpsVehicleTelemetryDto>> GetLiveFleetTelemetryAsync(Guid? collegeId, CancellationToken cancellationToken = default);

    Task<TransportReportDto> GetReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
    Task<ExcelExportFileDto> ExportReportAsync(Guid? collegeId, CancellationToken cancellationToken = default);
}
