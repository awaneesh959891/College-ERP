using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Campus.Abstractions;
using CollegeERP.Application.Campus.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Campus;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Lms.Services;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Timetable.Services;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.CampusOps.Services;

internal sealed class DefaultTransportGpsGateway(
    CollegeErpDbContext dbContext,
    IDateTimeProvider dateTimeProvider) : ITransportGpsGateway
{
    public string ProviderName => "InternalTelemetryGateway";

    public async Task<GpsVehicleTelemetryDto> IngestTelemetryPingAsync(
        Guid tenantId,
        GpsTelemetryPingRequest request,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await dbContext.TransportVehicles
            .FirstOrDefaultAsync(v => v.TenantId == tenantId && v.Id == request.TransportVehicleId, cancellationToken)
            ?? throw new NotFoundException(nameof(TransportVehicle), request.TransportVehicleId);

        var now = dateTimeProvider.UtcNow;
        vehicle.UpdateGpsTelemetry(request.Latitude, request.Longitude, request.SpeedKmh, now);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new GpsVehicleTelemetryDto(
            vehicle.Id,
            vehicle.RegistrationNumber,
            vehicle.VehicleCode,
            vehicle.GpsDeviceId,
            vehicle.LastLatitude,
            vehicle.LastLongitude,
            vehicle.LastSpeedKmh,
            vehicle.LastGpsPingAtUtc,
            ProviderName);
    }

    public async Task<IReadOnlyList<GpsVehicleTelemetryDto>> GetLiveFleetTelemetryAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var vehicles = await dbContext.TransportVehicles.AsNoTracking()
            .Where(v => v.TenantId == tenantId && v.Status == VehicleStatus.Active)
            .OrderBy(v => v.VehicleCode)
            .ToListAsync(cancellationToken);

        return vehicles.Select(v => new GpsVehicleTelemetryDto(
            v.Id, v.RegistrationNumber, v.VehicleCode, v.GpsDeviceId,
            v.LastLatitude, v.LastLongitude, v.LastSpeedKmh, v.LastGpsPingAtUtc, ProviderName)).ToList();
    }
}

