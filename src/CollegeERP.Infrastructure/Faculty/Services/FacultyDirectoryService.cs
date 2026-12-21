using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Faculty.Abstractions;
using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Faculty.Services;

internal sealed class FacultyDirectoryService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    ITenantUsageLimitService usageLimitService,
    ITenantFileStorageService fileStorage,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IFacultyDirectoryService
{
    public async Task<PagedResponse<FacultyListItemDto>> GetFacultyAsync(
        FacultyFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId);

        if (request.Status.HasValue)
            query = query.Where(f => f.Status == request.Status.Value);
        if (request.DepartmentId.HasValue)
            query = query.Where(f => f.PrimaryDepartmentId == request.DepartmentId.Value);
        if (request.Designation.HasValue)
            query = query.Where(f => f.Designation == request.Designation.Value);
        if (request.EmploymentType.HasValue)
            query = query.Where(f => f.EmploymentType == request.EmploymentType.Value);
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(f =>
                f.EmployeeCode.Contains(term) ||
                f.FirstName.Contains(term) ||
                f.LastName.Contains(term) ||
                f.Email.Contains(term) ||
                (f.Specialization != null && f.Specialization.Contains(term)));
        }

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 100);
        var total = await query.CountAsync(cancellationToken);
        var desc = !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        query = request.SortBy?.ToLowerInvariant() switch
        {
            "employeecode" => desc ? query.OrderByDescending(f => f.EmployeeCode) : query.OrderBy(f => f.EmployeeCode),
            "name" or "firstname" => desc ? query.OrderByDescending(f => f.FirstName).ThenByDescending(f => f.LastName) : query.OrderBy(f => f.FirstName).ThenBy(f => f.LastName),
            "joiningdate" => desc ? query.OrderByDescending(f => f.JoiningDate) : query.OrderBy(f => f.JoiningDate),
            _ => desc ? query.OrderByDescending(f => f.CreatedAtUtc) : query.OrderBy(f => f.CreatedAtUtc)
        };

        var rows = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var departments = await dbContext.Departments.AsNoTracking()
            .Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);

        var ids = rows.Select(r => r.Id).ToArray();
        var subjAllocs = await dbContext.FacultySubjectAllocations.AsNoTracking()
            .Where(s => s.TenantId == tenantId && ids.Contains(s.FacultyMemberId) && s.IsActive)
            .Select(s => new { s.FacultyMemberId, s.WeeklyHours })
            .ToListAsync(cancellationToken);
        var classAllocs = await dbContext.FacultyClassAllocations.AsNoTracking()
            .Where(c => c.TenantId == tenantId && ids.Contains(c.FacultyMemberId) && c.IsActive)
            .Select(c => c.FacultyMemberId)
            .ToListAsync(cancellationToken);
        var slots = await dbContext.FacultyTimetableSlots.AsNoTracking()
            .Where(t => t.TenantId == tenantId && ids.Contains(t.FacultyMemberId))
            .ToListAsync(cancellationToken);

        var items = rows.Select(f =>
        {
            var subjCount = subjAllocs.Count(s => s.FacultyMemberId == f.Id);
            var subjHours = subjAllocs.Where(s => s.FacultyMemberId == f.Id).Sum(s => s.WeeklyHours);
            var slotHours = slots.Where(t => t.FacultyMemberId == f.Id).Sum(t => t.DurationHours);
            return new FacultyListItemDto(
                f.Id,
                f.TenantId,
                f.EmployeeCode,
                f.FullName,
                f.FirstName,
                f.LastName,
                f.Email,
                f.PhoneNumber,
                f.PrimaryDepartmentId,
                f.PrimaryDepartmentId.HasValue ? departments.GetValueOrDefault(f.PrimaryDepartmentId.Value) : null,
                f.Designation,
                f.EmploymentType,
                f.Specialization,
                f.JoiningDate,
                f.MaxWeeklyHours,
                Math.Max(subjHours, slotHours),
                subjCount,
                classAllocs.Count(cid => cid == f.Id),
                f.Status,
                f.OnboardingCompleted,
                f.UserId);
        }).ToList();

        return new PagedResponse<FacultyListItemDto>(items, pageNumber, pageSize, total);
    }

    public async Task<FacultyDetailDto> GetFacultyDetailAsync(
        Guid facultyMemberId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        return await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, facultyMemberId, tenantId, cancellationToken);
    }

    public async Task<FacultyDetailDto> CreateFacultyAsync(
        CreateFacultyRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await usageLimitService.EnsureWithinLimitAsync(tenantId, UsageResourceType.Faculty, 1, cancellationToken);
        await ValidateRefsAsync(tenantId, request.CampusId, request.PrimaryDepartmentId, request.UserId, cancellationToken);

        var empCode = string.IsNullOrWhiteSpace(request.EmployeeCode)
            ? await GenerateEmployeeCodeAsync(tenantId, request.JoiningDate.Year, cancellationToken)
            : request.EmployeeCode.Trim().ToUpperInvariant();

        if (await dbContext.FacultyMembers.AnyAsync(f => f.TenantId == tenantId && f.EmployeeCode == empCode, cancellationToken))
            throw new ConflictException($"Employee code '{empCode}' already exists.");

        var faculty = FacultyMember.Create(
            tenantId,
            empCode,
            request.FirstName,
            request.MiddleName,
            request.LastName,
            request.Email,
            request.PhoneNumber,
            request.DateOfBirth,
            request.Gender ?? "Unspecified",
            request.AddressLine1,
            request.City,
            request.State,
            request.Country,
            request.PostalCode,
            request.CampusId,
            request.PrimaryDepartmentId,
            request.Designation,
            request.EmploymentType,
            request.Specialization,
            request.JoiningDate,
            request.ProbationEndDate,
            request.MaxWeeklyHours,
            request.OfficeLocation,
            request.UserId,
            request.StartActive);

        dbContext.FacultyMembers.Add(faculty);

        if (request.PrimaryDepartmentId.HasValue)
        {
            dbContext.FacultyDepartmentAssignments.Add(FacultyDepartmentAssignment.Create(
                tenantId,
                faculty.Id,
                request.PrimaryDepartmentId.Value,
                request.Designation.ToString(),
                isPrimary: true,
                request.JoiningDate,
                null));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_CREATED", nameof(FacultyMember), faculty.Id.ToString(), new { faculty.EmployeeCode, faculty.Email }, tenantId, cancellationToken: cancellationToken);

        return await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, faculty.Id, tenantId, cancellationToken);
    }

    public async Task<FacultyDetailDto> UpdateProfileAsync(
        Guid facultyMemberId,
        UpdateFacultyProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        faculty.UpdateProfile(
            request.FirstName, request.MiddleName, request.LastName, request.PhoneNumber,
            request.AlternatePhone, request.DateOfBirth, request.Gender, request.AddressLine1,
            request.City, request.State, request.Country, request.PostalCode,
            request.Specialization, request.OfficeLocation, request.PhotoUrl);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_PROFILE_UPDATED", nameof(FacultyMember), faculty.Id.ToString(), new { faculty.EmployeeCode }, tenantId, cancellationToken: cancellationToken);

        return await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, faculty.Id, tenantId, cancellationToken);
    }

    public async Task<FacultyDetailDto> UpdateEmploymentAsync(
        Guid facultyMemberId,
        UpdateFacultyEmploymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        await ValidateRefsAsync(tenantId, request.CampusId, request.PrimaryDepartmentId, null, cancellationToken);
        faculty.UpdateEmployment(
            request.CampusId, request.PrimaryDepartmentId, request.Designation,
            request.EmploymentType, request.ProbationEndDate, request.MaxWeeklyHours);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_EMPLOYMENT_UPDATED", nameof(FacultyMember), faculty.Id.ToString(), new { faculty.Designation, faculty.MaxWeeklyHours }, tenantId, cancellationToken: cancellationToken);

        return await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, faculty.Id, tenantId, cancellationToken);
    }

    public async Task<FacultyDetailDto> CompleteOnboardingAsync(
        Guid facultyMemberId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        faculty.CompleteOnboarding();
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_ONBOARDING_COMPLETED", nameof(FacultyMember), faculty.Id.ToString(), new { faculty.EmployeeCode }, tenantId, cancellationToken: cancellationToken);

        return await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, faculty.Id, tenantId, cancellationToken);
    }

    public async Task<FacultyDetailDto> UpdateStatusAsync(
        Guid facultyMemberId,
        UpdateFacultyStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        faculty.ChangeStatus(request.Status, request.Reason, request.RelievingDate);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_STATUS_UPDATED", nameof(FacultyMember), faculty.Id.ToString(), new { request.Status }, tenantId, cancellationToken: cancellationToken);

        return await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, faculty.Id, tenantId, cancellationToken);
    }

    public async Task<FacultyDetailDto> LinkUserAsync(
        Guid facultyMemberId,
        LinkFacultyUserRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        if (request.UserId.HasValue)
        {
            if (!await dbContext.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == request.UserId.Value && !u.IsDeleted && u.TenantId == tenantId, cancellationToken))
                throw new NotFoundException("TenantUser", request.UserId.Value);

            if (await dbContext.FacultyMembers.AnyAsync(f => f.TenantId == tenantId && f.Id != facultyMemberId && f.UserId == request.UserId.Value, cancellationToken))
                throw new ConflictException("Selected user account is already linked to another faculty profile.");
        }

        faculty.LinkUser(request.UserId);
        await dbContext.SaveChangesAsync(cancellationToken);

        return await FacultyMappingHelpers.BuildFacultyDetailAsync(dbContext, faculty.Id, tenantId, cancellationToken);
    }

    public async Task DeleteFacultyAsync(Guid facultyMemberId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var faculty = await dbContext.FacultyMembers
            .FirstOrDefaultAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyMember), facultyMemberId);

        faculty.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<FacultyQualificationDto> UpsertQualificationAsync(
        Guid facultyMemberId,
        UpsertFacultyQualificationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureFacultyExistsAsync(facultyMemberId, tenantId, cancellationToken);

        FacultyQualification entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.FacultyQualifications
                .FirstOrDefaultAsync(q => q.Id == request.Id.Value && q.FacultyMemberId == facultyMemberId && q.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(FacultyQualification), request.Id.Value);
            entity.Update(request.DegreeName, request.FieldOfStudy, request.Institution, request.UniversityOrBoard, request.CompletionYear, request.GradeOrHonors, request.IsHighestQualification);
        }
        else
        {
            entity = FacultyQualification.Create(tenantId, facultyMemberId, request.DegreeName, request.FieldOfStudy, request.Institution, request.UniversityOrBoard, request.CompletionYear, request.GradeOrHonors, request.IsHighestQualification);
            dbContext.FacultyQualifications.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new FacultyQualificationDto(entity.Id, entity.DegreeName, entity.FieldOfStudy, entity.Institution, entity.UniversityOrBoard, entity.CompletionYear, entity.GradeOrHonors, entity.IsHighestQualification);
    }

    public async Task DeleteQualificationAsync(Guid facultyMemberId, Guid qualificationId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.FacultyQualifications
            .FirstOrDefaultAsync(q => q.Id == qualificationId && q.FacultyMemberId == facultyMemberId && q.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyQualification), qualificationId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<FacultyEmploymentHistoryDto> UpsertEmploymentHistoryAsync(
        Guid facultyMemberId,
        UpsertFacultyEmploymentHistoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureFacultyExistsAsync(facultyMemberId, tenantId, cancellationToken);

        FacultyEmploymentHistory entity;
        if (request.Id.HasValue && request.Id.Value != Guid.Empty)
        {
            entity = await dbContext.FacultyEmploymentHistories
                .FirstOrDefaultAsync(h => h.Id == request.Id.Value && h.FacultyMemberId == facultyMemberId && h.TenantId == tenantId, cancellationToken)
                ?? throw new NotFoundException(nameof(FacultyEmploymentHistory), request.Id.Value);
            entity.Update(request.OrganizationName, request.RoleTitle, request.DepartmentName, request.StartDate, request.EndDate, request.IsCurrent, request.Responsibilities);
        }
        else
        {
            entity = FacultyEmploymentHistory.Create(tenantId, facultyMemberId, request.OrganizationName, request.RoleTitle, request.DepartmentName, request.StartDate, request.EndDate, request.IsCurrent, request.Responsibilities);
            dbContext.FacultyEmploymentHistories.Add(entity);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return new FacultyEmploymentHistoryDto(entity.Id, entity.OrganizationName, entity.RoleTitle, entity.DepartmentName, entity.StartDate, entity.EndDate, entity.IsCurrent, entity.Responsibilities);
    }

    public async Task DeleteEmploymentHistoryAsync(Guid facultyMemberId, Guid historyId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.FacultyEmploymentHistories
            .FirstOrDefaultAsync(h => h.Id == historyId && h.FacultyMemberId == facultyMemberId && h.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyEmploymentHistory), historyId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<FacultyDepartmentAssignmentDto> AddDepartmentAssignmentAsync(
        Guid facultyMemberId,
        CreateFacultyDepartmentAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureFacultyExistsAsync(facultyMemberId, tenantId, cancellationToken);
        var dept = await dbContext.Departments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == request.DepartmentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(Department), request.DepartmentId);

        var assignment = FacultyDepartmentAssignment.Create(
            tenantId, facultyMemberId, request.DepartmentId, request.RoleTitle,
            request.IsPrimary, request.EffectiveFrom, request.EffectiveTo);

        dbContext.FacultyDepartmentAssignments.Add(assignment);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new FacultyDepartmentAssignmentDto(
            assignment.Id, assignment.DepartmentId, dept.Name, assignment.RoleTitle,
            assignment.IsPrimary, assignment.EffectiveFrom, assignment.EffectiveTo, assignment.IsActive);
    }

    public async Task DeleteDepartmentAssignmentAsync(Guid facultyMemberId, Guid assignmentId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var entity = await dbContext.FacultyDepartmentAssignments
            .FirstOrDefaultAsync(a => a.Id == assignmentId && a.FacultyMemberId == facultyMemberId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyDepartmentAssignment), assignmentId);

        entity.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<FacultyDocumentDto> UploadDocumentAsync(
        Guid facultyMemberId,
        Guid? collegeId,
        string documentCategory,
        string documentName,
        DateOnly? expiresOn,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureFacultyExistsAsync(facultyMemberId, tenantId, cancellationToken);
        await usageLimitService.EnsureWithinLimitAsync(tenantId, UsageResourceType.StorageMb, 1, cancellationToken);

        var stored = await fileStorage.SaveAsync(tenantId, "faculty-documents", fileName, contentType, content, cancellationToken);
        var doc = FacultyDocument.Create(
            tenantId, facultyMemberId, documentCategory, documentName,
            stored.FileName, stored.StorageKey, stored.ContentType, stored.SizeBytes, expiresOn);

        dbContext.FacultyDocuments.Add(doc);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("FACULTY_DOCUMENT_UPLOADED", nameof(FacultyDocument), doc.Id.ToString(), new { facultyMemberId, doc.FileName }, tenantId, cancellationToken: cancellationToken);

        return new FacultyDocumentDto(
            doc.Id, doc.DocumentCategory, doc.DocumentName, doc.FileName, doc.ContentType,
            doc.SizeBytes, doc.Status, doc.VerificationNotes, doc.VerifiedBy,
            doc.VerifiedAtUtc, doc.ExpiresOn, doc.CreatedAtUtc);
    }

    public async Task<FacultyDocumentDto> VerifyDocumentAsync(Guid documentId, VerifyFacultyDocumentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.FacultyDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyDocument), documentId);

        doc.Review(request.Status, request.VerificationNotes, currentUserService.Email ?? "HR Admin", dateTimeProvider.UtcNow);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new FacultyDocumentDto(
            doc.Id, doc.DocumentCategory, doc.DocumentName, doc.FileName, doc.ContentType,
            doc.SizeBytes, doc.Status, doc.VerificationNotes, doc.VerifiedBy,
            doc.VerifiedAtUtc, doc.ExpiresOn, doc.CreatedAtUtc);
    }

    public async Task<(Stream Content, string FileName, string ContentType)> DownloadDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.FacultyDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyDocument), documentId);

        var stored = await fileStorage.OpenReadAsync(tenantId, doc.StorageKey, cancellationToken);
        return (stored.Content, doc.FileName, doc.ContentType);
    }

    public async Task DeleteDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.FacultyDocuments
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(FacultyDocument), documentId);

        await fileStorage.DeleteAsync(tenantId, doc.StorageKey, cancellationToken);
        doc.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<BulkImportResultDto> BulkImportFacultyAsync(Guid? collegeId, Stream csvStream, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rows = await CsvBulkReader.ReadAsync(csvStream, cancellationToken);
        var errors = new List<BulkImportRowErrorDto>();
        var created = 0;

        var depts = await dbContext.Departments.AsNoTracking()
            .Where(d => d.TenantId == tenantId)
            .ToDictionaryAsync(d => d.Code, d => d.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        var existingCodes = (await dbContext.FacultyMembers.AsNoTracking()
            .Where(f => f.TenantId == tenantId)
            .Select(f => f.EmployeeCode)
            .ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var now = dateTimeProvider.UtcNow;
        var seq = existingCodes.Count;

        foreach (var row in rows)
        {
            var firstName = row.Get("FirstName");
            var lastName = row.Get("LastName");
            var email = row.Get("Email");
            if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName) || string.IsNullOrWhiteSpace(email))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, email, "FirstName, LastName, and Email are required."));
                continue;
            }

            await usageLimitService.EnsureWithinLimitAsync(tenantId, UsageResourceType.Faculty, 1, cancellationToken);

            var empCode = row.Get("EmployeeCode");
            if (string.IsNullOrWhiteSpace(empCode))
            {
                seq++;
                empCode = $"FAC-{now.Year}-{seq:D4}";
            }
            else
            {
                empCode = empCode.Trim().ToUpperInvariant();
            }

            if (!existingCodes.Add(empCode))
            {
                errors.Add(new BulkImportRowErrorDto(row.RowNumber, empCode, $"Duplicate EmployeeCode '{empCode}'."));
                continue;
            }

            Guid? deptId = depts.TryGetValue(row.Get("DepartmentCode"), out var dId) ? dId : null;
            var desig = Enum.TryParse<FacultyDesignation>(row.Get("Designation"), true, out var d) ? d : FacultyDesignation.AssistantProfessor;
            var empType = Enum.TryParse<EmploymentType>(row.Get("EmploymentType"), true, out var et) ? et : EmploymentType.FullTime;
            var maxHours = row.GetDecimal("MaxWeeklyHours", 18m);

            var faculty = FacultyMember.Create(
                tenantId, empCode, firstName, null, lastName, email,
                row.Get("PhoneNumber", "0000000000"), null, "Unspecified",
                row.Get("Address", "Faculty Quarters"), row.Get("City", "City"),
                row.Get("State", "State"), row.Get("Country", "USA"), null,
                null, deptId, desig, empType, row.Get("Specialization"),
                DateOnly.FromDateTime(now.UtcDateTime), null, maxHours, row.Get("OfficeLocation"),
                null, true);

            dbContext.FacultyMembers.Add(faculty);
            created++;
        }

        if (created > 0)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogger.LogAsync("FACULTY_BULK_IMPORTED", nameof(FacultyMember), tenantId.ToString(), new { created }, tenantId, cancellationToken: cancellationToken);
        }

        return new BulkImportResultDto(rows.Count, created, errors.Count, errors);
    }

    public async Task<ExcelExportFileDto> ExportFacultyAsync(FacultyFilterRequest request, CancellationToken cancellationToken = default)
    {
        var list = await GetFacultyAsync(request with { PageNumber = 1, PageSize = 100 }, cancellationToken);
        var headers = new[]
        {
            "Employee Code", "Full Name", "Email", "Phone", "Department",
            "Designation", "Employment Type", "Max Hours", "Allocated Hours", "Status"
        };

        var rows = list.Items.Select(f => (IReadOnlyList<object?>)
        [
            f.EmployeeCode, f.FullName, f.Email, f.PhoneNumber, f.PrimaryDepartmentName ?? "-",
            f.Designation.ToString(), f.EmploymentType.ToString(), f.MaxWeeklyHours, f.AllocatedWeeklyHours, f.Status.ToString()
        ]).ToList();

        return XlsxWorkbookBuilder.Build("faculty-directory.xlsx", "Faculty", headers, rows);
    }

    public async Task<FacultyReportDto> GetReportAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == tenantId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("College", tenantId);

        var faculty = await dbContext.FacultyMembers.AsNoTracking().Where(f => f.TenantId == tenantId).ToListAsync(cancellationToken);
        var departments = await dbContext.Departments.AsNoTracking().Where(d => d.TenantId == tenantId).ToDictionaryAsync(d => d.Id, d => d.Name, cancellationToken);
        var subjAllocs = await dbContext.FacultySubjectAllocations.AsNoTracking().Where(s => s.TenantId == tenantId && s.IsActive).ToListAsync(cancellationToken);
        var classAllocs = await dbContext.FacultyClassAllocations.AsNoTracking().Where(c => c.TenantId == tenantId && c.IsActive).ToListAsync(cancellationToken);
        var slots = await dbContext.FacultyTimetableSlots.AsNoTracking().Where(t => t.TenantId == tenantId).ToListAsync(cancellationToken);
        var attendance = await dbContext.FacultyAttendanceRecords.AsNoTracking().Where(a => a.TenantId == tenantId).ToListAsync(cancellationToken);
        var pendingLeaves = await dbContext.FacultyLeaveRequests.AsNoTracking().CountAsync(l => l.TenantId == tenantId && l.Status == LeaveRequestStatus.Pending, cancellationToken);
        var activeSubs = await dbContext.FacultySubstitutions.AsNoTracking().CountAsync(s => s.TenantId == tenantId && (s.Status == SubstitutionStatus.Assigned || s.Status == SubstitutionStatus.Accepted), cancellationToken);
        var perfScores = await dbContext.FacultyPerformanceRecords.AsNoTracking().Where(p => p.TenantId == tenantId && p.Score.HasValue).Select(p => p.Score!.Value).ToListAsync(cancellationToken);

        var workloadRows = faculty.Select(f =>
        {
            var fSubj = subjAllocs.Where(s => s.FacultyMemberId == f.Id).ToList();
            var fSlots = slots.Where(t => t.FacultyMemberId == f.Id).ToList();
            var subjHrs = fSubj.Sum(s => s.WeeklyHours);
            var slotHrs = fSlots.Sum(t => t.DurationHours);
            var allocated = Math.Max(subjHrs, slotHrs);
            var util = f.MaxWeeklyHours > 0 ? Math.Round(allocated / f.MaxWeeklyHours * 100m, 1) : 0m;
            return new FacultyWorkloadSummaryDto(
                f.Id,
                f.EmployeeCode,
                f.FullName,
                f.PrimaryDepartmentId.HasValue ? departments.GetValueOrDefault(f.PrimaryDepartmentId.Value) : null,
                f.Designation,
                f.MaxWeeklyHours,
                allocated,
                slotHrs,
                fSubj.Count,
                classAllocs.Count(c => c.FacultyMemberId == f.Id),
                util,
                allocated > f.MaxWeeklyHours);
        }).OrderByDescending(w => w.UtilizationPercentage).ToList();

        var byStatus = Enum.GetValues<FacultyStatus>()
            .Select(st => new FacultyStatusCountDto(st, st.ToString(), faculty.Count(f => f.Status == st)))
            .Where(x => x.Count > 0)
            .ToArray();

        var byDept = faculty
            .GroupBy(f => f.PrimaryDepartmentId)
            .Select(g => new DepartmentFacultyCountDto(
                g.Key,
                g.Key.HasValue ? departments.GetValueOrDefault(g.Key.Value, "Department") : "Unassigned",
                g.Count()))
            .OrderByDescending(x => x.Count)
            .ToArray();

        var presentCount = attendance.Count(a => a.Status is FacultyAttendanceStatus.Present or FacultyAttendanceStatus.Late or FacultyAttendanceStatus.OnDuty);
        var attendanceRate = attendance.Count > 0 ? Math.Round((decimal)presentCount / attendance.Count * 100m, 1) : 100m;

        return new FacultyReportDto(
            college.Id,
            college.Name,
            faculty.Count,
            faculty.Count(f => f.Status == FacultyStatus.Active),
            faculty.Count(f => f.Status == FacultyStatus.Onboarding),
            faculty.Count(f => f.Status is FacultyStatus.OnLeave or FacultyStatus.Sabbatical),
            workloadRows.Count > 0 ? Math.Round(workloadRows.Average(w => w.AllocatedWeeklyHours), 1) : 0m,
            workloadRows.Count > 0 ? Math.Round(workloadRows.Average(w => w.UtilizationPercentage), 1) : 0m,
            workloadRows.Count(w => w.IsOverloaded),
            pendingLeaves,
            activeSubs,
            attendanceRate,
            perfScores.Count > 0 ? Math.Round(perfScores.Average(), 2) : null,
            byStatus,
            byDept,
            workloadRows);
    }

    public async Task<ExcelExportFileDto> ExportReportAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var report = await GetReportAsync(collegeId, cancellationToken);
        var headers = new[] { "Employee Code", "Faculty Name", "Department", "Designation", "Max Hours", "Allocated Hours", "Subjects", "Sections", "Utilization %", "Overloaded" };
        var rows = report.WorkloadRows.Select(w => (IReadOnlyList<object?>)
        [
            w.EmployeeCode, w.FullName, w.DepartmentName ?? "-", w.Designation.ToString(),
            w.MaxWeeklyHours, w.AllocatedWeeklyHours, w.AssignedSubjectsCount, w.AssignedSectionsCount,
            w.UtilizationPercentage, w.IsOverloaded ? "Yes" : "No"
        ]).ToList();

        return XlsxWorkbookBuilder.Build("faculty-workload-report.xlsx", "Workload", headers, rows);
    }

    private async Task<string> GenerateEmployeeCodeAsync(Guid tenantId, int year, CancellationToken cancellationToken)
    {
        var seq = await dbContext.FacultyMembers.IgnoreQueryFilters().CountAsync(f => f.TenantId == tenantId, cancellationToken) + 1;
        string code;
        do
        {
            code = $"FAC-{year}-{seq:D4}";
            seq++;
        }
        while (await dbContext.FacultyMembers.IgnoreQueryFilters().AnyAsync(f => f.TenantId == tenantId && f.EmployeeCode == code, cancellationToken));

        return code;
    }

    private async Task EnsureFacultyExistsAsync(Guid facultyMemberId, Guid tenantId, CancellationToken cancellationToken)
    {
        if (!await dbContext.FacultyMembers.AnyAsync(f => f.Id == facultyMemberId && f.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(FacultyMember), facultyMemberId);
    }

    private async Task ValidateRefsAsync(Guid tenantId, Guid? campusId, Guid? departmentId, Guid? userId, CancellationToken cancellationToken)
    {
        if (campusId.HasValue && !await dbContext.Campuses.IgnoreQueryFilters().AnyAsync(c => c.Id == campusId.Value && c.TenantId == tenantId && !c.IsDeleted, cancellationToken))
            throw new NotFoundException(nameof(Campus), campusId.Value);

        if (departmentId.HasValue && !await dbContext.Departments.AnyAsync(d => d.Id == departmentId.Value && d.TenantId == tenantId, cancellationToken))
            throw new NotFoundException(nameof(Department), departmentId.Value);

        if (userId.HasValue && !await dbContext.Users.IgnoreQueryFilters().AnyAsync(u => u.Id == userId.Value && !u.IsDeleted && u.TenantId == tenantId, cancellationToken))
            throw new NotFoundException("TenantUser", userId.Value);
    }
}
