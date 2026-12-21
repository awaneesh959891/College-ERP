using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Campus;

public sealed class TransportDriver : AuditableEntity<Guid>, ITenantEntity
{
    private TransportDriver() { }

    public Guid TenantId { get; private set; }
    public string EmployeeCode { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PhoneNumber { get; private set; } = string.Empty;
    public string LicenseNumber { get; private set; } = string.Empty;
    public DateOnly LicenseExpiryDate { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TransportDriver Create(
        Guid tenantId,
        string employeeCode,
        string fullName,
        string phoneNumber,
        string licenseNumber,
        DateOnly licenseExpiryDate) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        EmployeeCode = employeeCode.Trim().ToUpperInvariant(),
        FullName = fullName.Trim(),
        PhoneNumber = phoneNumber.Trim(),
        LicenseNumber = licenseNumber.Trim().ToUpperInvariant(),
        LicenseExpiryDate = licenseExpiryDate,
        IsActive = true
    };
}

public sealed class TransportVehicle : AuditableEntity<Guid>, ITenantEntity
{
    private TransportVehicle() { }

    public Guid TenantId { get; private set; }
    public string RegistrationNumber { get; private set; } = string.Empty;
    public string VehicleCode { get; private set; } = string.Empty;
    public string ModelName { get; private set; } = string.Empty;
    public int SeatingCapacity { get; private set; } = 40;
    public Guid? PrimaryDriverId { get; private set; }
    public string? GpsDeviceId { get; private set; }
    public decimal? LastLatitude { get; private set; }
    public decimal? LastLongitude { get; private set; }
    public decimal? LastSpeedKmh { get; private set; }
    public DateTimeOffset? LastGpsPingAtUtc { get; private set; }
    public VehicleStatus Status { get; private set; } = VehicleStatus.Active;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TransportVehicle Create(
        Guid tenantId,
        string registrationNumber,
        string vehicleCode,
        string modelName,
        int seatingCapacity,
        Guid? primaryDriverId,
        string? gpsDeviceId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        RegistrationNumber = registrationNumber.Trim().ToUpperInvariant(),
        VehicleCode = vehicleCode.Trim().ToUpperInvariant(),
        ModelName = modelName.Trim(),
        SeatingCapacity = Math.Clamp(seatingCapacity, 4, 120),
        PrimaryDriverId = primaryDriverId,
        GpsDeviceId = string.IsNullOrWhiteSpace(gpsDeviceId) ? null : gpsDeviceId.Trim(),
        Status = VehicleStatus.Active
    };

    public void UpdateGpsTelemetry(decimal latitude, decimal longitude, decimal speedKmh, DateTimeOffset pingAtUtc)
    {
        LastLatitude = Math.Round(latitude, 6, MidpointRounding.AwayFromZero);
        LastLongitude = Math.Round(longitude, 6, MidpointRounding.AwayFromZero);
        LastSpeedKmh = Math.Max(0m, Math.Round(speedKmh, 2, MidpointRounding.AwayFromZero));
        LastGpsPingAtUtc = pingAtUtc;
    }

    public void SetStatus(VehicleStatus status) => Status = status;
}

public sealed class TransportRoute : AuditableEntity<Guid>, ITenantEntity
{
    private TransportRoute() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid? VehicleId { get; private set; }
    public Guid? DriverId { get; private set; }
    public string StartPoint { get; private set; } = string.Empty;
    public string EndPoint { get; private set; } = string.Empty;
    public decimal MonthlyFeeAmount { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TransportRoute Create(
        Guid tenantId,
        string code,
        string name,
        Guid? vehicleId,
        Guid? driverId,
        string startPoint,
        string endPoint,
        decimal monthlyFeeAmount) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        VehicleId = vehicleId,
        DriverId = driverId,
        StartPoint = startPoint.Trim(),
        EndPoint = endPoint.Trim(),
        MonthlyFeeAmount = Math.Max(0m, Math.Round(monthlyFeeAmount, 2, MidpointRounding.AwayFromZero)),
        IsActive = true
    };
}

public sealed class TransportStop : AuditableEntity<Guid>, ITenantEntity
{
    private TransportStop() { }

