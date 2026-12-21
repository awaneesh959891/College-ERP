using CollegeERP.Domain.Campus;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Campus;

public sealed class CampusDomainTests
{
    [Fact]
    public void LibraryBookIssue_RenewAndLateReturn_EnforcesRenewalLimitAndCalculatesPenalty()
    {
        var tenantId = Guid.NewGuid();
        var book = LibraryBook.Create(
            tenantId,
            "978-0132350884",
            "Clean Code",
            "Robert C. Martin",
            "Prentice Hall",
            2008,
            "Software Engineering",
            "Shelf A1",
            dailyPenaltyRate: 15m,
            loanPeriodDays: 14,
            maxRenewalsAllowed: 1);

        var copy = LibraryBookCopy.Create(tenantId, book.Id, "ACC-001", "LIB-BAR-001", "New");
        copy.MarkIssued();
        copy.Status.ShouldBe(BookCopyStatus.Issued);

        var issue = LibraryBookIssue.Create(
            tenantId,
            book.Id,
            copy.Id,
            Guid.NewGuid(),
            "ISS-1001",
            new DateOnly(2026, 9, 1),
            new DateOnly(2026, 9, 15),
            "Librarian",
            null,
            "Initial issue");

        issue.Renew(7, book.MaxRenewalsAllowed, new DateOnly(2026, 9, 10));
        issue.RenewalCount.ShouldBe(1);
        issue.DueDate.ShouldBe(new DateOnly(2026, 9, 22));

        Should.Throw<InvalidOperationException>(() =>
            issue.Renew(7, book.MaxRenewalsAllowed, new DateOnly(2026, 9, 12)));

        var penalty = issue.ReturnBook(new DateOnly(2026, 9, 25), book.DailyPenaltyRate, "Librarian", "3 days late");
        penalty.ShouldBe(45m);
        issue.Status.ShouldBe(BookCirculationStatus.Returned);
        issue.PenaltyAmount.ShouldBe(45m);

        copy.MarkReturned();
        copy.Status.ShouldBe(BookCopyStatus.Available);
    }

    [Fact]
    public void HostelBedAndComplaint_OccupyVacateAndResolveTransitions_Work()
    {
        var tenantId = Guid.NewGuid();
        var building = HostelBuilding.Create(
            tenantId,
            Guid.NewGuid(),
            "HB-N1",
            "North Block",
            HostelGenderPolicy.Boys,
            4,
            "Warden Rao",
            "555-9100");

        var room = HostelRoom.Create(tenantId, building.Id, "201", 2, HostelRoomType.Double, 2, 6000m, true);
        var bed = HostelBed.Create(tenantId, building.Id, room.Id, "201-A");
        var studentId = Guid.NewGuid();

        bed.AssignStudent(studentId);
        bed.Status.ShouldBe(HostelBedStatus.Occupied);
        bed.CurrentStudentId.ShouldBe(studentId);

        Should.Throw<InvalidOperationException>(() => bed.AssignStudent(Guid.NewGuid()));

        bed.Vacate();
        bed.Status.ShouldBe(HostelBedStatus.Available);
        bed.CurrentStudentId.ShouldBeNull();

        var complaint = HostelComplaint.Create(
            tenantId,
            building.Id,
            room.Id,
            studentId,
            "CMP-1001",
            "Electrical",
            "Ceiling fan noise",
            "Vibration at medium speed");

        var resolvedAt = new DateTimeOffset(2026, 9, 18, 10, 30, 0, TimeSpan.Zero);
        complaint.UpdateStatus(HostelComplaintStatus.Resolved, "Replaced capacitor", "warden@college.edu", resolvedAt);
        complaint.Status.ShouldBe(HostelComplaintStatus.Resolved);
        complaint.ResolutionNotes.ShouldBe("Replaced capacitor");
        complaint.ResolvedBy.ShouldBe("warden@college.edu");
        complaint.ResolvedAtUtc.ShouldBe(resolvedAt);
    }

    [Fact]
    public void TransportVehicleAndMaintenance_GpsTelemetryAndStatusUpdates_Work()
    {
        var tenantId = Guid.NewGuid();
        var vehicle = TransportVehicle.Create(
            tenantId,
            "KA-01-ER-9901",
            "BUS-09",
            "Tata Starbus 42",
            42,
            Guid.NewGuid(),
            "GPS-TRACK-09");

        var pingTime = new DateTimeOffset(2026, 9, 20, 7, 45, 0, TimeSpan.Zero);
        vehicle.UpdateGpsTelemetry(12.97159876m, 77.59456214m, -5m, pingTime);
        vehicle.LastLatitude.ShouldBe(12.971599m);
        vehicle.LastLongitude.ShouldBe(77.594562m);
        vehicle.LastSpeedKmh.ShouldBe(0m);
        vehicle.LastGpsPingAtUtc.ShouldBe(pingTime);

        var maintenance = TransportVehicleMaintenance.Create(
            tenantId,
            vehicle.Id,
            "Quarterly Brake Service",
            "Apex Fleet Care",
            new DateOnly(2026, 9, 25),
            8500m,
            "Scheduled check");

        maintenance.UpdateStatus(MaintenanceStatus.Completed, new DateOnly(2026, 9, 26), 8950m, "Pads replaced");
        maintenance.Status.ShouldBe(MaintenanceStatus.Completed);
        maintenance.CompletedDate.ShouldBe(new DateOnly(2026, 9, 26));
        maintenance.CostAmount.ShouldBe(8950m);
    }
}
