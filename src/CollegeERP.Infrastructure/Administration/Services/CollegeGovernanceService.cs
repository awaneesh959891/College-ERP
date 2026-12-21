using System.Text.Json;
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

public sealed class CollegeGovernanceService(
    CollegeErpDbContext dbContext,
    ICurrentTenantService currentTenantService,
    ICurrentUserService currentUserService,
    ITenantAccessGuard tenantAccessGuard,
    ITenantExecutionScope tenantExecutionScope,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : ICollegeGovernanceService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private AdminTenantResolver Resolver => new(dbContext, currentTenantService, tenantAccessGuard, tenantExecutionScope);

    public async Task<AdminOverviewDto> GetOverviewAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, allowFirstActiveFallbackForPlatformRead: true, cancellationToken);
        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(College), tenantId);

        var campuses = await dbContext.Campuses.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var departments = await dbContext.Departments.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var programs = await dbContext.AcademicPrograms.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var courses = await dbContext.Courses.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var branches = await dbContext.Branches.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var subjects = await dbContext.Subjects.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var sections = await dbContext.Sections.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var buildings = await dbContext.Buildings.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var classrooms = await dbContext.Classrooms.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var holidays = await dbContext.Holidays.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var eventsCount = await dbContext.AcademicCalendarEvents.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var publishedNotices = await dbContext.CollegeNotices.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId && x.IsPublished, cancellationToken);
        var templates = await dbContext.DocumentTemplates.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId, cancellationToken);
        var workflows = await dbContext.ApprovalWorkflows.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId && x.IsActive, cancellationToken);
        var workingDays = await dbContext.WorkingDayConfigs.IgnoreQueryFilters().CountAsync(x => !x.IsDeleted && x.TenantId == tenantId && x.IsWorkingDay, cancellationToken);

        var currentYear = await dbContext.AcademicYears
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(y => !y.IsDeleted && y.TenantId == tenantId && y.IsCurrent)
            .Select(y => y.Name)
            .FirstOrDefaultAsync(cancellationToken);

        var currentSem = await dbContext.Semesters
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.TenantId == tenantId && s.IsCurrent)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken);

        return new AdminOverviewDto(
            tenantId,
            college.Name,
            campuses,
            departments,
            programs,
            courses,
            branches,
            subjects,
            sections,
            buildings,
            classrooms,
            holidays,
            eventsCount,
            publishedNotices,
            templates,
            workflows,
            workingDays,
            currentYear,
            currentSem);
    }

    public async Task<PagedResponse<CollegeNoticeDto>> GetNoticesAsync(
        AdminPagedFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, allowFirstActiveFallbackForPlatformRead: true, cancellationToken);

        var query = dbContext.CollegeNotices
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(n => !n.IsDeleted && n.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(request.Category) && Enum.TryParse<NoticeCategory>(request.Category, true, out var cat))
        {
            query = query.Where(n => n.Category == cat);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(n => n.Title.Contains(term) || n.Content.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var desc = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "title" => desc ? query.OrderByDescending(n => n.Title) : query.OrderBy(n => n.Title),
            "priority" => desc ? query.OrderByDescending(n => n.Priority) : query.OrderBy(n => n.Priority),
            _ => query.OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.CreatedAtUtc)
        };

        var rows = await query
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 200))
            .Take(Math.Clamp(request.PageSize, 1, 200))
            .ToListAsync(cancellationToken);

        var campusIds = rows.Where(r => r.CampusId.HasValue).Select(r => r.CampusId!.Value).Distinct().ToList();
        var deptIds = rows.Where(r => r.DepartmentId.HasValue).Select(r => r.DepartmentId!.Value).Distinct().ToList();

        var campuses = await dbContext.Campuses.IgnoreQueryFilters().AsNoTracking()
            .Where(c => campusIds.Contains(c.Id)).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var depts = await dbContext.Departments.IgnoreQueryFilters().AsNoTracking()
            .Where(d => deptIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var items = rows.Select(n => new CollegeNoticeDto(
            n.Id,
            n.CampusId,
            n.CampusId.HasValue ? campuses.GetValueOrDefault(n.CampusId.Value) : null,
            n.DepartmentId,
            n.DepartmentId.HasValue ? depts.GetValueOrDefault(n.DepartmentId.Value) : null,
            n.Title,
            n.Content,
            n.Category,
            n.Priority,
            n.TargetAudience,
            n.PublishedAtUtc,
            n.ExpiresAtUtc,
            n.IsPinned,
            n.IsPublished,
            n.CreatedAtUtc)).ToList();

        return new PagedResponse<CollegeNoticeDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<CollegeNoticeDto> CreateNoticeAsync(
        UpsertCollegeNoticeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        await ValidateOptionalNoticeRefsAsync(tenantId, request.CampusId, request.DepartmentId, cancellationToken);
        var entity = CollegeNotice.Create(
            tenantId,
            request.CampusId,
            request.DepartmentId,
            request.Title,
            request.Content,
            request.Category,
            request.Priority,
            request.TargetAudience,
            request.ExpiresAtUtc,
            request.IsPinned,
            request.IsPublished,
            dateTimeProvider.UtcNow);

        dbContext.CollegeNotices.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("COLLEGE_NOTICE_CREATED", nameof(CollegeNotice), entity.Id.ToString(),
            new { entity.Title, entity.Category, entity.IsPublished }, tenantId, cancellationToken: cancellationToken);

        return (await GetNoticesAsync(new AdminPagedFilterRequest { CollegeId = tenantId, PageSize = 1, SearchTerm = entity.Title }, cancellationToken))
            .Items.First(x => x.Id == entity.Id);
    }

    public async Task<CollegeNoticeDto> UpdateNoticeAsync(
        Guid id,
        UpsertCollegeNoticeRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.CollegeNotices.FirstOrDefaultAsync(n => n.Id == id && n.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(CollegeNotice), id);

        await ValidateOptionalNoticeRefsAsync(tenantId, request.CampusId, request.DepartmentId, cancellationToken);
        entity.Update(
            request.CampusId,
            request.DepartmentId,
            request.Title,
            request.Content,
            request.Category,
            request.Priority,
            request.TargetAudience,
            request.ExpiresAtUtc,
            request.IsPinned,
            request.IsPublished,
            dateTimeProvider.UtcNow);

        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("COLLEGE_NOTICE_UPDATED", nameof(CollegeNotice), entity.Id.ToString(),
            new { entity.Title, entity.IsPublished }, tenantId, cancellationToken: cancellationToken);

        return (await GetNoticesAsync(new AdminPagedFilterRequest { CollegeId = tenantId, PageSize = 20, SearchTerm = entity.Title }, cancellationToken))
            .Items.First(x => x.Id == entity.Id);
    }

    public async Task DeleteNoticeAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.CollegeNotices.FirstOrDefaultAsync(n => n.Id == id && n.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(CollegeNotice), id);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email ?? currentUserService.UserId);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("COLLEGE_NOTICE_DELETED", nameof(CollegeNotice), entity.Id.ToString(),
            new { entity.Title }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<ExcelExportFileDto> ExportNoticesAsync(
        AdminPagedFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var data = await GetNoticesAsync(new AdminPagedFilterRequest
        {
            CollegeId = request.CollegeId,
            SearchTerm = request.SearchTerm,
            Category = request.Category,
            PageNumber = 1,
            PageSize = 500
        }, cancellationToken);

        await auditLogger.LogAsync("COLLEGE_NOTICES_EXPORTED", nameof(CollegeNotice), "export",
            new { Count = data.Items.Count }, request.CollegeId ?? currentTenantService.TenantId, cancellationToken: cancellationToken);

        return XlsxWorkbookBuilder.Build(
            "college-notices.xlsx",
            "Notices",
            ["Title", "Category", "Priority", "Audience", "Pinned", "Published", "Published At"],
            data.Items.Select(n => (IReadOnlyList<object?>)[n.Title, n.Category.ToString(), n.Priority.ToString(), n.TargetAudience.ToString(), n.IsPinned, n.IsPublished, n.PublishedAtUtc]).ToList());
    }

    public async Task<PagedResponse<DocumentTemplateDto>> GetDocumentTemplatesAsync(
        AdminPagedFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.DocumentTemplates
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(t => !t.IsDeleted && t.TenantId == tenantId);

        if (!string.IsNullOrWhiteSpace(request.Category) && Enum.TryParse<DocumentTemplateCategory>(request.Category, true, out var cat))
        {
            query = query.Where(t => t.Category == cat);
        }

        if (request.IsActive.HasValue)
        {
            query = query.Where(t => t.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(t => t.Code.Contains(term) || t.Name.Contains(term) || t.SubjectLine.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var desc = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "code" => desc ? query.OrderByDescending(t => t.Code) : query.OrderBy(t => t.Code),
            _ => desc ? query.OrderByDescending(t => t.Name) : query.OrderBy(t => t.Name)
        };

        var items = await query
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 200))
            .Take(Math.Clamp(request.PageSize, 1, 200))
            .Select(t => new DocumentTemplateDto(
                t.Id,
                t.Code,
                t.Name,
                t.Category,
                t.SubjectLine,
                t.BodyTemplate,
                t.PlaceholdersCsv,
                t.Version,
                t.IsActive,
                t.CreatedAtUtc,
                t.UpdatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResponse<DocumentTemplateDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<DocumentTemplateDto> CreateDocumentTemplateAsync(
        UpsertDocumentTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.DocumentTemplates.AnyAsync(t => t.TenantId == tenantId && t.Code == code, cancellationToken))
        {
            throw new ConflictException($"Document template code '{code}' already exists.");
        }

        var entity = DocumentTemplate.Create(
            tenantId,
            code,
            request.Name,
            request.Category,
            request.SubjectLine,
            request.BodyTemplate,
            request.PlaceholdersCsv,
            request.IsActive);

        dbContext.DocumentTemplates.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("DOCUMENT_TEMPLATE_CREATED", nameof(DocumentTemplate), entity.Id.ToString(),
            new { entity.Code, entity.Name, entity.Category }, tenantId, cancellationToken: cancellationToken);

        return new DocumentTemplateDto(entity.Id, entity.Code, entity.Name, entity.Category, entity.SubjectLine,
            entity.BodyTemplate, entity.PlaceholdersCsv, entity.Version, entity.IsActive, entity.CreatedAtUtc, entity.UpdatedAtUtc);
    }

    public async Task<DocumentTemplateDto> UpdateDocumentTemplateAsync(
        Guid id,
        UpsertDocumentTemplateRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.DocumentTemplates.FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentTemplate), id);

        entity.Update(request.Name, request.Category, request.SubjectLine, request.BodyTemplate, request.PlaceholdersCsv, request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("DOCUMENT_TEMPLATE_UPDATED", nameof(DocumentTemplate), entity.Id.ToString(),
            new { entity.Code, entity.Version }, tenantId, cancellationToken: cancellationToken);

        return new DocumentTemplateDto(entity.Id, entity.Code, entity.Name, entity.Category, entity.SubjectLine,
            entity.BodyTemplate, entity.PlaceholdersCsv, entity.Version, entity.IsActive, entity.CreatedAtUtc, entity.UpdatedAtUtc);
    }

    public async Task DeleteDocumentTemplateAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.DocumentTemplates.FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(DocumentTemplate), id);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email ?? currentUserService.UserId);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("DOCUMENT_TEMPLATE_DELETED", nameof(DocumentTemplate), entity.Id.ToString(),
            new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<ExcelExportFileDto> ExportDocumentTemplatesAsync(
        AdminPagedFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var data = await GetDocumentTemplatesAsync(new AdminPagedFilterRequest
        {
            CollegeId = request.CollegeId,
            SearchTerm = request.SearchTerm,
            PageNumber = 1,
            PageSize = 500
        }, cancellationToken);

        return XlsxWorkbookBuilder.Build(
            "document-templates.xlsx",
            "Templates",
            ["Code", "Name", "Category", "Subject", "Placeholders", "Version", "Active"],
            data.Items.Select(t => (IReadOnlyList<object?>)[t.Code, t.Name, t.Category.ToString(), t.SubjectLine, t.PlaceholdersCsv, t.Version, t.IsActive]).ToList());
    }

    public async Task<PagedResponse<ApprovalWorkflowDto>> GetApprovalWorkflowsAsync(
        AdminPagedFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var query = dbContext.ApprovalWorkflows
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(w => !w.IsDeleted && w.TenantId == tenantId);

        if (request.IsActive.HasValue)
        {
            query = query.Where(w => w.IsActive == request.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(w => w.Code.Contains(term) || w.Name.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderBy(w => w.Name)
            .Skip((Math.Max(1, request.PageNumber) - 1) * Math.Clamp(request.PageSize, 1, 200))
            .Take(Math.Clamp(request.PageSize, 1, 200))
            .ToListAsync(cancellationToken);

        var items = rows.Select(MapWorkflowDto).ToList();
        return new PagedResponse<ApprovalWorkflowDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<ApprovalWorkflowDto> CreateApprovalWorkflowAsync(
        UpsertApprovalWorkflowRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.ApprovalWorkflows.AnyAsync(w => w.TenantId == tenantId && w.Code == code, cancellationToken))
        {
            throw new ConflictException($"Approval workflow code '{code}' already exists.");
        }

        var orderedSteps = request.Steps.OrderBy(s => s.StepOrder).ToList();
        var entity = ApprovalWorkflow.Create(
            tenantId,
            code,
            request.Name,
            request.Module,
            request.Description,
            JsonSerializer.Serialize(orderedSteps, JsonOptions),
            request.IsActive);

        dbContext.ApprovalWorkflows.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("APPROVAL_WORKFLOW_CREATED", nameof(ApprovalWorkflow), entity.Id.ToString(),
            new { entity.Code, entity.Module, StepCount = orderedSteps.Count }, tenantId, cancellationToken: cancellationToken);

        return MapWorkflowDto(entity);
    }

    public async Task<ApprovalWorkflowDto> UpdateApprovalWorkflowAsync(
        Guid id,
        UpsertApprovalWorkflowRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.ApprovalWorkflows.FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ApprovalWorkflow), id);

        var orderedSteps = request.Steps.OrderBy(s => s.StepOrder).ToList();
        entity.Update(request.Name, request.Module, request.Description, JsonSerializer.Serialize(orderedSteps, JsonOptions), request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("APPROVAL_WORKFLOW_UPDATED", nameof(ApprovalWorkflow), entity.Id.ToString(),
            new { entity.Code, StepCount = orderedSteps.Count }, tenantId, cancellationToken: cancellationToken);

        return MapWorkflowDto(entity);
    }

    public async Task DeleteApprovalWorkflowAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await Resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = Resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.ApprovalWorkflows.FirstOrDefaultAsync(w => w.Id == id && w.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(ApprovalWorkflow), id);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email ?? currentUserService.UserId);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync("APPROVAL_WORKFLOW_DELETED", nameof(ApprovalWorkflow), entity.Id.ToString(),
            new { entity.Code }, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<ExcelExportFileDto> ExportApprovalWorkflowsAsync(
        AdminPagedFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var data = await GetApprovalWorkflowsAsync(new AdminPagedFilterRequest
        {
            CollegeId = request.CollegeId,
            SearchTerm = request.SearchTerm,
            PageNumber = 1,
            PageSize = 500
        }, cancellationToken);

        return XlsxWorkbookBuilder.Build(
            "approval-workflows.xlsx",
            "Workflows",
            ["Code", "Name", "Module", "Steps", "Active"],
            data.Items.Select(w => (IReadOnlyList<object?>)[w.Code, w.Name, w.Module.ToString(), w.Steps.Count, w.IsActive]).ToList());
    }

    private ApprovalWorkflowDto MapWorkflowDto(ApprovalWorkflow w)
    {
        IReadOnlyList<ApprovalWorkflowStepDto> steps;
        try
        {
            steps = JsonSerializer.Deserialize<List<ApprovalWorkflowStepDto>>(w.StepsJson, JsonOptions) ?? [];
        }
        catch
        {
            steps = [];
        }

        return new ApprovalWorkflowDto(w.Id, w.Code, w.Name, w.Module, w.Description, steps, w.IsActive, w.CreatedAtUtc, w.UpdatedAtUtc);
    }

    private async Task ValidateOptionalNoticeRefsAsync(Guid tenantId, Guid? campusId, Guid? departmentId, CancellationToken cancellationToken)
    {
        if (campusId.HasValue)
        {
            var exists = await dbContext.Campuses.IgnoreQueryFilters()
                .AnyAsync(c => !c.IsDeleted && c.Id == campusId.Value && c.TenantId == tenantId, cancellationToken);
            if (!exists)
            {
                throw new NotFoundException(nameof(Campus), campusId.Value);
            }
        }

        if (departmentId.HasValue)
        {
            var exists = await dbContext.Departments.IgnoreQueryFilters()
                .AnyAsync(d => !d.IsDeleted && d.Id == departmentId.Value && d.TenantId == tenantId, cancellationToken);
            if (!exists)
            {
                throw new NotFoundException(nameof(Department), departmentId.Value);
            }
        }
    }
}