    public Guid TenantId { get; private set; }
    public Guid TransportRouteId { get; private set; }
    public string StopName { get; private set; } = string.Empty;
    public int StopOrder { get; private set; }
    public TimeOnly MorningPickupTime { get; private set; }
    public TimeOnly EveningDropTime { get; private set; }
    public decimal? RouteDistanceKm { get; private set; }
    public decimal? OverrideMonthlyFee { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TransportStop Create(
        Guid tenantId,
        Guid routeId,
        string stopName,
        int stopOrder,
        TimeOnly morningPickupTime,
        TimeOnly eveningDropTime,
        decimal? routeDistanceKm,
        decimal? overrideMonthlyFee) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TransportRouteId = routeId,
        StopName = stopName.Trim(),
        StopOrder = Math.Max(1, stopOrder),
        MorningPickupTime = morningPickupTime,
        EveningDropTime = eveningDropTime,
        RouteDistanceKm = routeDistanceKm,
        OverrideMonthlyFee = overrideMonthlyFee.HasValue ? Math.Max(0m, Math.Round(overrideMonthlyFee.Value, 2, MidpointRounding.AwayFromZero)) : null
    };
}

public sealed class TransportStudentAssignment : AuditableEntity<Guid>, ITenantEntity
{
    private TransportStudentAssignment() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid TransportRouteId { get; private set; }
    public Guid TransportStopId { get; private set; }
    public string PassNumber { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public decimal MonthlyFeeAmount { get; private set; }
    public string FeeStatus { get; private set; } = "Pending";
    public TransportAssignmentStatus Status { get; private set; } = TransportAssignmentStatus.Active;
    public Guid? SyncedStudentFeeItemId { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TransportStudentAssignment Create(
        Guid tenantId,
        Guid studentId,
        Guid routeId,
        Guid stopId,
        string passNumber,
        DateOnly startDate,
        decimal monthlyFeeAmount,
        Guid? syncedStudentFeeItemId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        TransportRouteId = routeId,
        TransportStopId = stopId,
        PassNumber = passNumber.Trim().ToUpperInvariant(),
        StartDate = startDate,
        MonthlyFeeAmount = Math.Max(0m, Math.Round(monthlyFeeAmount, 2, MidpointRounding.AwayFromZero)),
        FeeStatus = "Pending",
        Status = TransportAssignmentStatus.Active,
        SyncedStudentFeeItemId = syncedStudentFeeItemId
    };

    public void EndAssignment(DateOnly endDate)
    {
        if (Status != TransportAssignmentStatus.Active)
        {
            throw new InvalidOperationException("Only active transport assignments can be ended.");
        }
        EndDate = endDate;
        Status = TransportAssignmentStatus.Ended;
    }
}

public sealed class TransportVehicleMaintenance : AuditableEntity<Guid>, ITenantEntity
{
    private TransportVehicleMaintenance() { }

    public Guid TenantId { get; private set; }
    public Guid TransportVehicleId { get; private set; }
    public string MaintenanceType { get; private set; } = string.Empty;
    public string? ServiceVendor { get; private set; }
    public DateOnly ScheduledDate { get; private set; }
    public DateOnly? CompletedDate { get; private set; }
    public decimal CostAmount { get; private set; }
    public MaintenanceStatus Status { get; private set; } = MaintenanceStatus.Scheduled;
    public string? Notes { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TransportVehicleMaintenance Create(
        Guid tenantId,
        Guid vehicleId,
        string maintenanceType,
        string? serviceVendor,
        DateOnly scheduledDate,
        decimal costAmount,
        string? notes) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TransportVehicleId = vehicleId,
        MaintenanceType = maintenanceType.Trim(),
        ServiceVendor = string.IsNullOrWhiteSpace(serviceVendor) ? null : serviceVendor.Trim(),
        ScheduledDate = scheduledDate,
        CostAmount = Math.Max(0m, Math.Round(costAmount, 2, MidpointRounding.AwayFromZero)),
        Status = MaintenanceStatus.Scheduled,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
    };

    public void UpdateStatus(MaintenanceStatus status, DateOnly? completedDate, decimal? finalCost, string? notes)
    {
        Status = status;
        if (completedDate.HasValue) CompletedDate = completedDate.Value;
        if (finalCost.HasValue) CostAmount = Math.Max(0m, Math.Round(finalCost.Value, 2, MidpointRounding.AwayFromZero));
        if (!string.IsNullOrWhiteSpace(notes)) Notes = notes.Trim();
    }
}

public sealed class TransportTripSchedule : AuditableEntity<Guid>, ITenantEntity
{
    private TransportTripSchedule() { }

    public Guid TenantId { get; private set; }
    public Guid TransportRouteId { get; private set; }
    public Guid TransportVehicleId { get; private set; }
    public Guid? TransportDriverId { get; private set; }
    public string TripCode { get; private set; } = string.Empty;
    public TripDirection Direction { get; private set; } = TripDirection.InboundToCampus;
    public TimeOnly DepartureTime { get; private set; }
    public TimeOnly ArrivalTime { get; private set; }
    public string DaysOfWeekCsv { get; private set; } = "Mon,Tue,Wed,Thu,Fri";
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TransportTripSchedule Create(
        Guid tenantId,
        Guid routeId,
        Guid vehicleId,
        Guid? driverId,
        string tripCode,
        TripDirection direction,
        TimeOnly departureTime,
        TimeOnly arrivalTime,
        string? daysOfWeekCsv) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        TransportRouteId = routeId,
        TransportVehicleId = vehicleId,
        TransportDriverId = driverId,
        TripCode = tripCode.Trim().ToUpperInvariant(),
        Direction = direction,
        DepartureTime = departureTime,
        ArrivalTime = arrivalTime,
        DaysOfWeekCsv = string.IsNullOrWhiteSpace(daysOfWeekCsv) ? "Mon,Tue,Wed,Thu,Fri" : daysOfWeekCsv.Trim(),
        IsActive = true
    };
}
