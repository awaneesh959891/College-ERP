using CollegeERP.Domain.Campus;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CollegeERP.Infrastructure.Persistence.Configurations.CampusOps;

internal sealed class LibraryBookConfiguration : IEntityTypeConfiguration<LibraryBook>
{
    public void Configure(EntityTypeBuilder<LibraryBook> builder)
    {
        builder.ToTable("LibraryBooks", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Isbn).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Author).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Publisher).HasMaxLength(160);
        builder.Property(x => x.Category).HasMaxLength(80).IsRequired();
        builder.Property(x => x.ShelfLocation).HasMaxLength(64);
        builder.Property(x => x.DailyPenaltyRate).HasPrecision(10, 2);
        builder.HasIndex(x => new { x.TenantId, x.Isbn }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class LibraryBookCopyConfiguration : IEntityTypeConfiguration<LibraryBookCopy>
{
    public void Configure(EntityTypeBuilder<LibraryBookCopy> builder)
    {
        builder.ToTable("LibraryBookCopies", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AccessionNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.Barcode).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Condition).HasMaxLength(48).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Barcode }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<LibraryBook>().WithMany().HasForeignKey(x => x.LibraryBookId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LibraryBookIssueConfiguration : IEntityTypeConfiguration<LibraryBookIssue>
{
    public void Configure(EntityTypeBuilder<LibraryBookIssue> builder)
    {
        builder.ToTable("LibraryBookIssues", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.IssueNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.PenaltyAmount).HasPrecision(18, 2);
        builder.Property(x => x.IssuedBy).HasMaxLength(160).IsRequired();
        builder.Property(x => x.ReturnedTo).HasMaxLength(160);
        builder.Property(x => x.Remarks).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.IssueNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<LibraryBook>().WithMany().HasForeignKey(x => x.LibraryBookId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<LibraryBookCopy>().WithMany().HasForeignKey(x => x.LibraryBookCopyId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class LibraryBookReservationConfiguration : IEntityTypeConfiguration<LibraryBookReservation>
{
    public void Configure(EntityTypeBuilder<LibraryBookReservation> builder)
    {
        builder.ToTable("LibraryBookReservations", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ReservationNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.ReservationNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<LibraryBook>().WithMany().HasForeignKey(x => x.LibraryBookId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HostelBuildingConfiguration : IEntityTypeConfiguration<HostelBuilding>
{
    public void Configure(EntityTypeBuilder<HostelBuilding> builder)
    {
        builder.ToTable("HostelBuildings", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.WardenName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.WardenPhone).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class HostelRoomConfiguration : IEntityTypeConfiguration<HostelRoom>
{
    public void Configure(EntityTypeBuilder<HostelRoom> builder)
    {
        builder.ToTable("HostelRooms", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RoomNumber).HasMaxLength(32).IsRequired();
        builder.Property(x => x.MonthlyFeeAmount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.TenantId, x.HostelBuildingId, x.RoomNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(x => x.HostelBuildingId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HostelBedConfiguration : IEntityTypeConfiguration<HostelBed>
{
    public void Configure(EntityTypeBuilder<HostelBed> builder)
    {
        builder.ToTable("HostelBeds", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BedCode).HasMaxLength(24).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.HostelRoomId, x.BedCode }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(x => x.HostelBuildingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelRoom>().WithMany().HasForeignKey(x => x.HostelRoomId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HostelAllocationConfiguration : IEntityTypeConfiguration<HostelAllocation>
{
    public void Configure(EntityTypeBuilder<HostelAllocation> builder)
    {
        builder.ToTable("HostelAllocations", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AllocationNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.MonthlyFeeAmount).HasPrecision(18, 2);
        builder.Property(x => x.FeeStatus).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Remarks).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.AllocationNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(x => x.HostelBuildingId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelRoom>().WithMany().HasForeignKey(x => x.HostelRoomId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<HostelBed>().WithMany().HasForeignKey(x => x.HostelBedId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HostelVisitorLogConfiguration : IEntityTypeConfiguration<HostelVisitorLog>
{
    public void Configure(EntityTypeBuilder<HostelVisitorLog> builder)
    {
        builder.ToTable("HostelVisitorLogs", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.VisitorName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Relationship).HasMaxLength(64).IsRequired();
        builder.Property(x => x.VisitorPhone).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Purpose).HasMaxLength(256).IsRequired();
        builder.Property(x => x.RecordedBy).HasMaxLength(160).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.HostelBuildingId, x.CheckedInAtUtc });

        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(x => x.HostelBuildingId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HostelComplaintConfiguration : IEntityTypeConfiguration<HostelComplaint>
{
    public void Configure(EntityTypeBuilder<HostelComplaint> builder)
    {
        builder.ToTable("HostelComplaints", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ComplaintNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.Category).HasMaxLength(64).IsRequired();
        builder.Property(x => x.Title).HasMaxLength(180).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.ResolutionNotes).HasMaxLength(1000);
        builder.Property(x => x.ResolvedBy).HasMaxLength(160);
        builder.HasIndex(x => new { x.TenantId, x.ComplaintNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(x => x.HostelBuildingId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class HostelMovementLogConfiguration : IEntityTypeConfiguration<HostelMovementLog>
{
    public void Configure(EntityTypeBuilder<HostelMovementLog> builder)
    {
        builder.ToTable("HostelMovementLogs", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Notes).HasMaxLength(512);
        builder.Property(x => x.RecordedBy).HasMaxLength(160).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.HostelBuildingId, x.RecordedAtUtc });

        builder.HasOne<HostelBuilding>().WithMany().HasForeignKey(x => x.HostelBuildingId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransportDriverConfiguration : IEntityTypeConfiguration<TransportDriver>
{
    public void Configure(EntityTypeBuilder<TransportDriver> builder)
    {
        builder.ToTable("TransportDrivers", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EmployeeCode).HasMaxLength(32).IsRequired();
        builder.Property(x => x.FullName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.PhoneNumber).HasMaxLength(32).IsRequired();
        builder.Property(x => x.LicenseNumber).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.EmployeeCode }).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}

internal sealed class TransportVehicleConfiguration : IEntityTypeConfiguration<TransportVehicle>
{
    public void Configure(EntityTypeBuilder<TransportVehicle> builder)
    {
        builder.ToTable("TransportVehicles", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RegistrationNumber).HasMaxLength(32).IsRequired();
        builder.Property(x => x.VehicleCode).HasMaxLength(32).IsRequired();
        builder.Property(x => x.ModelName).HasMaxLength(120).IsRequired();
        builder.Property(x => x.GpsDeviceId).HasMaxLength(64);
        builder.Property(x => x.LastLatitude).HasPrecision(9, 6);
        builder.Property(x => x.LastLongitude).HasPrecision(9, 6);
        builder.Property(x => x.LastSpeedKmh).HasPrecision(6, 2);
        builder.HasIndex(x => new { x.TenantId, x.RegistrationNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<TransportDriver>().WithMany().HasForeignKey(x => x.PrimaryDriverId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransportRouteConfiguration : IEntityTypeConfiguration<TransportRoute>
{
    public void Configure(EntityTypeBuilder<TransportRoute> builder)
    {
        builder.ToTable("TransportRoutes", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.StartPoint).HasMaxLength(120).IsRequired();
        builder.Property(x => x.EndPoint).HasMaxLength(120).IsRequired();
        builder.Property(x => x.MonthlyFeeAmount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<TransportVehicle>().WithMany().HasForeignKey(x => x.VehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TransportDriver>().WithMany().HasForeignKey(x => x.DriverId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransportStopConfiguration : IEntityTypeConfiguration<TransportStop>
{
    public void Configure(EntityTypeBuilder<TransportStop> builder)
    {
        builder.ToTable("TransportStops", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.StopName).HasMaxLength(160).IsRequired();
        builder.Property(x => x.RouteDistanceKm).HasPrecision(8, 2);
        builder.Property(x => x.OverrideMonthlyFee).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.TenantId, x.TransportRouteId, x.StopOrder }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<TransportRoute>().WithMany().HasForeignKey(x => x.TransportRouteId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransportStudentAssignmentConfiguration : IEntityTypeConfiguration<TransportStudentAssignment>
{
    public void Configure(EntityTypeBuilder<TransportStudentAssignment> builder)
    {
        builder.ToTable("TransportStudentAssignments", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PassNumber).HasMaxLength(48).IsRequired();
        builder.Property(x => x.FeeStatus).HasMaxLength(32).IsRequired();
        builder.Property(x => x.MonthlyFeeAmount).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.TenantId, x.PassNumber }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<TransportRoute>().WithMany().HasForeignKey(x => x.TransportRouteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TransportStop>().WithMany().HasForeignKey(x => x.TransportStopId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransportVehicleMaintenanceConfiguration : IEntityTypeConfiguration<TransportVehicleMaintenance>
{
    public void Configure(EntityTypeBuilder<TransportVehicleMaintenance> builder)
    {
        builder.ToTable("TransportVehicleMaintenances", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.MaintenanceType).HasMaxLength(120).IsRequired();
        builder.Property(x => x.ServiceVendor).HasMaxLength(160);
        builder.Property(x => x.CostAmount).HasPrecision(18, 2);
        builder.Property(x => x.Notes).HasMaxLength(512);
        builder.HasIndex(x => new { x.TenantId, x.TransportVehicleId, x.ScheduledDate });

        builder.HasOne<TransportVehicle>().WithMany().HasForeignKey(x => x.TransportVehicleId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class TransportTripScheduleConfiguration : IEntityTypeConfiguration<TransportTripSchedule>
{
    public void Configure(EntityTypeBuilder<TransportTripSchedule> builder)
    {
        builder.ToTable("TransportTripSchedules", "campus");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TripCode).HasMaxLength(48).IsRequired();
        builder.Property(x => x.DaysOfWeekCsv).HasMaxLength(64).IsRequired();
        builder.HasIndex(x => new { x.TenantId, x.TripCode }).IsUnique().HasFilter("[IsDeleted] = 0");

        builder.HasOne<TransportRoute>().WithMany().HasForeignKey(x => x.TransportRouteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TransportVehicle>().WithMany().HasForeignKey(x => x.TransportVehicleId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TransportDriver>().WithMany().HasForeignKey(x => x.TransportDriverId).OnDelete(DeleteBehavior.Restrict);
    }
}
