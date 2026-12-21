using System.Globalization;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Administration.Services;

public sealed class FacilitiesAndCalendarService(
    CollegeErpDbContext dbContext,
    ICurrentTenantService currentTenantService,
    ICurrentUserService currentUserService,
    ITenantAccessGuard tenantAccessGuard,
    ITenantExecutionScope tenantExecutionScope,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IFacilitiesAndCalendarService
{
    private AdminTenantResolver Resolver => new(dbContext, currentTenantService, tenantAccessGuard, tenantExecutionScope);
    private string? Actor => currentUserService.Email ?? currentUserService.UserId;

    // ────────────── BUILDINGS ──────────────
    public async Task<PagedResponse<BuildingDto>> GetBuildingsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Buildings.IgnoreQueryFilters().AsNoTracking()
            .Where(b => !b.IsDeleted && b.TenantId == tenantId);

        if (request.ParentId.HasValue) query = query.Where(b => b.CampusId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(b => b.Code.Contains(term) || b.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(b => b.Name)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var campusIds = rows.Select(r => r.CampusId).Distinct().ToList();
        var bldgIds = rows.Select(r => r.Id).ToList();

        var campuses = await dbContext.Campuses.IgnoreQueryFilters().AsNoTracking().Where(c => campusIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var roomCounts = await dbContext.Classrooms.IgnoreQueryFilters().AsNoTracking()
            .Where(r => !r.IsDeleted && bldgIds.Contains(r.BuildingId))
            .GroupBy(r => r.BuildingId)
            .Select(g => new { BuildingId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.BuildingId, x => x.Count, cancellationToken);

        var items = rows.Select(b => new BuildingDto(
            b.Id, b.CampusId, campuses.GetValueOrDefault(b.CampusId, "Unknown"),
            b.Code, b.Name, b.FloorsCount, b.BlockType, b.LocationNotes, b.IsActive,
            roomCounts.GetValueOrDefault(b.Id, 0), b.CreatedAtUtc)).ToList();

        return new PagedResponse<BuildingDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<BuildingDto> CreateBuildingAsync(UpsertBuildingRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Buildings.AnyAsync(b => b.TenantId == tenantId && b.Code == code, cancellationToken))
            throw new ConflictException($"Building code '{code}' already exists.");
        if (!await dbContext.Campuses.IgnoreQueryFilters().AnyAsync(c => !c.IsDeleted && c.Id == request.CampusId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Campus), request.CampusId);

        var entity = Building.Create(tenantId, request.CampusId, code, request.Name, request.FloorsCount, request.BlockType, request.LocationNotes, request.IsActive);
        dbContext.Buildings.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("BUILDING_CREATED", nameof(Building), entity.Id.ToString(), new { entity.Code, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetBuildingsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<BuildingDto> UpdateBuildingAsync(Guid id, UpsertBuildingRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Buildings.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Building), id);

        entity.Update(request.CampusId, request.Name, request.FloorsCount, request.BlockType, request.LocationNotes, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("BUILDING_UPDATED", nameof(Building), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);

        return (await GetBuildingsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteBuildingAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Buildings.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Building), id);
        if (await dbContext.Classrooms.AnyAsync(c => c.TenantId == tenantId && c.BuildingId == id, cancellationToken))
            throw new ConflictException("Cannot delete building while classrooms belong to it.");

        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("BUILDING_DELETED", nameof(Building), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportBuildingsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var existingCodes = (await dbContext.Buildings.Where(b => b.TenantId == tenantId).Select(b => b.Code).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var campusByCode = await dbContext.Campuses.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.TenantId == tenantId).ToDictionaryAsync(c => c.Code, c => c.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var code = row.Get("Code").Trim().ToUpperInvariant();
            var name = row.Get("Name").Trim();
            var campusCode = row.Get("CampusCode").Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) || !campusByCode.TryGetValue(campusCode, out var campusId))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Valid Code, Name, and CampusCode are required."));
                continue;
            }
            if (existingCodes.Contains(code))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Duplicate building code."));
                continue;
            }
            var btype = Enum.TryParse<BuildingBlockType>(row.Get("BlockType", "Academic"), true, out var bt) ? bt : BuildingBlockType.Academic;
            dbContext.Buildings.Add(Building.Create(tenantId, campusId, code, name, row.GetInt("FloorsCount", 3), btype, row.Get("LocationNotes")));
            existingCodes.Add(code);
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportBuildingsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetBuildingsAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, SearchTerm = request.SearchTerm, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("buildings.xlsx", "Buildings", ["Code", "Name", "Campus", "Block Type", "Floors", "Rooms", "Active"],
            data.Items.Select(b => (IReadOnlyList<object?>)[b.Code, b.Name, b.CampusName, b.BlockType.ToString(), b.FloorsCount, b.ClassroomCount, b.IsActive]).ToList());
    }

    // ────────────── CLASSROOMS ──────────────
    public async Task<PagedResponse<ClassroomDto>> GetClassroomsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Classrooms.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.TenantId == tenantId);

        if (request.ParentId.HasValue) query = query.Where(c => c.BuildingId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(c => c.RoomNumber.Contains(term) || c.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(c => c.RoomNumber)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var bldgIds = rows.Select(r => r.BuildingId).Distinct().ToList();
        var bldgs = await dbContext.Buildings.IgnoreQueryFilters().AsNoTracking().Where(b => bldgIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var items = rows.Select(c => new ClassroomDto(
            c.Id, c.BuildingId, bldgs.GetValueOrDefault(c.BuildingId, "Unknown"),
            c.RoomNumber, c.Name, c.FloorNumber, c.RoomType, c.SeatingCapacity,
            c.HasProjector, c.HasSmartBoard, c.HasAirConditioning, c.IsActive, c.CreatedAtUtc)).ToList();

        return new PagedResponse<ClassroomDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<ClassroomDto> CreateClassroomAsync(UpsertClassroomRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.Buildings.AnyAsync(b => b.Id == request.BuildingId && b.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Building), request.BuildingId);

        var roomNum = request.RoomNumber.Trim().ToUpperInvariant();
        if (await dbContext.Classrooms.AnyAsync(c => c.TenantId == tenantId && c.BuildingId == request.BuildingId && c.RoomNumber == roomNum, cancellationToken))
            throw new ConflictException($"Room '{roomNum}' already exists in this building.");

        var entity = Classroom.Create(tenantId, request.BuildingId, roomNum, request.Name, request.FloorNumber, request.RoomType,
            request.SeatingCapacity, request.HasProjector, request.HasSmartBoard, request.HasAirConditioning, request.IsActive);
        dbContext.Classrooms.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("CLASSROOM_CREATED", nameof(Classroom), entity.Id.ToString(), new { entity.RoomNumber, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetClassroomsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.RoomNumber, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<ClassroomDto> UpdateClassroomAsync(Guid id, UpsertClassroomRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Classrooms.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Classroom), id);

        entity.Update(request.BuildingId, request.Name, request.FloorNumber, request.RoomType, request.SeatingCapacity,
            request.HasProjector, request.HasSmartBoard, request.HasAirConditioning, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("CLASSROOM_UPDATED", nameof(Classroom), entity.Id.ToString(), new { entity.RoomNumber }, tenantId, cancellationToken: cancellationToken);

        return (await GetClassroomsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.RoomNumber, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteClassroomAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Classrooms.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Classroom), id);
        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("CLASSROOM_DELETED", nameof(Classroom), entity.Id.ToString(), new { entity.RoomNumber }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportClassroomsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var bldgByCode = await dbContext.Buildings.AsNoTracking()
            .Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Code, b => b.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var existingPairs = (await dbContext.Classrooms.Where(c => c.TenantId == tenantId).Select(c => new { c.BuildingId, c.RoomNumber }).ToListAsync(cancellationToken))
            .Select(x => $"{x.BuildingId}:{x.RoomNumber}").ToHashSet(StringComparer.OrdinalIgnoreCase);

        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var roomNum = row.Get("RoomNumber").Trim().ToUpperInvariant();
            var name = row.Get("Name").Trim();
            var bCode = row.Get("BuildingCode").Trim();
            if (string.IsNullOrWhiteSpace(roomNum) || string.IsNullOrWhiteSpace(name) || !bldgByCode.TryGetValue(bCode, out var bldgId))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, roomNum, "Valid RoomNumber, Name, and BuildingCode are required."));
                continue;
            }
            var key = $"{bldgId}:{roomNum}";
            if (existingPairs.Contains(key))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, roomNum, "RoomNumber already exists in building."));
                continue;
            }
            var rtype = Enum.TryParse<ClassroomType>(row.Get("RoomType", "LectureHall"), true, out var rt) ? rt : ClassroomType.LectureHall;
            dbContext.Classrooms.Add(Classroom.Create(tenantId, bldgId, roomNum, name, row.GetInt("FloorNumber", 0), rtype,
                row.GetInt("SeatingCapacity", 60), row.GetBool("HasProjector", true), row.GetBool("HasSmartBoard", false), row.GetBool("HasAirConditioning", false)));
            existingPairs.Add(key);
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportClassroomsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetClassroomsAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, SearchTerm = request.SearchTerm, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("classrooms.xlsx", "Classrooms", ["Room", "Name", "Building", "Floor", "Type", "Capacity", "Projector", "SmartBoard", "Active"],
            data.Items.Select(c => (IReadOnlyList<object?>)[c.RoomNumber, c.Name, c.BuildingName, c.FloorNumber, c.RoomType.ToString(), c.SeatingCapacity, c.HasProjector, c.HasSmartBoard, c.IsActive]).ToList());
    }

    // ────────────── ACADEMIC YEARS & SEMESTERS ──────────────
    public async Task<PagedResponse<AcademicYearDto>> GetAcademicYearsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.AcademicYears.IgnoreQueryFilters().AsNoTracking()
            .Where(y => !y.IsDeleted && y.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(y => y.Code.Contains(term) || y.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(y => y.IsCurrent).ThenByDescending(y => y.StartDate)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 200))
            .Take(Math.Clamp(request.PageSize, 1, 200))
            .Select(y => new AcademicYearDto(y.Id, y.Code, y.Name, y.StartDate, y.EndDate, y.IsCurrent, y.Status, y.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResponse<AcademicYearDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<AcademicYearDto> CreateAcademicYearAsync(UpsertAcademicYearRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.AcademicYears.AnyAsync(y => y.TenantId == tenantId && y.Code == code, cancellationToken))
            throw new ConflictException($"Academic year '{code}' already exists.");

        if (request.IsCurrent)
        {
            var currentYears = await dbContext.AcademicYears.Where(y => y.TenantId == tenantId && y.IsCurrent).ToListAsync(cancellationToken);
            foreach (var cy in currentYears) cy.SetCurrent(false);
        }

        var entity = AcademicYear.Create(tenantId, code, request.Name, request.StartDate, request.EndDate, request.IsCurrent, request.Status);
        dbContext.AcademicYears.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ACADEMIC_YEAR_CREATED", nameof(AcademicYear), entity.Id.ToString(), new { entity.Code, entity.IsCurrent }, tenantId, cancellationToken: cancellationToken);

        return new AcademicYearDto(entity.Id, entity.Code, entity.Name, entity.StartDate, entity.EndDate, entity.IsCurrent, entity.Status, entity.CreatedAtUtc);
    }

    public async Task<AcademicYearDto> UpdateAcademicYearAsync(Guid id, UpsertAcademicYearRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.AcademicYears.FirstOrDefaultAsync(y => y.Id == id && y.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AcademicYear), id);

        if (request.IsCurrent)
        {
            var others = await dbContext.AcademicYears.Where(y => y.TenantId == tenantId && y.Id != id && y.IsCurrent).ToListAsync(cancellationToken);
            foreach (var o in others) o.SetCurrent(false);
        }

        entity.Update(request.Name, request.StartDate, request.EndDate, request.IsCurrent, request.Status);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new AcademicYearDto(entity.Id, entity.Code, entity.Name, entity.StartDate, entity.EndDate, entity.IsCurrent, entity.Status, entity.CreatedAtUtc);
    }

    public async Task DeleteAcademicYearAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.AcademicYears.FirstOrDefaultAsync(y => y.Id == id && y.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AcademicYear), id);
        if (await dbContext.Semesters.AnyAsync(s => s.TenantId == tenantId && s.AcademicYearId == id, cancellationToken))
            throw new ConflictException("Cannot delete academic year while semesters exist under it.");

        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ExcelExportFileDto> ExportAcademicYearsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetAcademicYearsAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, PageNumber = 1, PageSize = 200 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("academic-years.xlsx", "AcademicYears", ["Code", "Name", "Start Date", "End Date", "Current", "Status"],
            data.Items.Select(y => (IReadOnlyList<object?>)[y.Code, y.Name, y.StartDate, y.EndDate, y.IsCurrent, y.Status.ToString()]).ToList());
    }

    public async Task<PagedResponse<SemesterDto>> GetSemestersAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Semesters.IgnoreQueryFilters().AsNoTracking()
            .Where(s => !s.IsDeleted && s.TenantId == tenantId);

        if (request.ParentId.HasValue) query = query.Where(s => s.AcademicYearId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(s => s.Code.Contains(term) || s.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(s => s.SequenceNumber)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 200))
            .Take(Math.Clamp(request.PageSize, 1, 200)).ToListAsync(cancellationToken);

        var yIds = rows.Select(r => r.AcademicYearId).Distinct().ToList();
        var years = await dbContext.AcademicYears.IgnoreQueryFilters().AsNoTracking().Where(y => yIds.Contains(y.Id)).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);

        var items = rows.Select(s => new SemesterDto(
            s.Id, s.AcademicYearId, years.GetValueOrDefault(s.AcademicYearId, "Unknown"), s.Code, s.Name, s.SequenceNumber,
            s.StartDate, s.EndDate, s.RegistrationDeadline, s.ExamStartDate, s.IsCurrent, s.Status, s.CreatedAtUtc)).ToList();

        return new PagedResponse<SemesterDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<SemesterDto> CreateSemesterAsync(UpsertSemesterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.AcademicYears.AnyAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Semesters.AnyAsync(s => s.TenantId == tenantId && s.Code == code, cancellationToken))
            throw new ConflictException($"Semester code '{code}' already exists.");

        if (request.IsCurrent)
        {
            var current = await dbContext.Semesters.Where(s => s.TenantId == tenantId && s.IsCurrent).ToListAsync(cancellationToken);
            foreach (var c in current) c.SetCurrent(false);
        }

        var entity = Semester.Create(tenantId, request.AcademicYearId, code, request.Name, request.SequenceNumber,
            request.StartDate, request.EndDate, request.RegistrationDeadline, request.ExamStartDate, request.IsCurrent, request.Status);
        dbContext.Semesters.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("SEMESTER_CREATED", nameof(Semester), entity.Id.ToString(), new { entity.Code, entity.IsCurrent }, tenantId, cancellationToken: cancellationToken);

        return (await GetSemestersAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<SemesterDto> UpdateSemesterAsync(Guid id, UpsertSemesterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Semesters.FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Semester), id);

        if (request.IsCurrent)
        {
            var others = await dbContext.Semesters.Where(s => s.TenantId == tenantId && s.Id != id && s.IsCurrent).ToListAsync(cancellationToken);
            foreach (var o in others) o.SetCurrent(false);
        }

        entity.Update(request.AcademicYearId, request.Name, request.SequenceNumber, request.StartDate, request.EndDate,
            request.RegistrationDeadline, request.ExamStartDate, request.IsCurrent, request.Status);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await GetSemestersAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteSemesterAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Semesters.FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Semester), id);
        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ExcelExportFileDto> ExportSemestersAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetSemestersAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, PageNumber = 1, PageSize = 200 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("semesters.xlsx", "Semesters", ["Code", "Name", "Academic Year", "Seq", "Start", "End", "Current", "Status"],
            data.Items.Select(s => (IReadOnlyList<object?>)[s.Code, s.Name, s.AcademicYearName, s.SequenceNumber, s.StartDate, s.EndDate, s.IsCurrent, s.Status.ToString()]).ToList());
    }

    // ────────────── HOLIDAYS, WORKING DAYS & CALENDAR EVENTS ──────────────
    public async Task<PagedResponse<HolidayDto>> GetHolidaysAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Holidays.IgnoreQueryFilters().AsNoTracking()
            .Where(h => !h.IsDeleted && h.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(h => h.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(h => h.Date)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var items = rows.Select(h => new HolidayDto(h.Id, h.AcademicYearId, null, h.CampusId, null, h.Name, h.Date, h.EndDate, h.HolidayType, h.IsRecurring, h.Description, h.CreatedAtUtc)).ToList();
        return new PagedResponse<HolidayDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<HolidayDto> CreateHolidayAsync(UpsertHolidayRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = Holiday.Create(tenantId, request.AcademicYearId, request.CampusId, request.Name, request.Date, request.EndDate, request.HolidayType, request.IsRecurring, request.Description);
        dbContext.Holidays.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("HOLIDAY_CREATED", nameof(Holiday), entity.Id.ToString(), new { entity.Name, entity.Date }, tenantId, cancellationToken: cancellationToken);

        return new HolidayDto(entity.Id, entity.AcademicYearId, null, entity.CampusId, null, entity.Name, entity.Date, entity.EndDate, entity.HolidayType, entity.IsRecurring, entity.Description, entity.CreatedAtUtc);
    }

    public async Task<HolidayDto> UpdateHolidayAsync(Guid id, UpsertHolidayRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Holidays.FirstOrDefaultAsync(h => h.Id == id && h.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Holiday), id);

        entity.Update(request.AcademicYearId, request.CampusId, request.Name, request.Date, request.EndDate, request.HolidayType, request.IsRecurring, request.Description);
        await dbContext.SaveChangesAsync(cancellationToken);
        return new HolidayDto(entity.Id, entity.AcademicYearId, null, entity.CampusId, null, entity.Name, entity.Date, entity.EndDate, entity.HolidayType, entity.IsRecurring, entity.Description, entity.CreatedAtUtc);
    }

    public async Task DeleteHolidayAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Holidays.FirstOrDefaultAsync(h => h.Id == id && h.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Holiday), id);
        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportHolidaysAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var name = row.Get("Name").Trim();
            if (string.IsNullOrWhiteSpace(name) || !DateOnly.TryParse(row.Get("Date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, name, "Valid Name and Date (yyyy-MM-dd) are required."));
                continue;
            }
            DateOnly? endDate = DateOnly.TryParse(row.Get("EndDate"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var ed) ? ed : null;
            var hType = Enum.TryParse<HolidayType>(row.Get("HolidayType", "Institutional"), true, out var ht) ? ht : HolidayType.Institutional;
            dbContext.Holidays.Add(Holiday.Create(tenantId, null, null, name, date, endDate, hType, row.GetBool("IsRecurring", false), row.Get("Description")));
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportHolidaysAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetHolidaysAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("holidays.xlsx", "Holidays", ["Name", "Date", "End Date", "Type", "Recurring", "Description"],
            data.Items.Select(h => (IReadOnlyList<object?>)[h.Name, h.Date, h.EndDate, h.HolidayType.ToString(), h.IsRecurring, h.Description]).ToList());
    }

    public async Task<IReadOnlyList<WorkingDayDto>> GetWorkingDaysAsync(Guid? collegeId, Guid? campusId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);

        var configs = await dbContext.WorkingDayConfigs.IgnoreQueryFilters().AsNoTracking()
            .Where(w => !w.IsDeleted && w.TenantId == tenantId && w.CampusId == campusId)
            .OrderBy(w => w.DayOfWeek)
            .ToListAsync(cancellationToken);

        if (configs.Count == 0)
        {
            // Return default Mon–Fri working schedule template when none persisted yet
            return Enumerable.Range(0, 7).Select(day =>
            {
                var isWork = day is >= 1 and <= 5;
                var isHalf = day == 6;
                return new WorkingDayDto(Guid.Empty, campusId, day, ((DayOfWeek)day).ToString(), isWork, isHalf, "09:00", "17:00", null);
            }).ToList();
        }

        return configs.Select(w => new WorkingDayDto(
            w.Id, w.CampusId, w.DayOfWeek, ((DayOfWeek)w.DayOfWeek).ToString(),
            w.IsWorkingDay, w.IsHalfDay, w.StartTime, w.EndTime, w.Notes)).ToList();
    }

    public async Task<IReadOnlyList<WorkingDayDto>> UpsertWorkingDaysAsync(BulkUpsertWorkingDaysRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var existing = await dbContext.WorkingDayConfigs
            .Where(w => w.TenantId == tenantId && w.CampusId == request.CampusId)
            .ToListAsync(cancellationToken);

        foreach (var dayReq in request.Days)
        {
            var match = existing.FirstOrDefault(x => x.DayOfWeek == dayReq.DayOfWeek);
            if (match is null)
            {
                dbContext.WorkingDayConfigs.Add(WorkingDayConfig.Create(
                    tenantId, request.CampusId, dayReq.DayOfWeek, dayReq.IsWorkingDay, dayReq.IsHalfDay,
                    dayReq.StartTime, dayReq.EndTime, dayReq.Notes));
            }
            else
            {
                match.Update(dayReq.IsWorkingDay, dayReq.IsHalfDay, dayReq.StartTime, dayReq.EndTime, dayReq.Notes);
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("WORKING_DAYS_UPDATED", nameof(WorkingDayConfig), tenantId.ToString(),
            new { request.CampusId, Days = request.Days.Count }, tenantId, cancellationToken: cancellationToken);

        return await GetWorkingDaysAsync(tenantId, request.CampusId, cancellationToken);
    }

    public async Task<PagedResponse<AcademicCalendarEventDto>> GetCalendarEventsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.AcademicCalendarEvents.IgnoreQueryFilters().AsNoTracking()
            .Where(e => !e.IsDeleted && e.TenantId == tenantId);

        if (request.ParentId.HasValue) query = query.Where(e => e.AcademicYearId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(e => e.Title.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(e => e.StartDate)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var yIds = rows.Select(r => r.AcademicYearId).Distinct().ToList();
        var sIds = rows.Where(r => r.SemesterId.HasValue).Select(r => r.SemesterId!.Value).Distinct().ToList();
        var years = await dbContext.AcademicYears.IgnoreQueryFilters().AsNoTracking().Where(y => yIds.Contains(y.Id)).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.IgnoreQueryFilters().AsNoTracking().Where(s => sIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);

        var items = rows.Select(e => new AcademicCalendarEventDto(
            e.Id, e.AcademicYearId, years.GetValueOrDefault(e.AcademicYearId, "Unknown"),
            e.SemesterId, e.SemesterId.HasValue ? sems.GetValueOrDefault(e.SemesterId.Value) : null,
            e.Title, e.EventType, e.StartDate, e.EndDate, e.Description, e.IsPublished, e.CreatedAtUtc)).ToList();

        return new PagedResponse<AcademicCalendarEventDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<AcademicCalendarEventDto> CreateCalendarEventAsync(UpsertAcademicCalendarEventRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.AcademicYears.AnyAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);

        var entity = AcademicCalendarEvent.Create(tenantId, request.AcademicYearId, request.SemesterId, request.Title, request.EventType, request.StartDate, request.EndDate, request.Description, request.IsPublished);
        dbContext.AcademicCalendarEvents.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("CALENDAR_EVENT_CREATED", nameof(AcademicCalendarEvent), entity.Id.ToString(), new { entity.Title, entity.StartDate }, tenantId, cancellationToken: cancellationToken);

        return (await GetCalendarEventsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Title, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<AcademicCalendarEventDto> UpdateCalendarEventAsync(Guid id, UpsertAcademicCalendarEventRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.AcademicCalendarEvents.FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AcademicCalendarEvent), id);

        entity.Update(request.AcademicYearId, request.SemesterId, request.Title, request.EventType, request.StartDate, request.EndDate, request.Description, request.IsPublished);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await GetCalendarEventsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Title, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteCalendarEventAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.AcademicCalendarEvents.FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AcademicCalendarEvent), id);
        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportCalendarEventsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var yearByCode = await dbContext.AcademicYears.AsNoTracking()
            .Where(y => y.TenantId == tenantId).ToDictionaryAsync(y => y.Code, y => y.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var title = row.Get("Title").Trim();
            var yearCode = row.Get("AcademicYearCode").Trim();
            if (string.IsNullOrWhiteSpace(title)
                || !yearByCode.TryGetValue(yearCode, out var yearId)
                || !DateOnly.TryParse(row.Get("StartDate"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, title, "Valid Title, AcademicYearCode, and StartDate (yyyy-MM-dd) required."));
                continue;
            }
            DateOnly? end = DateOnly.TryParse(row.Get("EndDate"), CultureInfo.InvariantCulture, DateTimeStyles.None, out var ed) ? ed : null;
            var etype = Enum.TryParse<CalendarEventType>(row.Get("EventType", "Other"), true, out var et) ? et : CalendarEventType.Other;
            dbContext.AcademicCalendarEvents.Add(AcademicCalendarEvent.Create(tenantId, yearId, null, title, etype, start, end, row.Get("Description"), true));
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportCalendarEventsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetCalendarEventsAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("academic-calendar.xlsx", "CalendarEvents", ["Title", "Academic Year", "Semester", "Type", "Start Date", "End Date", "Published"],
            data.Items.Select(e => (IReadOnlyList<object?>)[e.Title, e.AcademicYearName, e.SemesterName, e.EventType.ToString(), e.StartDate, e.EndDate, e.IsPublished]).ToList());
    }
}
