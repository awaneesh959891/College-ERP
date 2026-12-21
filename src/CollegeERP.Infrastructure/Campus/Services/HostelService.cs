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

internal sealed class HostelService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IHostelService
{
    public async Task<IReadOnlyList<HostelBuildingDto>> GetBuildingsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var buildings = await dbContext.HostelBuildings.AsNoTracking().Where(b => b.TenantId == tenantId).OrderBy(b => b.Code).ToListAsync(cancellationToken);
        var rooms = await dbContext.HostelRooms.AsNoTracking().Where(r => r.TenantId == tenantId).ToListAsync(cancellationToken);
        var beds = await dbContext.HostelBeds.AsNoTracking().Where(b => b.TenantId == tenantId).ToListAsync(cancellationToken);

        return buildings.Select(b =>
        {
            var bBeds = beds.Where(x => x.HostelBuildingId == b.Id).ToList();
            return new HostelBuildingDto(
                b.Id, b.CampusId, b.Code, b.Name, b.GenderPolicy, b.TotalFloors,
                b.WardenName, b.WardenPhone, b.IsActive,
                rooms.Count(r => r.HostelBuildingId == b.Id),
                bBeds.Count,
                bBeds.Count(x => x.Status == HostelBedStatus.Occupied));
        }).ToList();
    }

    public async Task<HostelBuildingDto> CreateBuildingAsync(
        CreateHostelBuildingRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.HostelBuildings.AnyAsync(b => b.TenantId == tenantId && b.Code == code, cancellationToken))
        {
            throw new ConflictException($"Hostel building code '{code}' already exists.");
        }

        var building = HostelBuilding.Create(tenantId, request.CampusId, code, request.Name, request.GenderPolicy, request.TotalFloors, request.WardenName, request.WardenPhone);
        dbContext.HostelBuildings.Add(building);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new HostelBuildingDto(building.Id, building.CampusId, building.Code, building.Name, building.GenderPolicy, building.TotalFloors, building.WardenName, building.WardenPhone, building.IsActive, 0, 0, 0);
    }

    public async Task<IReadOnlyList<HostelRoomDto>> GetRoomsAsync(
        Guid? collegeId,
        Guid? buildingId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HostelRooms.AsNoTracking().Where(r => r.TenantId == tenantId);
        if (buildingId.HasValue) query = query.Where(r => r.HostelBuildingId == buildingId.Value);

        var rooms = await query.OrderBy(r => r.FloorNumber).ThenBy(r => r.RoomNumber).ToListAsync(cancellationToken);
        return await MapRoomsAsync(tenantId, rooms, cancellationToken);
    }

    public async Task<HostelRoomDto> CreateRoomAsync(
        CreateHostelRoomRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.HostelBuildings.AnyAsync(b => b.TenantId == tenantId && b.Id == request.HostelBuildingId, cancellationToken))
        {
            throw new NotFoundException(nameof(HostelBuilding), request.HostelBuildingId);
        }

        var roomNumber = request.RoomNumber.Trim().ToUpperInvariant();
        if (await dbContext.HostelRooms.AnyAsync(r => r.TenantId == tenantId && r.HostelBuildingId == request.HostelBuildingId && r.RoomNumber == roomNumber, cancellationToken))
        {
            throw new ConflictException($"Room '{roomNumber}' already exists in this hostel building.");
        }

        var room = HostelRoom.Create(tenantId, request.HostelBuildingId, roomNumber, request.FloorNumber, request.RoomType, request.Capacity, request.MonthlyFeeAmount, request.HasAc);
        dbContext.HostelRooms.Add(room);

        for (var idx = 1; idx <= room.Capacity; idx++)
        {
            dbContext.HostelBeds.Add(HostelBed.Create(tenantId, room.HostelBuildingId, room.Id, $"{roomNumber}-B{idx:00}"));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapRoomsAsync(tenantId, [room], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<HostelBedDto>> GetRoomBedsAsync(
        Guid roomId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var room = await dbContext.HostelRooms.AsNoTracking().FirstOrDefaultAsync(r => r.TenantId == tenantId && r.Id == roomId, cancellationToken)
            ?? throw new NotFoundException(nameof(HostelRoom), roomId);
        var mapped = await MapRoomsAsync(tenantId, [room], cancellationToken);
        return mapped[0].Beds;
    }

    public async Task<IReadOnlyList<HostelAllocationDto>> GetAllocationsAsync(
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HostelAllocations.AsNoTracking().Where(a => a.TenantId == tenantId);
        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue) return [];
            query = query.Where(a => a.StudentId == sid.Value);
        }

        var rows = await query.OrderByDescending(a => a.CheckInDate).ToListAsync(cancellationToken);
        return await MapAllocationsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<HostelAllocationDto> AllocateBedAsync(
        AllocateHostelBedRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        if (await dbContext.HostelAllocations.AnyAsync(a => a.TenantId == tenantId && a.StudentId == student.Id && a.Status == HostelAllocationStatus.Active, cancellationToken))
        {
            throw new ConflictException($"Student '{student.StudentIdNumber}' already holds an active hostel bed allocation.");
        }

        var bed = await dbContext.HostelBeds.FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Id == request.HostelBedId, cancellationToken)
            ?? throw new NotFoundException(nameof(HostelBed), request.HostelBedId);
        if (bed.Status != HostelBedStatus.Available)
        {
            throw AttendanceHelper.RuleViolation($"Bed '{bed.BedCode}' is currently '{bed.Status}'.");
        }

        var room = await dbContext.HostelRooms.FirstAsync(r => r.TenantId == tenantId && r.Id == bed.HostelRoomId, cancellationToken);
        var building = await dbContext.HostelBuildings.FirstAsync(b => b.TenantId == tenantId && b.Id == bed.HostelBuildingId, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var today = request.CheckInDate ?? DateOnly.FromDateTime(now.UtcDateTime);
        var seq = await dbContext.HostelAllocations.IgnoreQueryFilters().CountAsync(a => a.TenantId == tenantId, cancellationToken) + 1;
        var allocNo = $"HST-{now:yyyyMM}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        bed.AssignStudent(student.Id);

        Guid? feeItemId = null;
        if (room.MonthlyFeeAmount > 0m)
        {
            var feeItem = StudentFeeItem.Create(
                tenantId, student.Id, student.AcademicYearId, student.CurrentSemesterId,
                $"HST-{allocNo}", $"Hostel Accommodation ({building.Name} - {room.RoomNumber})",
                "Hostel", room.MonthlyFeeAmount, "INR", today.AddDays(15));
            dbContext.StudentFeeItems.Add(feeItem);
            feeItemId = feeItem.Id;
        }

        var allocation = HostelAllocation.Create(
            tenantId, student.Id, building.Id, room.Id, bed.Id, allocNo, today, room.MonthlyFeeAmount, feeItemId, request.Remarks);
        dbContext.HostelAllocations.Add(allocation);

        // Sync SIS Student campus services preserving transport fields
        student.UpdateCampusServices(
            true, building.Name, room.RoomNumber, bed.BedCode, building.WardenName, building.WardenPhone, allocation.FeeStatus,
            student.UsesTransport, student.TransportRouteName, student.TransportBusNumber, student.TransportPickupStop,
            student.TransportPickupTime, student.TransportDriverName, student.TransportDriverPhone, student.TransportPassNumber);

        dbContext.HostelMovementLogs.Add(HostelMovementLog.Create(
            tenantId, building.Id, student.Id, HostelCheckMovementType.CheckIn, now, $"Initial bed allocation {bed.BedCode}", currentUserService.Email ?? "warden@collegeerp.local"));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("campus.hostel.allocated", nameof(HostelAllocation), allocation.Id.ToString(), new { allocNo, student.StudentIdNumber, bed.BedCode }, tenantId, cancellationToken: cancellationToken);

        return (await MapAllocationsAsync(tenantId, [allocation], cancellationToken))[0];
    }

    public async Task<HostelAllocationDto> CheckOutAllocationAsync(
        Guid allocationId,
        CheckoutHostelAllocationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var allocation = await dbContext.HostelAllocations.FirstOrDefaultAsync(a => a.TenantId == tenantId && a.Id == allocationId, cancellationToken)
            ?? throw new NotFoundException(nameof(HostelAllocation), allocationId);

        var now = dateTimeProvider.UtcNow;
        var checkoutDate = request.CheckOutDate ?? DateOnly.FromDateTime(now.UtcDateTime);
        allocation.CheckOut(checkoutDate, request.Remarks);

        var bed = await dbContext.HostelBeds.FirstAsync(b => b.TenantId == tenantId && b.Id == allocation.HostelBedId, cancellationToken);
        bed.Vacate();

        var student = await dbContext.Students.FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == allocation.StudentId, cancellationToken);
        student?.UpdateCampusServices(
            false, null, null, null, null, null, null,
            student.UsesTransport, student.TransportRouteName, student.TransportBusNumber, student.TransportPickupStop,
            student.TransportPickupTime, student.TransportDriverName, student.TransportDriverPhone, student.TransportPassNumber);

        dbContext.HostelMovementLogs.Add(HostelMovementLog.Create(
            tenantId, allocation.HostelBuildingId, allocation.StudentId, HostelCheckMovementType.CheckOut, now, request.Remarks ?? "Checked out of hostel", currentUserService.Email ?? "warden@collegeerp.local"));

        await dbContext.SaveChangesAsync(cancellationToken);
        return (await MapAllocationsAsync(tenantId, [allocation], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<HostelVisitorLogDto>> GetVisitorsAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rows = await dbContext.HostelVisitorLogs.AsNoTracking().Where(v => v.TenantId == tenantId).OrderByDescending(v => v.CheckedInAtUtc).Take(100).ToListAsync(cancellationToken);
        return await MapVisitorsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<HostelVisitorLogDto> RecordVisitorAsync(
        CreateHostelVisitorRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.HostelBuildings.AnyAsync(b => b.TenantId == tenantId && b.Id == request.HostelBuildingId, cancellationToken))
        {
            throw new NotFoundException(nameof(HostelBuilding), request.HostelBuildingId);
        }

        if (!await dbContext.Students.AnyAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken))
        {
            throw new NotFoundException(nameof(Student), request.StudentId);
        }

        var entity = HostelVisitorLog.Create(
            tenantId, request.HostelBuildingId, request.StudentId, request.VisitorName, request.Relationship,
            request.VisitorPhone, request.Purpose, dateTimeProvider.UtcNow, currentUserService.Email ?? "warden@collegeerp.local");
        dbContext.HostelVisitorLogs.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapVisitorsAsync(tenantId, [entity], cancellationToken))[0];
    }

    public async Task<HostelVisitorLogDto> CheckOutVisitorAsync(
        Guid visitorId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var visitor = await dbContext.HostelVisitorLogs.FirstOrDefaultAsync(v => v.TenantId == tenantId && v.Id == visitorId, cancellationToken)
            ?? throw new NotFoundException(nameof(HostelVisitorLog), visitorId);
        visitor.MarkCheckedOut(dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapVisitorsAsync(tenantId, [visitor], cancellationToken))[0];
    }

    public async Task<IReadOnlyList<HostelMovementLogDto>> GetMovementLogsAsync(
        Guid? collegeId,
        Guid? studentId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HostelMovementLogs.AsNoTracking().Where(m => m.TenantId == tenantId);
        if (studentId.HasValue) query = query.Where(m => m.StudentId == studentId.Value);

        var rows = await query.OrderByDescending(m => m.RecordedAtUtc).Take(100).ToListAsync(cancellationToken);
        if (rows.Count == 0) return [];
        var bIds = rows.Select(r => r.HostelBuildingId).Distinct().ToArray();
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var buildings = await dbContext.HostelBuildings.AsNoTracking().Where(b => b.TenantId == tenantId && bIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(m =>
        {
            students.TryGetValue(m.StudentId, out var st);
            return new HostelMovementLogDto(
                m.Id, m.HostelBuildingId, buildings.GetValueOrDefault(m.HostelBuildingId, "Hostel"),
                m.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                m.MovementType, m.RecordedAtUtc, m.Notes, m.RecordedBy);
        }).ToList();
    }

    public async Task<HostelMovementLogDto> RecordMovementAsync(
        RecordHostelMovementRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var building = await dbContext.HostelBuildings.AsNoTracking().FirstOrDefaultAsync(b => b.TenantId == tenantId && b.Id == request.HostelBuildingId, cancellationToken)
            ?? throw new NotFoundException(nameof(HostelBuilding), request.HostelBuildingId);
        var student = await dbContext.Students.AsNoTracking().FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Id == request.StudentId, cancellationToken)
            ?? throw new NotFoundException(nameof(Student), request.StudentId);

        var entity = HostelMovementLog.Create(tenantId, request.HostelBuildingId, request.StudentId, request.MovementType, dateTimeProvider.UtcNow, request.Notes, currentUserService.Email ?? "warden@collegeerp.local");
        dbContext.HostelMovementLogs.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new HostelMovementLogDto(entity.Id, entity.HostelBuildingId, building.Name, entity.StudentId, student.StudentIdNumber, student.FullName, entity.MovementType, entity.RecordedAtUtc, entity.Notes, entity.RecordedBy);
    }

    public async Task<IReadOnlyList<HostelComplaintDto>> GetComplaintsAsync(
        Guid? collegeId,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.HostelComplaints.AsNoTracking().Where(c => c.TenantId == tenantId);
        if (enforceSelfStudentScope)
        {
            var sid = await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken);
            if (!sid.HasValue) return [];
            query = query.Where(c => c.StudentId == sid.Value);
        }

        var rows = await query.OrderByDescending(c => c.CreatedAtUtc).ToListAsync(cancellationToken);
        return await MapComplaintsAsync(tenantId, rows, cancellationToken);
    }

    public async Task<HostelComplaintDto> CreateComplaintAsync(
        CreateHostelComplaintRequest request,
        bool enforceSelfStudentScope,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var studentId = enforceSelfStudentScope
            ? await LmsAccessHelper.ResolveCurrentStudentIdAsync(dbContext, tenantId, currentUserService.Email, cancellationToken)
              ?? throw new ForbiddenAccessException("Student profile required to file hostel complaints.")
            : request.StudentId ?? throw AttendanceHelper.RuleViolation("StudentId is required.");

        var seq = await dbContext.HostelComplaints.IgnoreQueryFilters().CountAsync(c => c.TenantId == tenantId, cancellationToken) + 1;
        var compNo = $"CMP-{dateTimeProvider.UtcNow:yyyyMM}-{seq:00000}-{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";

        var entity = HostelComplaint.Create(tenantId, request.HostelBuildingId, request.HostelRoomId, studentId, compNo, request.Category, request.Title, request.Description);
        dbContext.HostelComplaints.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapComplaintsAsync(tenantId, [entity], cancellationToken))[0];
    }

    public async Task<HostelComplaintDto> ResolveComplaintAsync(
        Guid complaintId,
        ResolveHostelComplaintRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var comp = await dbContext.HostelComplaints.FirstOrDefaultAsync(c => c.TenantId == tenantId && c.Id == complaintId, cancellationToken)
            ?? throw new NotFoundException(nameof(HostelComplaint), complaintId);
        comp.UpdateStatus(request.Status, request.ResolutionNotes, currentUserService.Email ?? "warden@collegeerp.local", dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await MapComplaintsAsync(tenantId, [comp], cancellationToken))[0];
    }

    public async Task<HostelReportDto> GetReportAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.AsNoTracking().FirstOrDefaultAsync(c => c.Id == tenantId, cancellationToken);
        var buildings = await GetBuildingsAsync(tenantId, cancellationToken);
        var roomsCount = buildings.Sum(b => b.RoomsCount);
        var totalBeds = buildings.Sum(b => b.TotalBedsCount);
        var occupiedBeds = buildings.Sum(b => b.OccupiedBedsCount);
        var occupancyRate = totalBeds > 0 ? Math.Round((decimal)occupiedBeds / totalBeds * 100m, 1) : 0m;

        var openComplaints = await dbContext.HostelComplaints.AsNoTracking().CountAsync(c => c.TenantId == tenantId && (c.Status == HostelComplaintStatus.Open || c.Status == HostelComplaintStatus.InProgress), cancellationToken);
        var activeVisitors = await dbContext.HostelVisitorLogs.AsNoTracking().CountAsync(v => v.TenantId == tenantId && v.CheckedOutAtUtc == null, cancellationToken);
        var activeAllocFees = await dbContext.HostelAllocations.AsNoTracking().Where(a => a.TenantId == tenantId && a.Status == HostelAllocationStatus.Active).Select(a => a.MonthlyFeeAmount).ToListAsync(cancellationToken);

        return new HostelReportDto(
            college?.Name ?? "CollegeERP Hostels",
            buildings.Count,
            roomsCount,
            totalBeds,
            occupiedBeds,
            Math.Max(0, totalBeds - occupiedBeds),
            occupancyRate,
            openComplaints,
            activeVisitors,
            activeAllocFees.Sum(),
            buildings);
    }

    public async Task<ExcelExportFileDto> ExportReportAsync(
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var report = await GetReportAsync(collegeId, cancellationToken);
        var headers = new[] { "Code", "Building", "Gender Policy", "Warden", "Rooms", "Total Beds", "Occupied Beds" };
        var rows = report.Buildings.Select(b => (IReadOnlyList<object?>)
        [
            b.Code, b.Name, b.GenderPolicy.ToString(), b.WardenName, b.RoomsCount, b.TotalBedsCount, b.OccupiedBedsCount
        ]).ToList();

        return XlsxWorkbookBuilder.Build("hostel-occupancy-report.xlsx", "HostelSummary", headers, rows);
    }

    private async Task<IReadOnlyList<HostelRoomDto>> MapRoomsAsync(
        Guid tenantId,
        IReadOnlyList<HostelRoom> rooms,
        CancellationToken cancellationToken)
    {
        if (rooms.Count == 0) return [];
        var rIds = rooms.Select(r => r.Id).ToArray();
        var bIds = rooms.Select(r => r.HostelBuildingId).Distinct().ToArray();

        var buildings = await dbContext.HostelBuildings.AsNoTracking().Where(b => b.TenantId == tenantId && bIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var beds = await dbContext.HostelBeds.AsNoTracking().Where(b => b.TenantId == tenantId && rIds.Contains(b.HostelRoomId)).OrderBy(b => b.BedCode).ToListAsync(cancellationToken);
        var stuIds = beds.Where(b => b.CurrentStudentId.HasValue).Select(b => b.CurrentStudentId!.Value).Distinct().ToArray();
        var students = stuIds.Length == 0 ? new Dictionary<Guid, string>() : await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.FullName, cancellationToken);

        return rooms.Select(r =>
        {
            var rBeds = beds.Where(b => b.HostelRoomId == r.Id)
                .Select(b => new HostelBedDto(b.Id, b.HostelBuildingId, b.HostelRoomId, r.RoomNumber, b.BedCode, b.Status, b.CurrentStudentId, b.CurrentStudentId.HasValue ? students.GetValueOrDefault(b.CurrentStudentId.Value) : null))
                .ToList();
            return new HostelRoomDto(
                r.Id, r.HostelBuildingId, buildings.GetValueOrDefault(r.HostelBuildingId, "Hostel"),
                r.RoomNumber, r.FloorNumber, r.RoomType, r.Capacity, r.MonthlyFeeAmount, r.HasAc, r.IsActive,
                rBeds.Count(b => b.Status == HostelBedStatus.Available), rBeds);
        }).ToList();
    }

    private async Task<IReadOnlyList<HostelAllocationDto>> MapAllocationsAsync(
        Guid tenantId,
        IReadOnlyList<HostelAllocation> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var bIds = rows.Select(r => r.HostelBuildingId).Distinct().ToArray();
        var rIds = rows.Select(r => r.HostelRoomId).Distinct().ToArray();
        var bedIds = rows.Select(r => r.HostelBedId).Distinct().ToArray();

        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);
        var buildings = await dbContext.HostelBuildings.AsNoTracking().Where(b => b.TenantId == tenantId && bIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var rooms = await dbContext.HostelRooms.AsNoTracking().Where(r => r.TenantId == tenantId && rIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.RoomNumber, cancellationToken);
        var beds = await dbContext.HostelBeds.AsNoTracking().Where(b => b.TenantId == tenantId && bedIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.BedCode, cancellationToken);

        return rows.Select(a =>
        {
            students.TryGetValue(a.StudentId, out var st);
            return new HostelAllocationDto(
                a.Id, a.AllocationNumber, a.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                a.HostelBuildingId, buildings.GetValueOrDefault(a.HostelBuildingId, "Hostel"),
                a.HostelRoomId, rooms.GetValueOrDefault(a.HostelRoomId, "Room"),
                a.HostelBedId, beds.GetValueOrDefault(a.HostelBedId, "Bed"),
                a.CheckInDate, a.CheckOutDate, a.MonthlyFeeAmount, a.FeeStatus, a.Status, a.Remarks);
        }).ToList();
    }

    private async Task<IReadOnlyList<HostelVisitorLogDto>> MapVisitorsAsync(
        Guid tenantId,
        IReadOnlyList<HostelVisitorLog> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var bIds = rows.Select(r => r.HostelBuildingId).Distinct().ToArray();
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();
        var buildings = await dbContext.HostelBuildings.AsNoTracking().Where(b => b.TenantId == tenantId && bIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(v =>
        {
            students.TryGetValue(v.StudentId, out var st);
            return new HostelVisitorLogDto(
                v.Id, v.HostelBuildingId, buildings.GetValueOrDefault(v.HostelBuildingId, "Hostel"),
                v.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                v.VisitorName, v.Relationship, v.VisitorPhone, v.Purpose, v.CheckedInAtUtc, v.CheckedOutAtUtc, v.RecordedBy);
        }).ToList();
    }

    private async Task<IReadOnlyList<HostelComplaintDto>> MapComplaintsAsync(
        Guid tenantId,
        IReadOnlyList<HostelComplaint> rows,
        CancellationToken cancellationToken)
    {
        if (rows.Count == 0) return [];
        var bIds = rows.Select(r => r.HostelBuildingId).Distinct().ToArray();
        var rIds = rows.Where(r => r.HostelRoomId.HasValue).Select(r => r.HostelRoomId!.Value).Distinct().ToArray();
        var stuIds = rows.Select(r => r.StudentId).Distinct().ToArray();

        var buildings = await dbContext.HostelBuildings.AsNoTracking().Where(b => b.TenantId == tenantId && bIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var rooms = rIds.Length == 0 ? new Dictionary<Guid, string>() : await dbContext.HostelRooms.AsNoTracking().Where(r => r.TenantId == tenantId && rIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, r => r.RoomNumber, cancellationToken);
        var students = await dbContext.Students.AsNoTracking().Where(s => s.TenantId == tenantId && stuIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s, cancellationToken);

        return rows.Select(c =>
        {
            students.TryGetValue(c.StudentId, out var st);
            return new HostelComplaintDto(
                c.Id, c.ComplaintNumber, c.HostelBuildingId, buildings.GetValueOrDefault(c.HostelBuildingId, "Hostel"),
                c.HostelRoomId, c.HostelRoomId.HasValue ? rooms.GetValueOrDefault(c.HostelRoomId.Value) : null,
                c.StudentId, st?.StudentIdNumber ?? "STU", st?.FullName ?? "Student",
                c.Category, c.Title, c.Description, c.Status, c.ResolutionNotes, c.ResolvedBy, c.ResolvedAtUtc);
        }).ToList();
    }
}