internal sealed class TransportService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger,
    ITransportGpsGateway gpsGateway) : ITransportService
{
    public async Task<IReadOnlyList<TransportDriverDto>> GetDriversAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await dbContext.TransportDrivers.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .OrderBy(d => d.FullName)
            .Select(d => new TransportDriverDto(d.Id, d.EmployeeCode, d.FullName, d.PhoneNumber, d.LicenseNumber, d.LicenseExpiryDate, d.IsActive))
            .ToListAsync(cancellationToken);
    }

    public async Task<TransportDriverDto> CreateDriverAsync(
        CreateTransportDriverRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.EmployeeCode.Trim().ToUpperInvariant();
        if (await dbContext.TransportDrivers.AnyAsync(d => d.TenantId == tenantId && d.EmployeeCode == code, cancellationToken))
        {
            throw new ConflictException($"Driver code '{code}' already exists.");
        }

        var driver = TransportDriver.Create(tenantId, code, request.FullName, request.PhoneNumber, request.LicenseNumber, request.LicenseExpiryDate);
        dbContext.TransportDrivers.Add(driver);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new TransportDriverDto(driver.Id, driver.EmployeeCode, driver.FullName, driver.PhoneNumber, driver.LicenseNumber, driver.LicenseExpiryDate, driver.IsActive);
    }

    public async Task<IReadOnlyList<TransportVehicleDto>> GetVehiclesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var vehicles = await dbContext.TransportVehicles.AsNoTracking().Where(v => v.TenantId == tenantId).OrderBy(v => v.VehicleCode).ToListAsync(cancellationToken);
        var drivers = await dbContext.TransportDrivers.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.FullName, cancellationToken);

        return vehicles.Select(v => new TransportVehicleDto(
            v.Id, v.RegistrationNumber, v.VehicleCode, v.ModelName, v.SeatingCapacity,
            v.PrimaryDriverId, v.PrimaryDriverId.HasValue ? drivers.GetValueOrDefault(v.PrimaryDriverId.Value) : null,
            v.GpsDeviceId, v.LastLatitude, v.LastLongitude, v.LastSpeedKmh, v.LastGpsPingAtUtc, v.Status)).ToList();
    }

    public async Task<TransportVehicleDto> CreateVehicleAsync(
        CreateTransportVehicleRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var reg = request.RegistrationNumber.Trim().ToUpperInvariant();
        if (await dbContext.TransportVehicles.AnyAsync(v => v.TenantId == tenantId && v.RegistrationNumber == reg, cancellationToken))
        {
            throw new ConflictException($"Vehicle registration '{reg}' already exists.");
        }

        string? driverName = null;
        if (request.PrimaryDriverId.HasValue)
        {
            driverName = await dbContext.TransportDrivers.AsNoTracking()
                .Where(d => d.TenantId == tenantId && d.Id == request.PrimaryDriverId.Value)
                .Select(d => d.FullName)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException(nameof(TransportDriver), request.PrimaryDriverId.Value);
        }

        var vehicle = TransportVehicle.Create(tenantId, reg, request.VehicleCode, request.ModelName, request.SeatingCapacity, request.PrimaryDriverId, request.GpsDeviceId);
        dbContext.TransportVehicles.Add(vehicle);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new TransportVehicleDto(
            vehicle.Id, vehicle.RegistrationNumber, vehicle.VehicleCode, vehicle.ModelName, vehicle.SeatingCapacity,
            vehicle.PrimaryDriverId, driverName, vehicle.GpsDeviceId, vehicle.LastLatitude, vehicle.LastLongitude,
            vehicle.LastSpeedKmh, vehicle.LastGpsPingAtUtc, vehicle.Status);
    }

    public async Task<IReadOnlyList<TransportRouteDto>> GetRoutesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var routes = await dbContext.TransportRoutes.AsNoTracking().Where(r => r.TenantId == tenantId).OrderBy(r => r.Code).ToListAsync(cancellationToken);
        return await MapRoutesAsync(tenantId, routes, cancellationToken);
    }

    public async Task<TransportRouteDto> CreateRouteAsync(
        CreateTransportRouteRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.TransportRoutes.AnyAsync(r => r.TenantId == tenantId && r.Code == code, cancellationToken))
        {
            throw new ConflictException($"Route code '{code}' already exists.");
        }

        var route = TransportRoute.Create(tenantId, code, request.Name, request.VehicleId, request.DriverId, request.StartPoint, request.EndPoint, request.MonthlyFeeAmount);
        dbContext.TransportRoutes.Add(route);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapRoutesAsync(tenantId, [route], cancellationToken))[0];
    }

    public async Task<TransportStopDto> AddStopAsync(
        Guid routeId,
        CreateTransportStopRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.TransportRoutes.AnyAsync(r => r.TenantId == tenantId && r.Id == routeId, cancellationToken))
        {
            throw new NotFoundException(nameof(TransportRoute), routeId);
        }

        var stop = TransportStop.Create(tenantId, routeId, request.StopName, request.StopOrder, request.MorningPickupTime, request.EveningDropTime, request.RouteDistanceKm, request.OverrideMonthlyFee);
        dbContext.TransportStops.Add(stop);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new TransportStopDto(stop.Id, stop.TransportRouteId, stop.StopName, stop.StopOrder, stop.MorningPickupTime, stop.EveningDropTime, stop.RouteDistanceKm, stop.OverrideMonthlyFee);
    }

    public async Task<IReadOnlyList<TransportStudentAssignmentDto>> GetAssignmentsAsync(
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.TransportStudentAssignments.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue) return [];
            query = query.Where(a => a.StudentId == sid.Value);
        }

        var rows = await query.OrderByDescending(a => a.StartDate).ToListAsync(cancellationToken);
        return await MapAssignmentsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<TransportStudentAssignmentDto> AssignStudentAsync(
        AssignStudentTransportRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        if (await dbContext.TransportStudentAssignments.AnyAsync(a => a.TenantId == tenantId && a.StudentId == student.Id && a.Status == TransportAssignmentStatus.Active, cancellationToken))
        {
            throw new ConflictException($"Student '{student.StudentIdNumber}' already has an active transport pass.");
        }

        var route = await dbContext.TransportRoutes.FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == request.TransportRouteId, cancellationToken)
            ?? throw new NotFoundException(nameof(TransportRoute), request.TransportRouteId);
        var stop = await dbContext.TransportStops.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.TransportStopId && s.TransportRouteId == route.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(TransportStop), request.TransportStopId);

        var vehicle = route.VehicleId.HasValue
            ? await dbContext.TransportVehicles.AsNoTracking().FirstOrDefaultAsync(v => v.TenantId == tenantId && v.Id == route.VehicleId.Value, cancellationToken)
            : null;
        var driver = route.DriverId.HasValue
            ? await dbContext.TransportDrivers.AsNoTracking().FirstOrDefaultAsync(d => d.TenantId == tenantId && d.Id == route.DriverId.Value, cancellationToken)
            : null;

        var now = dateTimeProvider.UtcNow;
        var today = request.StartDate ?? DateOnly.FromDateTime(now.UtcDateTime);
        var fee = stop.OverrideMonthlyFee ?? route.MonthlyFeeAmount;
        var seq = await dbContext.TransportStudentAssignments.IgnoreQueryFilters().CountAsync(a => a.TenantId == tenantId, cancellationToken) + 1;
        var passNo = $"TRN-{now:yyyyMM}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        Guid? feeItemId = null;
        if (fee > 0m)
        {
            var feeItem = StudentFeeItem.Create(
                tenantId, student.Id, student.AcademicYearId, student.CurrentSemesterId,
                $"TRN-{passNo}", $"Campus Transport Pass ({route.Name} - {stop.StopName})",
                "Transport", fee, "INR", today.AddDays(15));
            dbContext.StudentFeeItems.Add(feeItem);
            feeItemId = feeItem.Id;
        }

        var assignment = TransportStudentAssignment.Create(tenantId, student.Id, route.Id, stop.Id, passNo, today, fee, feeItemId);
        dbContext.TransportStudentAssignments.Add(assignment);

        // Sync SIS Student campus services preserving hostel fields
        student.UpdateCampusServices(
            student.IsHostelResident, student.HostelBlockName, student.HostelRoomNumber, student.HostelBedNumber,
            student.HostelWardenName, student.HostelWardenPhone, student.HostelFeeStatus,
            true, route.Name, vehicle?.RegistrationNumber ?? vehicle?.VehicleCode, stop.StopName,
            stop.MorningPickupTime.ToString("HH:mm"), driver?.FullName, driver?.PhoneNumber, passNo);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("campus.transport.assigned", nameof(TransportStudentAssignment), assignment.Id.ToString(), new { passNo, student.StudentIdNumber, route.Code }, tenantId, cancellationToken: cancellationToken);

        return (await MapAssignmentsAsync(tenantId, [assignment], cancellationToken))[0];
    }

    public async Task<TransportStudentAssignmentDto> EndAssignmentAsync(
        Guid assignmentId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var assignment = await dbContext.TransportStudentAssignments.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == assignmentId, cancellationToken)
            ?? throw new NotFoundException(nameof(TransportStudentAssignment), assignmentId);

        var today = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
        assignment.EndAssignment(today);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == assignment.StudentId, cancellationToken);
        student?.UpdateCampusServices(
            student.IsHostelResident, student.HostelBlockName, student.HostelRoomNumber, student.HostelBedNumber,
            student.HostelWardenName, student.HostelWardenPhone, student.HostelFeeStatus,
            false, null, null, null, null, null, null, null);

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapAssignmentsAsync(tenantId, [assignment], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<TransportVehicleMaintenanceDto>> GetMaintenancesAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rows = await dbContext.TransportVehicleMaintenances.AsNoTracking().Where(m => m.TenantId == tenantId).OrderByDescending(m => m.ScheduledDate).ToListAsync(cancellationToken);
        var vehicles = await dbContext.TransportVehicles.AsNoTracking().Where(v => v.TenantId == tenantId).ToDictionaryAsync(v => v.Id, v => v.RegistrationNumber, cancellationToken);

        return rows.Select(m => new TransportVehicleMaintenanceDto(
            m.Id, m.TransportVehicleId, vehicles.GetValueOrDefault(m.TransportVehicleId, "Vehicle"),
            m.MaintenanceType, m.ServiceVendor, m.ScheduledDate, m.CompletedDate, m.CostAmount, m.Status, m.Notes)).ToList();
    }

    public async Task<TransportVehicleMaintenanceDto> CreateMaintenanceAsync(
        CreateVehicleMaintenanceRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var vehicle = await dbContext.TransportVehicles.FirstOrDefaultAsync(v => v.TenantId == tenantId && v.Id == request.TransportVehicleId, cancellationToken)
            ?? throw new NotFoundException(nameof(TransportVehicle), request.TransportVehicleId);

        var entity = TransportVehicleMaintenance.Create(tenantId, vehicle.Id, request.MaintenanceType, request.ServiceVendor, request.ScheduledDate, request.CostAmount, request.Notes);
        dbContext.TransportVehicleMaintenances.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new TransportVehicleMaintenanceDto(entity.Id, entity.TransportVehicleId, vehicle.RegistrationNumber, entity.MaintenanceType, entity.ServiceVendor, entity.ScheduledDate, entity.CompletedDate, entity.CostAmount, entity.Status, entity.Notes);
    }

    public async Task<TransportVehicleMaintenanceDto> UpdateMaintenanceStatusAsync(
        Guid maintenanceId,
        UpdateMaintenanceStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.TransportVehicleMaintenances.FirstOrDefaultAsync(m => m.TenantId == tenantId && m.Id == maintenanceId, cancellationToken)
            ?? throw new NotFoundException(nameof(TransportVehicleMaintenance), maintenanceId);
        var vehicle = await dbContext.TransportVehicles.FirstAsync(v => v.TenantId == tenantId && v.Id == entity.TransportVehicleId, cancellationToken);

        entity.UpdateStatus(request.Status, request.CompletedDate, request.FinalCost, request.Notes);
        if (request.Status == MaintenanceStatus.InProgress)
        {
            vehicle.SetStatus(VehicleStatus.InMaintenance);
        }
        else if (request.Status == MaintenanceStatus.Completed)
        {
            vehicle.SetStatus(VehicleStatus.Active);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new TransportVehicleMaintenanceDto(entity.Id, entity.TransportVehicleId, vehicle.RegistrationNumber, entity.MaintenanceType, entity.ServiceVendor, entity.ScheduledDate, entity.CompletedDate, entity.CostAmount, entity.Status, entity.Notes);
    }

    public async Task<IReadOnlyList<TransportTripScheduleDto>> GetTripsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var trips = await dbContext.TransportTripSchedules.AsNoTracking().Where(t => t.TenantId == tenantId).OrderBy(t => t.DepartureTime).ToListAsync(cancellationToken);
        var routes = await dbContext.TransportRoutes.AsNoTracking().Where(r => r.TenantId == tenantId).ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);
        var vehicles = await dbContext.TransportVehicles.AsNoTracking().Where(v => v.TenantId == tenantId).ToDictionaryAsync(v => v.Id, v => v.VehicleCode, cancellationToken);
        var drivers = await dbContext.TransportDrivers.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.FullName, cancellationToken);

        return trips.Select(t => new TransportTripScheduleDto(
            t.Id, t.TransportRouteId, routes.GetValueOrDefault(t.TransportRouteId, "Route"),
            t.TransportVehicleId, vehicles.GetValueOrDefault(t.TransportVehicleId, "Bus"),
            t.TransportDriverId, t.TransportDriverId.HasValue ? drivers.GetValueOrDefault(t.TransportDriverId.Value) : null,
            t.TripCode, t.Direction, t.DepartureTime, t.ArrivalTime, t.DaysOfWeekCsv, t.IsActive)).ToList();
    }

    public async Task<TransportTripScheduleDto> CreateTripAsync(
        CreateTransportTripRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var route = await dbContext.TransportRoutes.AsNoTracking().FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == request.TransportRouteId, cancellationToken)
            ?? throw new NotFoundException(nameof(TransportRoute), request.TransportRouteId);
        var vehicle = await dbContext.TransportVehicles.AsNoTracking().FirstOrDefaultAsync(v => v.TenantId == tenantId && v.Id == request.TransportVehicleId, cancellationToken)
            ?? throw new NotFoundException(nameof(TransportVehicle), request.TransportVehicleId);

        var code = request.TripCode.Trim().ToUpperInvariant();
        if (await dbContext.TransportTripSchedules.AnyAsync(t => t.TenantId == tenantId && t.TripCode == code, cancellationToken))
        {
            throw new ConflictException($"Trip code '{code}' already exists.");
        }

        string? driverName = null;
        if (request.TransportDriverId.HasValue)
        {
            driverName = await dbContext.TransportDrivers.AsNoTracking().Where(d => d.TenantId == tenantId && d.Id == request.TransportDriverId.Value).Select(d => d.FullName).FirstOrDefaultAsync(cancellationToken);
        }

        var trip = TransportTripSchedule.Create(tenantId, route.Id, vehicle.Id, request.TransportDriverId, code, request.Direction, request.DepartureTime, request.ArrivalTime, request.DaysOfWeekCsv);
        dbContext.TransportTripSchedules.Add(trip);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new TransportTripScheduleDto(trip.Id, trip.TransportRouteId, route.Name, trip.TransportVehicleId, vehicle.VehicleCode, trip.TransportDriverId, driverName, trip.TripCode, trip.Direction, trip.DepartureTime, trip.ArrivalTime, trip.DaysOfWeekCsv, trip.IsActive);
    }

    public async Task<GpsVehicleTelemetryDto> PushGpsTelemetryAsync(
        GpsTelemetryPingRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await gpsGateway.IngestTelemetryPingAsync(tenantId, request, cancellationToken);
    }

    public async Task<IReadOnlyList<GpsVehicleTelemetryDto>> GetLiveFleetTelemetryAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await gpsGateway.GetLiveFleetTelemetryAsync(tenantId, cancellationToken);
    }

    public async Task<TransportReportDto> GetReportAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var vehicles = await dbContext.TransportVehicles.AsNoTracking().Where(v => v.TenantId == tenantId).ToListAsync(cancellationToken);
        var driversCount = await dbContext.TransportDrivers.AsNoTracking().CountAsync(d => d.TenantId == tenantId && d.IsActive, cancellationToken);
        var routes = await GetRoutesAsync(tenantId, cancellationToken);
        var activePasses = await dbContext.TransportStudentAssignments.AsNoTracking().Where(a => a.TenantId == tenantId && a.Status == TransportAssignmentStatus.Active).Select(a => a.MonthlyFeeAmount).ToListAsync(cancellationToken);
        var openMaint = await dbContext.TransportVehicleMaintenances.AsNoTracking().CountAsync(m => m.TenantId == tenantId && (m.Status == MaintenanceStatus.Scheduled || m.Status == MaintenanceStatus.InProgress), cancellationToken);
        var tripsCount = await dbContext.TransportTripSchedules.AsNoTracking().CountAsync(t => t.TenantId == tenantId && t.IsActive, cancellationToken);

        return new TransportReportDto(
            college?.Name ?? "CollegeERP Transport",
            vehicles.Count,
            vehicles.Count(v => v.Status == VehicleStatus.Active),
            driversCount,
            routes.Count,
            activePasses.Count,
            openMaint,
            tripsCount,
            activePasses.Sum(),
            routes);
    }

    public async Task<ExcelExportFileDto> ExportReportAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var report = await GetReportAsync(collegeId, cancellationToken);
        var headers = new[] { "Route Code", "Route Name", "Vehicle", "Driver", "Stops", "Assigned Students", "Monthly Fee" };
        var rows = report.Routes.Select(r => (IReadOnlyList<object?>)
        [
            r.Code, r.Name, r.VehicleCode ?? string.Empty, r.DriverName ?? string.Empty, r.Stops.Count, r.AssignedStudentsCount, r.MonthlyFeeAmount
        ]).ToList();

        return XlsxWorkbookBuilder.Build("transport-fleet-report.xlsx", "TransportRoutes", headers, rows);
    }

    private async Task<IReadOnlyList<TransportRouteDto>> MapRoutesAsync(
        Guid tenantId,
        IReadOnlyList<TransportRoute> routes,
        CancellationToken cancellationToken)
    {
        if (routes.Count == 0) return [];
        var rIds = routes.Select(r => r.Id).ToArray();
        var stops = await dbContext.TransportStops.AsNoTracking().Where(s => s.TenantId == tenantId && rIds.Contains(s.TransportRouteId)).OrderBy(s => s.StopOrder).ToListAsync(cancellationToken);
        var vehicles = await dbContext.TransportVehicles.AsNoTracking().Where(v => v.TenantId == tenantId).ToDictionaryAsync(v => v.Id, v => v.VehicleCode, cancellationToken);
        var drivers = await dbContext.TransportDrivers.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.FullName, cancellationToken);
        var activeAssignments = await dbContext.TransportStudentAssignments.AsNoTracking().Where(a => a.TenantId == tenantId && a.Status == TransportAssignmentStatus.Active).ToListAsync(cancellationToken);

        return routes.Select(r => new TransportRouteDto(
            r.Id, r.Code, r.Name,
            r.VehicleId, r.VehicleId.HasValue ? vehicles.GetValueOrDefault(r.VehicleId.Value) : null,
            r.DriverId, r.DriverId.HasValue ? drivers.GetValueOrDefault(r.DriverId.Value) : null,
            r.StartPoint, r.EndPoint, r.MonthlyFeeAmount, r.IsActive,
            activeAssignments.Count(a => a.TransportRouteId == r.Id),
            stops.Where(s => s.TransportRouteId == r.Id)
                .Select(s => new TransportStopDto(s.Id, s.TransportRouteId, s.StopName, s.StopOrder, s.MorningPickupTime, s.EveningDropTime, s.RouteDistanceKm, s.OverrideMonthlyFee))
                .ToList())).ToList();
    }

    private async Task<IReadOnlyList<TransportStudentAssignmentDto>> MapAssignmentsAsync(
        Guid tenantId,
        IReadOnlyList<TransportStudentAssignment> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var rIds = rows.Select(r => r.TransportRouteId).Distinct().ToArray();
        var sIds = rows.Select(r => r.TransportStopId).Distinct().ToArray();

        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var routes = await dbContext.TransportRoutes.AsNoTracking().Where(r => r.TenantId == tenantId && rIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);
        var stops = await dbContext.TransportStops.AsNoTracking().Where(s => s.TenantId == tenantId && sIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.StopName, cancellationToken);

        return rows.Select(a =>
        {
            students.TryGetValue(a.StudentId, out var st);
            return new TransportStudentAssignmentDto(
                a.Id, a.PassNumber, a.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                a.TransportRouteId, routes.GetValueOrDefault(a.TransportRouteId, "Route"),
                a.TransportStopId, stops.GetValueOrDefault(a.TransportStopId, "Stop"),
                a.StartDate, a.EndDate, a.MonthlyFeeAmount, a.FeeStatus, a.Status);
        }).ToList();
    }
}
