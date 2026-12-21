using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Campus.Dtos;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Campus;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Api.IntegrationTests;

public sealed class CampusOperationsEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly CustomWebApplicationFactory _factory;

    public CampusOperationsEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task EndToEndCampusOperations_LibraryHostelTransportSisSyncAndTenantIsolation_ShouldWork()
    {
        using var superAdminClient = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(superAdminClient);

        var bootstrap = await superAdminClient.PostAsJsonAsync(
            "/api/v1/auth/bootstrap-admin",
            new BootstrapAdminRequest("campus12.super@collegeerp.edu", "PhaseTwelve", "SuperAdmin", "SuperStrong!2026"));
        bootstrap.StatusCode.ShouldBe(HttpStatusCode.Created);
        await RefreshCsrfHeaderAsync(superAdminClient);

        var plans = await superAdminClient.GetFromJsonAsync<List<SubscriptionPlanDto>>("/api/v1/subscriptions/plans", JsonOptions);
        var growthPlan = plans!.First(p => p.Code == "GROWTH");

        var collegeA = (await (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "CMP12A", "cmp12-alpha", "Campus Alpha University", "CAU",
                "Alpha Owner", "owner.cmp12a@alpha.edu", null, "Boston", "MA", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Alpha", "Owner", "owner.cmp12a@alpha.edu"),
            JsonOptions)).Content.ReadFromJsonAsync<CollegeDetailDto>(JsonOptions))!;

        (await superAdminClient.PostAsJsonAsync(
            "/api/v1/colleges",
            new CreateCollegeRequest(
                "CMP12B", "cmp12-beta", "Campus Beta Institute", "CBI",
                "Beta Owner", "owner.cmp12b@beta.edu", null, "Austin", "TX", "USA",
                growthPlan.Id, BillingCycle.Annual, true, true,
                "Beta", "Owner", "owner.cmp12b@beta.edu"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var staffClient = await ActivateAndLoginTenantUserAsync("owner.cmp12a@alpha.edu", "AlphaStrong!2026");
        var betaClient = await ActivateAndLoginTenantUserAsync("owner.cmp12b@beta.edu", "BetaStrong!2026");

        var campusA = collegeA.Campuses.First();
        var building = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/buildings",
            new UpsertBuildingRequest(null, campusA.Id, "CB-1", "Main Academic Block", 3, BuildingBlockType.Academic, null),
            JsonOptions)).Content.ReadFromJsonAsync<BuildingDto>(JsonOptions))!;

        var room = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/classrooms",
            new UpsertClassroomRequest(null, building.Id, "CR-101", "Room 101", 1, ClassroomType.LectureHall, 60, false, false, true),
            JsonOptions)).Content.ReadFromJsonAsync<ClassroomDto>(JsonOptions))!;

        var ay = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/academic-years",
            new UpsertAcademicYearRequest(null, "2026-27", "AY 2026-27", new DateOnly(2026, 8, 1), new DateOnly(2027, 6, 30), true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicYearDto>(JsonOptions))!;

        var sem = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/semesters",
            new UpsertSemesterRequest(null, ay.Id, "SEM-1", "Semester 1", 1, new DateOnly(2026, 8, 1), new DateOnly(2026, 12, 20), null, null, true, AcademicPeriodStatus.Active),
            JsonOptions)).Content.ReadFromJsonAsync<SemesterDto>(JsonOptions))!;

        var dept = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/departments",
            new UpsertDepartmentRequest(null, campusA.Id, "CSE", "Computer Science", "CS", "Dr. Ada", null, null, null),
            JsonOptions)).Content.ReadFromJsonAsync<DepartmentDto>(JsonOptions))!;

        var prog = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/programs",
            new UpsertAcademicProgramRequest(null, dept.Id, "BTECH", "B.Tech", DegreeLevel.Undergraduate, 4, 8, 160, null),
            JsonOptions)).Content.ReadFromJsonAsync<AcademicProgramDto>(JsonOptions))!;

        var course = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/courses",
            new UpsertCourseRequest(null, prog.Id, "BTCS", "B.Tech CS", null, CourseDeliveryMode.FullTime, 120),
            JsonOptions)).Content.ReadFromJsonAsync<CourseDto>(JsonOptions))!;

        var branch = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/branches",
            new UpsertBranchRequest(null, course.Id, dept.Id, "CSYS", "Systems", "SY", 60),
            JsonOptions)).Content.ReadFromJsonAsync<BranchDto>(JsonOptions))!;

        var section = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/admin/structure/sections",
            new UpsertSectionRequest(null, branch.Id, ay.Id, sem.Id, "SEC-A", "Section A", 60, "Dr. Ada", room.Id),
            JsonOptions)).Content.ReadFromJsonAsync<SectionDto>(JsonOptions))!;

        var student = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/students",
            new CreateStudentRequest(
                null, null, "CMP-101", "Grace", null, "Hopper", "grace.hopper@alpha.edu", "555-7701",
                new DateOnly(2005, 12, 9), StudentGender.Female, "O+", "Domestic", "General",
                "12 Compiler Way", null, "Boston", "MA", "USA", "02115",
                campusA.Id, dept.Id, prog.Id, course.Id, branch.Id, ay.Id, sem.Id, section.Id,
                1, "2026-2030", new DateOnly(2026, 8, 1), new DateOnly(2030, 5, 31), "Regular", null),
            JsonOptions)).Content.ReadFromJsonAsync<StudentDetailDto>(JsonOptions))!;

        // 1. LIBRARY: Catalog, Barcode Lookup, Reservation, Issue, Renew, Late Return Penalty, SIS Sync & Report/Export
        var bookRes = await staffClient.PostAsJsonAsync(
            "/api/v1/campus/library/books",
            new CreateLibraryBookRequest(
                null, "978-0201633610", "Design Patterns", "Gamma et al.", "Addison-Wesley", 1994,
                "Computer Science", "Rack B2", 25m, 14, 1, 2, "DPAT"),
            JsonOptions);
        bookRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var book = (await bookRes.Content.ReadFromJsonAsync<LibraryBookDto>(JsonOptions))!;
        book.Copies.Count.ShouldBe(2);
        var barcode = book.Copies[0].Barcode;

        var scannedCopy = await staffClient.GetFromJsonAsync<LibraryBookCopyDto>(
            $"/api/v1/campus/library/copies/barcode/{Uri.EscapeDataString(barcode)}", JsonOptions);
        scannedCopy!.BookTitle.ShouldBe("Design Patterns");

        var reservation = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/library/reservations",
            new CreateBookReservationRequest(null, book.Id, student.Id, null, "Hold for Grace"),
            JsonOptions)).Content.ReadFromJsonAsync<LibraryBookReservationDto>(JsonOptions))!;
        reservation.Status.ShouldBe(BookReservationStatus.Active);

        var issueRes = await staffClient.PostAsJsonAsync(
            "/api/v1/campus/library/issues",
            new IssueBookRequest(null, student.Id, null, barcode, null, "Semester checkout"),
            JsonOptions);
        issueRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var issue = (await issueRes.Content.ReadFromJsonAsync<LibraryBookIssueDto>(JsonOptions))!;
        issue.Status.ShouldBe(BookCirculationStatus.Issued);

        // Reservation auto-fulfilled when student checked out the copy
        var reservationsAfterIssue = await staffClient.GetFromJsonAsync<List<LibraryBookReservationDto>>(
            "/api/v1/campus/library/reservations", JsonOptions);
        reservationsAfterIssue!.First(r => r.Id == reservation.Id).Status.ShouldBe(BookReservationStatus.Fulfilled);

        var renewed = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/campus/library/issues/{issue.Id}/renew",
            new RenewBookIssueRequest(null, 5),
            JsonOptions)).Content.ReadFromJsonAsync<LibraryBookIssueDto>(JsonOptions))!;
        renewed.RenewalCount.ShouldBe(1);

        // Return 2 days late relative to DueDate
        var lateReturnDate = renewed.DueDate.AddDays(2);
        var returned = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/campus/library/issues/{issue.Id}/return",
            new ReturnBookIssueRequest(null, lateReturnDate, "Returned at desk", false),
            JsonOptions)).Content.ReadFromJsonAsync<LibraryBookIssueDto>(JsonOptions))!;
        returned.Status.ShouldBe(BookCirculationStatus.Returned);
        returned.PenaltyAmount.ShouldBe(50m);

        var libReport = await staffClient.GetFromJsonAsync<LibraryReportDto>("/api/v1/campus/library/reports", JsonOptions);
        libReport!.TotalLatePenaltiesAssessed.ShouldBe(50m);

        var libExport = await staffClient.GetAsync("/api/v1/campus/library/reports/export");
        libExport.StatusCode.ShouldBe(HttpStatusCode.OK);
        libExport.Content.Headers.ContentType!.MediaType.ShouldBe(
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        // 2. HOSTEL: Building, Room + Auto Beds, Bed Allocation, Visitor CheckIn/Out, Movement Log, Complaint Resolve, Checkout & Export
        var hbRes = await staffClient.PostAsJsonAsync(
            "/api/v1/campus/hostel/buildings",
            new CreateHostelBuildingRequest(null, campusA.Id, "HB-W1", "West Residence", HostelGenderPolicy.Girls, 4, "Warden Lin", "555-3200"),
            JsonOptions);
        hbRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var hostelBuilding = (await hbRes.Content.ReadFromJsonAsync<HostelBuildingDto>(JsonOptions))!;

        var hrRes = await staffClient.PostAsJsonAsync(
            "/api/v1/campus/hostel/rooms",
            new CreateHostelRoomRequest(null, hostelBuilding.Id, "W-101", 1, HostelRoomType.Double, 2, 6500m, true),
            JsonOptions);
        hrRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var hostelRoom = (await hrRes.Content.ReadFromJsonAsync<HostelRoomDto>(JsonOptions))!;
        hostelRoom.Beds.Count.ShouldBe(2);

        var allocRes = await staffClient.PostAsJsonAsync(
            "/api/v1/campus/hostel/allocations",
            new AllocateHostelBedRequest(null, student.Id, hostelRoom.Beds[0].Id, null, "First year allotment"),
            JsonOptions);
        allocRes.StatusCode.ShouldBe(HttpStatusCode.Created);
        var allocation = (await allocRes.Content.ReadFromJsonAsync<HostelAllocationDto>(JsonOptions))!;
        allocation.Status.ShouldBe(HostelAllocationStatus.Active);

        // Verify SIS student hostel profile synced
        var studentAfterHostel = await staffClient.GetFromJsonAsync<StudentDetailDto>($"/api/v1/students/{student.Id}", JsonOptions);
        studentAfterHostel!.IsHostelResident.ShouldBeTrue();
        studentAfterHostel.HostelRoomNumber.ShouldBe("W-101");

        var visitor = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/hostel/visitors",
            new CreateHostelVisitorRequest(null, hostelBuilding.Id, student.Id, "Mary Hopper", "Mother", "555-7709", "Family visit"),
            JsonOptions)).Content.ReadFromJsonAsync<HostelVisitorLogDto>(JsonOptions))!;
        var visitorOut = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/campus/hostel/visitors/{visitor.Id}/checkout", new { }, JsonOptions))
            .Content.ReadFromJsonAsync<HostelVisitorLogDto>(JsonOptions))!;
        visitorOut.CheckedOutAtUtc.ShouldNotBeNull();

        (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/hostel/movements",
            new RecordHostelMovementRequest(null, hostelBuilding.Id, student.Id, HostelCheckMovementType.GateOut, "Library study"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var complaint = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/hostel/complaints",
            new CreateHostelComplaintRequest(null, hostelBuilding.Id, hostelRoom.Id, student.Id, "Plumbing", "Tap leak", "Dripping washbasin tap"),
            JsonOptions)).Content.ReadFromJsonAsync<HostelComplaintDto>(JsonOptions))!;
        var resolvedComplaint = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/campus/hostel/complaints/{complaint.Id}/resolve",
            new ResolveHostelComplaintRequest(null, HostelComplaintStatus.Resolved, "Washer replaced"),
            JsonOptions)).Content.ReadFromJsonAsync<HostelComplaintDto>(JsonOptions))!;
        resolvedComplaint.Status.ShouldBe(HostelComplaintStatus.Resolved);

        var hostelExport = await staffClient.GetAsync("/api/v1/campus/hostel/reports/export");
        hostelExport.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 3. TRANSPORT: Driver, Vehicle, Route + Stop, Student Pass + SIS Sync, Trip, Maintenance & Live GPS Telemetry
        var driver = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/transport/drivers",
            new CreateTransportDriverRequest(null, "DRV-01", "Vikram Singh", "555-8100", "DL-KA01-9988", new DateOnly(2029, 12, 31)),
            JsonOptions)).Content.ReadFromJsonAsync<TransportDriverDto>(JsonOptions))!;

        var vehicle = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/transport/vehicles",
            new CreateTransportVehicleRequest(null, "KA-01-ER-1201", "BUS-12", "Volvo 9400", 45, driver.Id, "GPS-BUS-12"),
            JsonOptions)).Content.ReadFromJsonAsync<TransportVehicleDto>(JsonOptions))!;

        var route = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/transport/routes",
            new CreateTransportRouteRequest(null, "RT-12", "Tech Park Express", vehicle.Id, driver.Id, "Tech Park Gate", "Main Campus", 2800m),
            JsonOptions)).Content.ReadFromJsonAsync<TransportRouteDto>(JsonOptions))!;

        var stop = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/campus/transport/routes/{route.Id}/stops",
            new CreateTransportStopRequest(null, "Central Station", 1, new TimeOnly(7, 25), new TimeOnly(17, 30), 6.5m, null),
            JsonOptions)).Content.ReadFromJsonAsync<TransportStopDto>(JsonOptions))!;

        var pass = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/transport/assignments",
            new AssignStudentTransportRequest(null, student.Id, route.Id, stop.Id, null),
            JsonOptions)).Content.ReadFromJsonAsync<TransportStudentAssignmentDto>(JsonOptions))!;
        pass.Status.ShouldBe(TransportAssignmentStatus.Active);

        var studentAfterTransport = await staffClient.GetFromJsonAsync<StudentDetailDto>($"/api/v1/students/{student.Id}", JsonOptions);
        studentAfterTransport!.UsesTransport.ShouldBeTrue();
        studentAfterTransport.TransportPickupStop.ShouldBe("Central Station");

        (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/transport/trips",
            new CreateTransportTripRequest(null, route.Id, vehicle.Id, driver.Id, "AM-RT12", TripDirection.InboundToCampus, new TimeOnly(7, 15), new TimeOnly(8, 25), "Mon,Tue,Wed,Thu,Fri"),
            JsonOptions)).StatusCode.ShouldBe(HttpStatusCode.Created);

        var maint = (await (await staffClient.PostAsJsonAsync(
            "/api/v1/campus/transport/maintenance",
            new CreateVehicleMaintenanceRequest(null, vehicle.Id, "Oil & Filter Change", "Metro Motors", new DateOnly(2026, 9, 25), 5200m, "10k km service"),
            JsonOptions)).Content.ReadFromJsonAsync<TransportVehicleMaintenanceDto>(JsonOptions))!;
        var maintDone = (await (await staffClient.PostAsJsonAsync(
            $"/api/v1/campus/transport/maintenance/{maint.Id}/status",
            new UpdateMaintenanceStatusRequest(null, MaintenanceStatus.Completed, new DateOnly(2026, 9, 26), 5400m, "Completed"),
            JsonOptions)).Content.ReadFromJsonAsync<TransportVehicleMaintenanceDto>(JsonOptions))!;
        maintDone.Status.ShouldBe(MaintenanceStatus.Completed);

        var pingRes = await staffClient.PostAsJsonAsync(
            "/api/v1/campus/transport/gps/ping",
            new GpsTelemetryPingRequest(null, vehicle.Id, 12.9716m, 77.5946m, 44.5m),
            JsonOptions);
        pingRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        var fleet = await staffClient.GetFromJsonAsync<List<GpsVehicleTelemetryDto>>("/api/v1/campus/transport/gps/fleet", JsonOptions);
        fleet!.First(v => v.VehicleId == vehicle.Id).Latitude.ShouldBe(12.9716m);

        var transportExport = await staffClient.GetAsync("/api/v1/campus/transport/reports/export");
        transportExport.StatusCode.ShouldBe(HttpStatusCode.OK);

        // 4. TENANT ISOLATION: College B cannot see College A campus operations records
        var betaBooks = await betaClient.GetFromJsonAsync<List<LibraryBookDto>>("/api/v1/campus/library/books", JsonOptions);
        betaBooks!.ShouldBeEmpty();
        var betaBuildings = await betaClient.GetFromJsonAsync<List<HostelBuildingDto>>("/api/v1/campus/hostel/buildings", JsonOptions);
        betaBuildings!.ShouldBeEmpty();
        var betaRoutes = await betaClient.GetFromJsonAsync<List<TransportRouteDto>>("/api/v1/campus/transport/routes", JsonOptions);
        betaRoutes!.ShouldBeEmpty();

        var crossTenantRenew = await betaClient.PostAsJsonAsync(
            $"/api/v1/campus/library/issues/{issue.Id}/renew",
            new RenewBookIssueRequest(null, 5),
            JsonOptions);
        crossTenantRenew.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<HttpClient> ActivateAndLoginTenantUserAsync(string email, string password)
    {
        string rawToken;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<CollegeErpDbContext>();
            var inv = await db.UserInvitations.IgnoreQueryFilters()
                .Where(i => i.Email == email && i.AcceptedAtUtc == null && i.RevokedAtUtc == null)
                .OrderByDescending(i => i.CreatedAtUtc)
                .FirstAsync();

            rawToken = Guid.NewGuid().ToString("N");
            var hash = CollegeERP.Infrastructure.Identity.Services.IdentityHelpers.HashToken(rawToken);
            typeof(UserInvitation).GetProperty(nameof(UserInvitation.TokenHash))!.SetValue(inv, hash);
            await db.SaveChangesAsync();
        }

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });
        await RefreshCsrfHeaderAsync(client);

        var acceptRes = await client.PostAsJsonAsync(
            "/api/v1/auth/accept-invitation",
            new AcceptInvitationRequest(rawToken, "User", "Account", password));
        acceptRes.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var loginRes = await client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest(email, password, false));
        loginRes.StatusCode.ShouldBe(HttpStatusCode.OK);
        await RefreshCsrfHeaderAsync(client);
        return client;
    }

    private static async Task RefreshCsrfHeaderAsync(HttpClient client)
    {
        var resp = await client.GetAsync("/api/v1/auth/csrf-token");
        resp.StatusCode.ShouldBe(HttpStatusCode.NoContent);

        if (resp.Headers.TryGetValues("Set-Cookie", out var setCookies))
        {
            foreach (var cookie in setCookies)
            {
                if (cookie.StartsWith("XSRF-TOKEN=", StringComparison.OrdinalIgnoreCase))
                {
                    var raw = cookie.Split(';')[0]["XSRF-TOKEN=".Length..];
                    var token = Uri.UnescapeDataString(raw);
                    client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
                    client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token);
                    return;
                }
            }
        }
    }
}
