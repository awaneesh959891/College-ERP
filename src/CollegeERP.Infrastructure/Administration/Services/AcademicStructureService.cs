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

public sealed class AcademicStructureService(
    CollegeErpDbContext dbContext,
    ICurrentTenantService currentTenantService,
    ICurrentUserService currentUserService,
    ITenantAccessGuard tenantAccessGuard,
    ITenantExecutionScope tenantExecutionScope,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IAcademicStructureService
{
    private AdminTenantResolver Resolver => new(dbContext, currentTenantService, tenantAccessGuard, tenantExecutionScope);

    // ────────────── DEPARTMENTS ──────────────
    public async Task<PagedResponse<DepartmentDto>> GetDepartmentsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Departments.IgnoreQueryFilters().AsNoTracking()
            .Where(d => !d.IsDeleted && d.TenantId == tenantId);

        if (request.IsActive.HasValue) query = query.Where(d => d.IsActive == request.IsActive.Value);
        if (request.ParentId.HasValue) query = query.Where(d => d.CampusId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(d => d.Code.Contains(term) || d.Name.Contains(term) || (d.HeadOfDepartmentName != null && d.HeadOfDepartmentName.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var desc = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() switch
        {
            "code" => desc ? query.OrderByDescending(d => d.Code) : query.OrderBy(d => d.Code),
            _ => desc ? query.OrderByDescending(d => d.Name) : query.OrderBy(d => d.Name)
        };

        var rows = await query.Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var campusIds = rows.Where(r => r.CampusId.HasValue).Select(r => r.CampusId!.Value).Distinct().ToList();
        var campusNames = await dbContext.Campuses.IgnoreQueryFilters().AsNoTracking()
            .Where(c => campusIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var items = rows.Select(d => new DepartmentDto(
            d.Id, d.CampusId, d.CampusId.HasValue ? campusNames.GetValueOrDefault(d.CampusId.Value) : null,
            d.Code, d.Name, d.ShortName, d.HeadOfDepartmentName, d.Email, d.PhoneNumber, d.Description, d.IsActive, d.CreatedAtUtc)).ToList();

        return new PagedResponse<DepartmentDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<DepartmentDto> CreateDepartmentAsync(UpsertDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Departments.AnyAsync(d => d.TenantId == tenantId && d.Code == code, cancellationToken))
            throw new ConflictException($"Department code '{code}' already exists.");

        if (request.CampusId.HasValue)
            await EnsureCampusExistsAsync(tenantId, request.CampusId.Value, cancellationToken);

        var entity = Department.Create(tenantId, request.CampusId, code, request.Name, request.ShortName,
            request.HeadOfDepartmentName, request.Email, request.PhoneNumber, request.Description, request.IsActive);

        dbContext.Departments.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("DEPARTMENT_CREATED", nameof(Department), entity.Id.ToString(), new { entity.Code, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetDepartmentsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<DepartmentDto> UpdateDepartmentAsync(Guid id, UpsertDepartmentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Department), id);

        if (request.CampusId.HasValue)
            await EnsureCampusExistsAsync(tenantId, request.CampusId.Value, cancellationToken);

        entity.Update(request.CampusId, request.Name, request.ShortName, request.HeadOfDepartmentName, request.Email, request.PhoneNumber, request.Description, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("DEPARTMENT_UPDATED", nameof(Department), entity.Id.ToString(), new { entity.Code, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetDepartmentsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteDepartmentAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Department), id);

        if (await dbContext.AcademicPrograms.AnyAsync(p => p.TenantId == tenantId && p.DepartmentId == id, cancellationToken))
            throw new ConflictException("Cannot delete department while academic programs depend on it.");

        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("DEPARTMENT_DELETED", nameof(Department), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportDepartmentsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var existingCodes = (await dbContext.Departments.Where(d => d.TenantId == tenantId).Select(d => d.Code).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var campusByCode = await dbContext.Campuses.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Code, c => c.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var code = row.Get("Code").Trim().ToUpperInvariant();
            var name = row.Get("Name").Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Code and Name are required."));
                continue;
            }
            if (existingCodes.Contains(code))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Duplicate department code."));
                continue;
            }

            Guid? campusId = null;
            var campusCode = row.Get("CampusCode");
            if (!string.IsNullOrWhiteSpace(campusCode))
            {
                if (!campusByCode.TryGetValue(campusCode.Trim(), out var cid))
                {
                    errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, $"CampusCode '{campusCode}' not found."));
                    continue;
                }
                campusId = cid;
            }

            dbContext.Departments.Add(Department.Create(
                tenantId, campusId, code, name, row.Get("ShortName"), row.Get("HeadOfDepartmentName"),
                row.Get("Email"), row.Get("PhoneNumber"), row.Get("Description")));
            existingCodes.Add(code);
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("DEPARTMENTS_BULK_IMPORTED", nameof(Department), "bulk", new { rows.Count, imported, Errors = errors.Count }, tenantId, cancellationToken: cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportDepartmentsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetDepartmentsAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, SearchTerm = request.SearchTerm, IsActive = request.IsActive, PageNumber = 1, PageSize = 500 }, cancellationToken);
        await auditLogger.LogAsync("DEPARTMENTS_EXPORTED", nameof(Department), "export", new { Count = data.Items.Count }, request.CollegeId ?? currentTenantService.TenantId, cancellationToken: cancellationToken);
        return XlsxWorkbookBuilder.Build("departments.xlsx", "Departments", ["Code", "Name", "Short Name", "Campus", "HOD", "Email", "Active"],
            data.Items.Select(d => (IReadOnlyList<object?>)[d.Code, d.Name, d.ShortName, d.CampusName, d.HeadOfDepartmentName, d.Email, d.IsActive]).ToList());
    }

    // ────────────── PROGRAMS ──────────────
    public async Task<PagedResponse<AcademicProgramDto>> GetProgramsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.AcademicPrograms.IgnoreQueryFilters().AsNoTracking()
            .Where(p => !p.IsDeleted && p.TenantId == tenantId);

        if (request.IsActive.HasValue) query = query.Where(p => p.IsActive == request.IsActive.Value);
        if (request.ParentId.HasValue) query = query.Where(p => p.DepartmentId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(p => p.Code.Contains(term) || p.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var desc = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() == "code"
            ? (desc ? query.OrderByDescending(p => p.Code) : query.OrderBy(p => p.Code))
            : (desc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name));

        var rows = await query.Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var deptIds = rows.Select(r => r.DepartmentId).Distinct().ToList();
        var depts = await dbContext.Departments.IgnoreQueryFilters().AsNoTracking()
            .Where(d => deptIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var items = rows.Select(p => new AcademicProgramDto(
            p.Id, p.DepartmentId, depts.GetValueOrDefault(p.DepartmentId, "Unknown"), p.Code, p.Name,
            p.DegreeLevel, p.DurationYears, p.TotalSemesters, p.TotalCredits, p.Description, p.IsActive, p.CreatedAtUtc)).ToList();

        return new PagedResponse<AcademicProgramDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<AcademicProgramDto> CreateProgramAsync(UpsertAcademicProgramRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.AcademicPrograms.AnyAsync(p => p.TenantId == tenantId && p.Code == code, cancellationToken))
            throw new ConflictException($"Program code '{code}' already exists.");

        await EnsureDepartmentExistsAsync(tenantId, request.DepartmentId, cancellationToken);

        var entity = AcademicProgram.Create(tenantId, request.DepartmentId, code, request.Name, request.DegreeLevel,
            request.DurationYears, request.TotalSemesters, request.TotalCredits, request.Description, request.IsActive);
        dbContext.AcademicPrograms.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("PROGRAM_CREATED", nameof(AcademicProgram), entity.Id.ToString(), new { entity.Code, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetProgramsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<AcademicProgramDto> UpdateProgramAsync(Guid id, UpsertAcademicProgramRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.AcademicPrograms.FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AcademicProgram), id);

        await EnsureDepartmentExistsAsync(tenantId, request.DepartmentId, cancellationToken);
        entity.Update(request.DepartmentId, request.Name, request.DegreeLevel, request.DurationYears, request.TotalSemesters, request.TotalCredits, request.Description, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("PROGRAM_UPDATED", nameof(AcademicProgram), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);

        return (await GetProgramsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteProgramAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.AcademicPrograms.FirstOrDefaultAsync(p => p.Id == id && p.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AcademicProgram), id);
        if (await dbContext.Courses.AnyAsync(c => c.TenantId == tenantId && c.ProgramId == id, cancellationToken))
            throw new ConflictException("Cannot delete program while courses depend on it.");

        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("PROGRAM_DELETED", nameof(AcademicProgram), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportProgramsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var existingCodes = (await dbContext.AcademicPrograms.Where(p => p.TenantId == tenantId).Select(p => p.Code).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var deptByCode = await dbContext.Departments.AsNoTracking()
            .Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Code, d => d.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var code = row.Get("Code").Trim().ToUpperInvariant();
            var name = row.Get("Name").Trim();
            var deptCode = row.Get("DepartmentCode").Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) || !deptByCode.TryGetValue(deptCode, out var deptId))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Valid Code, Name, and existing DepartmentCode are required."));
                continue;
            }
            if (existingCodes.Contains(code))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Duplicate program code."));
                continue;
            }
            var degree = Enum.TryParse<DegreeLevel>(row.Get("DegreeLevel", "Undergraduate"), true, out var dLevel) ? dLevel : DegreeLevel.Undergraduate;
            dbContext.AcademicPrograms.Add(AcademicProgram.Create(
                tenantId, deptId, code, name, degree,
                row.GetInt("DurationYears", 4), row.GetInt("TotalSemesters", 8), row.GetInt("TotalCredits", 160), row.Get("Description")));
            existingCodes.Add(code);
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("PROGRAMS_BULK_IMPORTED", nameof(AcademicProgram), "bulk", new { rows.Count, imported }, tenantId, cancellationToken: cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportProgramsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetProgramsAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, SearchTerm = request.SearchTerm, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("programs.xlsx", "Programs", ["Code", "Name", "Department", "Degree", "Years", "Semesters", "Credits", "Active"],
            data.Items.Select(p => (IReadOnlyList<object?>)[p.Code, p.Name, p.DepartmentName, p.DegreeLevel.ToString(), p.DurationYears, p.TotalSemesters, p.TotalCredits, p.IsActive]).ToList());
    }

    // ────────────── COURSES ──────────────
    public async Task<PagedResponse<CourseDto>> GetCoursesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Courses.IgnoreQueryFilters().AsNoTracking()
            .Where(c => !c.IsDeleted && c.TenantId == tenantId);

        if (request.IsActive.HasValue) query = query.Where(c => c.IsActive == request.IsActive.Value);
        if (request.ParentId.HasValue) query = query.Where(c => c.ProgramId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(c => c.Code.Contains(term) || c.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var desc = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() == "code"
            ? (desc ? query.OrderByDescending(c => c.Code) : query.OrderBy(c => c.Code))
            : (desc ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name));

        var rows = await query.Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var progIds = rows.Select(r => r.ProgramId).Distinct().ToList();
        var progs = await dbContext.AcademicPrograms.IgnoreQueryFilters().AsNoTracking()
            .Where(p => progIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var items = rows.Select(c => new CourseDto(
            c.Id, c.ProgramId, progs.GetValueOrDefault(c.ProgramId, "Unknown"), c.Code, c.Name,
            c.Description, c.DeliveryMode, c.IntakeCapacity, c.IsActive, c.CreatedAtUtc)).ToList();

        return new PagedResponse<CourseDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<CourseDto> CreateCourseAsync(UpsertCourseRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Courses.AnyAsync(c => c.TenantId == tenantId && c.Code == code, cancellationToken))
            throw new ConflictException($"Course code '{code}' already exists.");

        if (!await dbContext.AcademicPrograms.AnyAsync(p => p.Id == request.ProgramId && p.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicProgram), request.ProgramId);

        var entity = Course.Create(tenantId, request.ProgramId, code, request.Name, request.Description, request.DeliveryMode, request.IntakeCapacity, request.IsActive);
        dbContext.Courses.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("COURSE_CREATED", nameof(Course), entity.Id.ToString(), new { entity.Code, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetCoursesAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<CourseDto> UpdateCourseAsync(Guid id, UpsertCourseRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), id);

        if (!await dbContext.AcademicPrograms.AnyAsync(p => p.Id == request.ProgramId && p.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicProgram), request.ProgramId);

        entity.Update(request.ProgramId, request.Name, request.Description, request.DeliveryMode, request.IntakeCapacity, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("COURSE_UPDATED", nameof(Course), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);

        return (await GetCoursesAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteCourseAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Courses.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Course), id);
        if (await dbContext.Branches.AnyAsync(b => b.TenantId == tenantId && b.CourseId == id, cancellationToken))
            throw new ConflictException("Cannot delete course while branches depend on it.");

        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("COURSE_DELETED", nameof(Course), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportCoursesAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var existingCodes = (await dbContext.Courses.Where(c => c.TenantId == tenantId).Select(c => c.Code).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var progByCode = await dbContext.AcademicPrograms.AsNoTracking()
            .Where(p => p.TenantId == tenantId).ToDictionaryAsync(p => p.Code, p => p.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var code = row.Get("Code").Trim().ToUpperInvariant();
            var name = row.Get("Name").Trim();
            var progCode = row.Get("ProgramCode").Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) || !progByCode.TryGetValue(progCode, out var progId))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Valid Code, Name, and existing ProgramCode are required."));
                continue;
            }
            if (existingCodes.Contains(code))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Duplicate course code."));
                continue;
            }
            var mode = Enum.TryParse<CourseDeliveryMode>(row.Get("DeliveryMode", "FullTime"), true, out var dm) ? dm : CourseDeliveryMode.FullTime;
            dbContext.Courses.Add(Course.Create(tenantId, progId, code, name, row.Get("Description"), mode, row.GetInt("IntakeCapacity", 120)));
            existingCodes.Add(code);
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportCoursesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetCoursesAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, SearchTerm = request.SearchTerm, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("courses.xlsx", "Courses", ["Code", "Name", "Program", "Delivery Mode", "Intake", "Active"],
            data.Items.Select(c => (IReadOnlyList<object?>)[c.Code, c.Name, c.ProgramName, c.DeliveryMode.ToString(), c.IntakeCapacity, c.IsActive]).ToList());
    }

    // ────────────── BRANCHES ──────────────
    public async Task<PagedResponse<BranchDto>> GetBranchesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Branches.IgnoreQueryFilters().AsNoTracking()
            .Where(b => !b.IsDeleted && b.TenantId == tenantId);

        if (request.IsActive.HasValue) query = query.Where(b => b.IsActive == request.IsActive.Value);
        if (request.ParentId.HasValue) query = query.Where(b => b.CourseId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(b => b.Code.Contains(term) || b.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(b => b.Name)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var courseIds = rows.Select(r => r.CourseId).Distinct().ToList();
        var deptIds = rows.Where(r => r.DepartmentId.HasValue).Select(r => r.DepartmentId!.Value).Distinct().ToList();

        var courses = await dbContext.Courses.IgnoreQueryFilters().AsNoTracking().Where(c => courseIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var depts = await dbContext.Departments.IgnoreQueryFilters().AsNoTracking().Where(d => deptIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var items = rows.Select(b => new BranchDto(
            b.Id, b.CourseId, courses.GetValueOrDefault(b.CourseId, "Unknown"),
            b.DepartmentId, b.DepartmentId.HasValue ? depts.GetValueOrDefault(b.DepartmentId.Value) : null,
            b.Code, b.Name, b.SpecializationArea, b.IntakeCapacity, b.IsActive, b.CreatedAtUtc)).ToList();

        return new PagedResponse<BranchDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<BranchDto> CreateBranchAsync(UpsertBranchRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Branches.AnyAsync(b => b.TenantId == tenantId && b.Code == code, cancellationToken))
            throw new ConflictException($"Branch code '{code}' already exists.");

        if (!await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Course), request.CourseId);
        if (request.DepartmentId.HasValue)
            await EnsureDepartmentExistsAsync(tenantId, request.DepartmentId.Value, cancellationToken);

        var entity = Branch.Create(tenantId, request.CourseId, request.DepartmentId, code, request.Name, request.SpecializationArea, request.IntakeCapacity, request.IsActive);
        dbContext.Branches.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("BRANCH_CREATED", nameof(Branch), entity.Id.ToString(), new { entity.Code, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetBranchesAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<BranchDto> UpdateBranchAsync(Guid id, UpsertBranchRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Branches.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), id);

        if (!await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Course), request.CourseId);
        if (request.DepartmentId.HasValue)
            await EnsureDepartmentExistsAsync(tenantId, request.DepartmentId.Value, cancellationToken);

        entity.Update(request.CourseId, request.DepartmentId, request.Name, request.SpecializationArea, request.IntakeCapacity, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("BRANCH_UPDATED", nameof(Branch), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);

        return (await GetBranchesAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteBranchAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Branches.FirstOrDefaultAsync(b => b.Id == id && b.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Branch), id);
        if (await dbContext.Sections.AnyAsync(s => s.TenantId == tenantId && s.BranchId == id, cancellationToken))
            throw new ConflictException("Cannot delete branch while sections depend on it.");

        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("BRANCH_DELETED", nameof(Branch), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportBranchesAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var existingCodes = (await dbContext.Branches.Where(b => b.TenantId == tenantId).Select(b => b.Code).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var courseByCode = await dbContext.Courses.AsNoTracking()
            .Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Code, c => c.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var code = row.Get("Code").Trim().ToUpperInvariant();
            var name = row.Get("Name").Trim();
            var courseCode = row.Get("CourseCode").Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) || !courseByCode.TryGetValue(courseCode, out var courseId))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Valid Code, Name, and existing CourseCode are required."));
                continue;
            }
            if (existingCodes.Contains(code))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Duplicate branch code."));
                continue;
            }
            dbContext.Branches.Add(Branch.Create(tenantId, courseId, null, code, name, row.Get("SpecializationArea"), row.GetInt("IntakeCapacity", 60)));
            existingCodes.Add(code);
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportBranchesAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetBranchesAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, SearchTerm = request.SearchTerm, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("branches.xlsx", "Branches", ["Code", "Name", "Course", "Specialization", "Intake", "Active"],
            data.Items.Select(b => (IReadOnlyList<object?>)[b.Code, b.Name, b.CourseName, b.SpecializationArea, b.IntakeCapacity, b.IsActive]).ToList());
    }

    // ────────────── SUBJECTS ──────────────
    public async Task<PagedResponse<SubjectDto>> GetSubjectsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Subjects.IgnoreQueryFilters().AsNoTracking()
            .Where(s => !s.IsDeleted && s.TenantId == tenantId);

        if (request.IsActive.HasValue) query = query.Where(s => s.IsActive == request.IsActive.Value);
        if (request.ParentId.HasValue) query = query.Where(s => s.DepartmentId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(s => s.Code.Contains(term) || s.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(s => s.SemesterNumber).ThenBy(s => s.Code)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var deptIds = rows.Select(r => r.DepartmentId).Distinct().ToList();
        var branchIds = rows.Where(r => r.BranchId.HasValue).Select(r => r.BranchId!.Value).Distinct().ToList();
        var depts = await dbContext.Departments.IgnoreQueryFilters().AsNoTracking().Where(d => deptIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var branches = await dbContext.Branches.IgnoreQueryFilters().AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var items = rows.Select(s => new SubjectDto(
            s.Id, s.DepartmentId, depts.GetValueOrDefault(s.DepartmentId, "Unknown"),
            s.BranchId, s.BranchId.HasValue ? branches.GetValueOrDefault(s.BranchId.Value) : null,
            s.SemesterNumber, s.Code, s.Name, s.SubjectType, s.Credits, s.MaxMarks, s.PassingMarks, s.WeeklyHours, s.IsElective, s.IsActive, s.CreatedAtUtc)).ToList();

        return new PagedResponse<SubjectDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<SubjectDto> CreateSubjectAsync(UpsertSubjectRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Subjects.AnyAsync(s => s.TenantId == tenantId && s.Code == code, cancellationToken))
            throw new ConflictException($"Subject code '{code}' already exists.");

        await EnsureDepartmentExistsAsync(tenantId, request.DepartmentId, cancellationToken);
        if (request.BranchId.HasValue && !await dbContext.Branches.AnyAsync(b => b.Id == request.BranchId.Value && b.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Branch), request.BranchId.Value);

        var entity = Subject.Create(tenantId, request.DepartmentId, request.BranchId, request.SemesterNumber, code, request.Name,
            request.SubjectType, request.Credits, request.MaxMarks, request.PassingMarks, request.WeeklyHours, request.IsElective, request.IsActive);
        dbContext.Subjects.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("SUBJECT_CREATED", nameof(Subject), entity.Id.ToString(), new { entity.Code, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetSubjectsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<SubjectDto> UpdateSubjectAsync(Guid id, UpsertSubjectRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Subjects.FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Subject), id);

        await EnsureDepartmentExistsAsync(tenantId, request.DepartmentId, cancellationToken);
        if (request.BranchId.HasValue && !await dbContext.Branches.AnyAsync(b => b.Id == request.BranchId.Value && b.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Branch), request.BranchId.Value);

        entity.Update(request.DepartmentId, request.BranchId, request.SemesterNumber, request.Name, request.SubjectType,
            request.Credits, request.MaxMarks, request.PassingMarks, request.WeeklyHours, request.IsElective, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("SUBJECT_UPDATED", nameof(Subject), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);

        return (await GetSubjectsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteSubjectAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Subjects.FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Subject), id);

        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("SUBJECT_DELETED", nameof(Subject), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<BulkImportResultDto> ImportSubjectsAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var existingCodes = (await dbContext.Subjects.Where(s => s.TenantId == tenantId).Select(s => s.Code).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var deptByCode = await dbContext.Departments.AsNoTracking()
            .Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Code, d => d.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var errors = new List<BulkImportRowErrorDto>();
        var imported = 0;

        foreach (var row in rows)
        {
            var code = row.Get("Code").Trim().ToUpperInvariant();
            var name = row.Get("Name").Trim();
            var deptCode = row.Get("DepartmentCode").Trim();
            if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(name) || !deptByCode.TryGetValue(deptCode, out var deptId))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Valid Code, Name, and existing DepartmentCode are required."));
                continue;
            }
            if (existingCodes.Contains(code))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, code, "Duplicate subject code."));
                continue;
            }
            var stype = Enum.TryParse<SubjectType>(row.Get("SubjectType", "Theory"), true, out var st) ? st : SubjectType.Theory;
            dbContext.Subjects.Add(Subject.Create(
                tenantId, deptId, null, row.GetInt("SemesterNumber", 1), code, name, stype,
                row.GetDecimal("Credits", 4m), row.GetInt("MaxMarks", 100), row.GetInt("PassingMarks", 40),
                row.GetInt("WeeklyHours", 4), row.GetBool("IsElective", false)));
            existingCodes.Add(code);
            imported++;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new BulkImportResultDto(rows.Count, imported, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportSubjectsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetSubjectsAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, SearchTerm = request.SearchTerm, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("subjects.xlsx", "Subjects", ["Code", "Name", "Department", "Sem", "Type", "Credits", "MaxMarks", "Active"],
            data.Items.Select(s => (IReadOnlyList<object?>)[s.Code, s.Name, s.DepartmentName, s.SemesterNumber, s.SubjectType.ToString(), s.Credits, s.MaxMarks, s.IsActive]).ToList());
    }

    // ────────────── SECTIONS ──────────────
    public async Task<PagedResponse<SectionDto>> GetSectionsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.Sections.IgnoreQueryFilters().AsNoTracking()
            .Where(s => !s.IsDeleted && s.TenantId == tenantId);

        if (request.ParentId.HasValue) query = query.Where(s => s.BranchId == request.ParentId.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(s => s.Code.Contains(term) || s.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(s => s.Code)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 500))
            .Take(Math.Clamp(request.PageSize, 1, 500)).ToListAsync(cancellationToken);

        var branchIds = rows.Select(r => r.BranchId).Distinct().ToList();
        var yearIds = rows.Select(r => r.AcademicYearId).Distinct().ToList();
        var semIds = rows.Where(r => r.SemesterId.HasValue).Select(r => r.SemesterId!.Value).Distinct().ToList();
        var roomIds = rows.Where(r => r.DefaultClassroomId.HasValue).Select(r => r.DefaultClassroomId!.Value).Distinct().ToList();

        var branches = await dbContext.Branches.IgnoreQueryFilters().AsNoTracking().Where(b => branchIds.Contains(b.Id)).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var years = await dbContext.AcademicYears.IgnoreQueryFilters().AsNoTracking().Where(y => yearIds.Contains(y.Id)).ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);
        var sems = await dbContext.Semesters.IgnoreQueryFilters().AsNoTracking().Where(s => semIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => s.Name, cancellationToken);
        var rooms = await dbContext.Classrooms.IgnoreQueryFilters().AsNoTracking().Where(c => roomIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        var items = rows.Select(s => new SectionDto(
            s.Id, s.BranchId, branches.GetValueOrDefault(s.BranchId, "Unknown"),
            s.AcademicYearId, years.GetValueOrDefault(s.AcademicYearId, "Unknown"),
            s.SemesterId, s.SemesterId.HasValue ? sems.GetValueOrDefault(s.SemesterId.Value) : null,
            s.Code, s.Name, s.MaxStrength, s.ClassAdvisorName,
            s.DefaultClassroomId, s.DefaultClassroomId.HasValue ? rooms.GetValueOrDefault(s.DefaultClassroomId.Value) : null,
            s.IsActive, s.CreatedAtUtc)).ToList();

        return new PagedResponse<SectionDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<SectionDto> CreateSectionAsync(UpsertSectionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.Sections.AnyAsync(s => s.TenantId == tenantId && s.Code == code, cancellationToken))
            throw new ConflictException($"Section code '{code}' already exists.");

        if (!await dbContext.Branches.AnyAsync(b => b.Id == request.BranchId && b.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Branch), request.BranchId);
        if (!await dbContext.AcademicYears.AnyAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);

        var entity = Section.Create(tenantId, request.BranchId, request.AcademicYearId, request.SemesterId,
            code, request.Name, request.MaxStrength, request.ClassAdvisorName, request.DefaultClassroomId, request.IsActive);
        dbContext.Sections.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("SECTION_CREATED", nameof(Section), entity.Id.ToString(), new { entity.Code, entity.Name }, tenantId, cancellationToken: cancellationToken);

        return (await GetSectionsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task<SectionDto> UpdateSectionAsync(Guid id, UpsertSectionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Sections.FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Section), id);

        entity.Update(request.BranchId, request.AcademicYearId, request.SemesterId, request.Name, request.MaxStrength,
            request.ClassAdvisorName, request.DefaultClassroomId, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("SECTION_UPDATED", nameof(Section), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);

        return (await GetSectionsAsync(new AdminPagedFilterRequest { CollegeId = tenantId, SearchTerm = entity.Code, PageSize = 10 }, cancellationToken)).Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteSectionAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.Sections.FirstOrDefaultAsync(s => s.Id == id && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Section), id);

        entity.SoftDelete(dateTimeProvider.UtcNow, Actor);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("SECTION_DELETED", nameof(Section), entity.Id.ToString(), new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<ExcelExportFileDto> ExportSectionsAsync(AdminPagedFilterRequest request, CancellationToken cancellationToken = default)
    {
        var data = await GetSectionsAsync(new AdminPagedFilterRequest { CollegeId = request.CollegeId, SearchTerm = request.SearchTerm, PageNumber = 1, PageSize = 500 }, cancellationToken);
        return XlsxWorkbookBuilder.Build("sections.xlsx", "Sections", ["Code", "Name", "Branch", "Academic Year", "Strength", "Advisor", "Active"],
            data.Items.Select(s => (IReadOnlyList<object?>)[s.Code, s.Name, s.BranchName, s.AcademicYearName, s.MaxStrength, s.ClassAdvisorName, s.IsActive]).ToList());
    }

    private string? Actor => currentUserService.Email ?? currentUserService.UserId;

    private async Task EnsureCampusExistsAsync(Guid tenantId, Guid campusId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Campuses.IgnoreQueryFilters().AnyAsync(c => !c.IsDeleted && c.Id == campusId && c.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Campus), campusId);
    }

    private async Task EnsureDepartmentExistsAsync(Guid tenantId, Guid departmentId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Departments.AnyAsync(d => d.Id == departmentId && d.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Department), departmentId);
    }
}
