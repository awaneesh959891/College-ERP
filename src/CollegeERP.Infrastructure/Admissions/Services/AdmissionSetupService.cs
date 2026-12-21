using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Admissions.Abstractions;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Admissions;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Admissions.Services;

internal sealed class AdmissionSetupService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : IAdmissionSetupService
{
    public async Task<IReadOnlyList<AdmissionCycleDto>> GetCyclesAsync(Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, allowFirstActiveFallbackForPlatformRead: true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycles = await dbContext.AdmissionCycles
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId)
            .OrderByDescending(c => c.StartDate)
            .ToListAsync(cancellationToken);

        var years = await dbContext.AcademicYears
            .AsNoTracking()
            .Where(y => y.TenantId == tenantId)
            .ToDictionaryAsync(y => y.Id, y => y.Name, cancellationToken);

        var counts = await dbContext.AdmissionApplications
            .AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .GroupBy(a => a.AdmissionCycleId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        return cycles.Select(c => new AdmissionCycleDto(
            c.Id,
            c.AcademicYearId,
            years.GetValueOrDefault(c.AcademicYearId, string.Empty),
            c.Code,
            c.Title,
            c.AnnouncementSummary,
            c.StartDate,
            c.EndDate,
            c.ApplicationFeeAmount,
            c.AdmissionFeeAmount,
            c.CurrencyCode,
            c.DefaultMinimumPercentage,
            c.RequiresEntranceExam,
            c.RequiresCounseling,
            AdmissionMappingHelpers.ParseWorkflowStages(c.WorkflowStagesJson, c.RequiresEntranceExam, c.RequiresCounseling),
            c.StudentIdPrefix,
            c.StudentIdSequence,
            c.IsPublished,
            c.IsActive,
            counts.GetValueOrDefault(c.Id, 0),
            c.CreatedAtUtc)).ToArray();
    }

    public async Task<AdmissionCycleDto> CreateCycleAsync(UpsertAdmissionCycleRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.AdmissionCycles.AnyAsync(c => c.TenantId == tenantId && c.Code == code, cancellationToken))
        {
            throw new ConflictException($"Admission cycle code '{code}' already exists.");
        }

        var ayExists = await dbContext.AcademicYears.AnyAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken);
        if (!ayExists)
        {
            throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);
        }

        var stages = request.WorkflowStages is { Count: > 0 }
            ? request.WorkflowStages.OrderBy(s => s.Order).ToList()
            : AdmissionMappingHelpers.DefaultWorkflowStages(request.RequiresEntranceExam, request.RequiresCounseling).ToList();

        var cycle = AdmissionCycle.Create(
            tenantId,
            request.AcademicYearId,
            code,
            request.Title,
            request.AnnouncementSummary,
            request.StartDate,
            request.EndDate,
            request.ApplicationFeeAmount,
            request.AdmissionFeeAmount,
            request.CurrencyCode,
            request.DefaultMinimumPercentage,
            request.RequiresEntranceExam,
            request.RequiresCounseling,
            AdmissionMappingHelpers.SerializeJson(stages),
            request.StudentIdPrefix,
            request.IsPublished,
            request.IsActive);

        dbContext.AdmissionCycles.Add(cycle);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_CYCLE_CREATED", nameof(AdmissionCycle), cycle.Id.ToString(), new { cycle.Code, cycle.Title }, tenantId, cancellationToken: cancellationToken);

        return (await GetCyclesAsync(tenantId, cancellationToken)).First(x => x.Id == cycle.Id);
    }

    public async Task<AdmissionCycleDto> UpdateCycleAsync(Guid id, UpsertAdmissionCycleRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.AdmissionCycles.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionCycle), id);

        var ayExists = await dbContext.AcademicYears.AnyAsync(y => y.Id == request.AcademicYearId && y.TenantId == tenantId, cancellationToken);
        if (!ayExists)
        {
            throw new NotFoundException(nameof(AcademicYear), request.AcademicYearId);
        }

        var stages = request.WorkflowStages is { Count: > 0 }
            ? request.WorkflowStages.OrderBy(s => s.Order).ToList()
            : AdmissionMappingHelpers.DefaultWorkflowStages(request.RequiresEntranceExam, request.RequiresCounseling).ToList();

        cycle.Update(
            request.AcademicYearId,
            request.Title,
            request.AnnouncementSummary,
            request.StartDate,
            request.EndDate,
            request.ApplicationFeeAmount,
            request.AdmissionFeeAmount,
            request.CurrencyCode,
            request.DefaultMinimumPercentage,
            request.RequiresEntranceExam,
            request.RequiresCounseling,
            AdmissionMappingHelpers.SerializeJson(stages),
            request.StudentIdPrefix,
            request.IsPublished,
            request.IsActive);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_CYCLE_UPDATED", nameof(AdmissionCycle), cycle.Id.ToString(), new { cycle.Code, cycle.IsPublished }, tenantId, cancellationToken: cancellationToken);

        return (await GetCyclesAsync(tenantId, cancellationToken)).First(x => x.Id == cycle.Id);
    }

    public async Task DeleteCycleAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.AdmissionCycles.FirstOrDefaultAsync(c => c.Id == id && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionCycle), id);

        if (await dbContext.AdmissionApplications.AnyAsync(a => a.TenantId == tenantId && a.AdmissionCycleId == id, cancellationToken))
        {
            throw new ConflictException("Cannot remove an admission cycle that already has submitted applications.");
        }

        dbContext.AdmissionCycles.Remove(cycle);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_CYCLE_DELETED", nameof(AdmissionCycle), id.ToString(), null, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<AdmissionFormConfigDto>> GetFormConfigsAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.AdmissionFormConfigs.AsNoTracking().Where(f => f.TenantId == tenantId);
        if (admissionCycleId.HasValue)
        {
            query = query.Where(f => f.AdmissionCycleId == admissionCycleId.Value);
        }

        var items = await query.OrderByDescending(f => f.CreatedAtUtc).ToListAsync(cancellationToken);
        var cycles = await dbContext.AdmissionCycles.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Title, cancellationToken);

        return items.Select(f => new AdmissionFormConfigDto(
            f.Id,
            f.AdmissionCycleId,
            cycles.GetValueOrDefault(f.AdmissionCycleId, string.Empty),
            f.Name,
            AdmissionMappingHelpers.ParseFormFields(f.FieldsJson),
            AdmissionMappingHelpers.ParseRequiredDocuments(f.RequiredDocumentsJson),
            f.Instructions,
            f.Version,
            f.IsActive,
            f.CreatedAtUtc)).ToArray();
    }

    public async Task<AdmissionFormConfigDto> UpsertFormConfigAsync(UpsertAdmissionFormConfigRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.AdmissionCycles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.AdmissionCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionCycle), request.AdmissionCycleId);

        var existing = await dbContext.AdmissionFormConfigs
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.AdmissionCycleId == request.AdmissionCycleId, cancellationToken);

        var fieldsJson = AdmissionMappingHelpers.SerializeJson(request.Fields);
        var docsJson = AdmissionMappingHelpers.SerializeJson(request.RequiredDocuments);

        if (existing is null)
        {
            existing = AdmissionFormConfig.Create(tenantId, request.AdmissionCycleId, request.Name, fieldsJson, docsJson, request.Instructions, request.IsActive);
            dbContext.AdmissionFormConfigs.Add(existing);
        }
        else
        {
            existing.Update(request.Name, fieldsJson, docsJson, request.Instructions, request.IsActive);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_FORM_CONFIG_SAVED", nameof(AdmissionFormConfig), existing.Id.ToString(), new { cycle.Code, existing.Version }, tenantId, cancellationToken: cancellationToken);

        return new AdmissionFormConfigDto(
            existing.Id,
            existing.AdmissionCycleId,
            cycle.Title,
            existing.Name,
            request.Fields,
            request.RequiredDocuments,
            existing.Instructions,
            existing.Version,
            existing.IsActive,
            existing.CreatedAtUtc);
    }

    public async Task<IReadOnlyList<AdmissionQuotaRuleDto>> GetQuotaRulesAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.AdmissionQuotaRules.AsNoTracking().Where(q => q.TenantId == tenantId);
        if (admissionCycleId.HasValue)
        {
            query = query.Where(q => q.AdmissionCycleId == admissionCycleId.Value);
        }

        var rules = await query.OrderBy(q => q.Category).ToListAsync(cancellationToken);
        var cycles = await dbContext.AdmissionCycles.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Title, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId)
            .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var occupied = await dbContext.SeatAllocations.AsNoTracking()
            .Where(s => s.TenantId == tenantId &&
                        (s.Status == SeatAllocationStatus.Allocated ||
                         s.Status == SeatAllocationStatus.Confirmed ||
                         s.Status == SeatAllocationStatus.Promoted))
            .GroupBy(s => new { s.AdmissionCycleId, s.CourseId, s.BranchId, s.AllocatedCategory })
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        var occupiedMap = occupied.ToDictionary(
            x => (x.Key.AdmissionCycleId, x.Key.CourseId, x.Key.BranchId, x.Key.AllocatedCategory),
            x => x.Count);

        return rules.Select(r => AdmissionMappingHelpers.ToQuotaDto(
            r,
            cycles.GetValueOrDefault(r.AdmissionCycleId, string.Empty),
            courses.GetValueOrDefault(r.CourseId, string.Empty),
            r.BranchId.HasValue ? branches.GetValueOrDefault(r.BranchId.Value) : null,
            occupiedMap.GetValueOrDefault((r.AdmissionCycleId, r.CourseId, r.BranchId, r.Category), 0))).ToArray();
    }

    public async Task<AdmissionQuotaRuleDto> CreateQuotaRuleAsync(UpsertAdmissionQuotaRuleRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        await EnsureCycleCourseBranchExistAsync(tenantId, request.AdmissionCycleId, request.CourseId, request.BranchId, cancellationToken);

        var duplicate = await dbContext.AdmissionQuotaRules.AnyAsync(q =>
            q.TenantId == tenantId &&
            q.AdmissionCycleId == request.AdmissionCycleId &&
            q.CourseId == request.CourseId &&
            q.BranchId == request.BranchId &&
            q.Category == request.Category, cancellationToken);

        if (duplicate)
        {
            throw new ConflictException($"Quota rule already exists for category '{request.Category}' on the selected course/branch.");
        }

        var rule = AdmissionQuotaRule.Create(
            tenantId,
            request.AdmissionCycleId,
            request.CourseId,
            request.BranchId,
            request.Category,
            request.TotalSeats,
            request.ReservedPercentage,
            request.MinimumQualificationPercentage,
            request.MinimumEntranceScore,
            request.MaxAgeYears,
            request.IsActive);

        dbContext.AdmissionQuotaRules.Add(rule);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_QUOTA_CREATED", nameof(AdmissionQuotaRule), rule.Id.ToString(), new { rule.Category, rule.TotalSeats }, tenantId, cancellationToken: cancellationToken);

        return (await GetQuotaRulesAsync(tenantId, request.AdmissionCycleId, cancellationToken)).First(x => x.Id == rule.Id);
    }

    public async Task<AdmissionQuotaRuleDto> UpdateQuotaRuleAsync(Guid id, UpsertAdmissionQuotaRuleRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rule = await dbContext.AdmissionQuotaRules.FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionQuotaRule), id);

        await EnsureCycleCourseBranchExistAsync(tenantId, request.AdmissionCycleId, request.CourseId, request.BranchId, cancellationToken);

        rule.Update(
            request.CourseId,
            request.BranchId,
            request.Category,
            request.TotalSeats,
            request.ReservedPercentage,
            request.MinimumQualificationPercentage,
            request.MinimumEntranceScore,
            request.MaxAgeYears,
            request.IsActive);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_QUOTA_UPDATED", nameof(AdmissionQuotaRule), rule.Id.ToString(), new { rule.Category, rule.TotalSeats }, tenantId, cancellationToken: cancellationToken);

        return (await GetQuotaRulesAsync(tenantId, rule.AdmissionCycleId, cancellationToken)).First(x => x.Id == rule.Id);
    }

    public async Task DeleteQuotaRuleAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rule = await dbContext.AdmissionQuotaRules.FirstOrDefaultAsync(q => q.Id == id && q.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionQuotaRule), id);

        dbContext.AdmissionQuotaRules.Remove(rule);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_QUOTA_DELETED", nameof(AdmissionQuotaRule), id.ToString(), null, tenantId, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<EntranceExamDto>> GetEntranceExamsAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.EntranceExams.AsNoTracking().Where(e => e.TenantId == tenantId);
        if (admissionCycleId.HasValue)
        {
            query = query.Where(e => e.AdmissionCycleId == admissionCycleId.Value);
        }

        var exams = await query.OrderBy(e => e.ExamDate).ToListAsync(cancellationToken);
        var cycles = await dbContext.AdmissionCycles.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Title, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var scoreCounts = await dbContext.EntranceExamScores.AsNoTracking().Where(s => s.TenantId == tenantId)
            .GroupBy(s => s.EntranceExamId).Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, cancellationToken);

        return exams.Select(e => new EntranceExamDto(
            e.Id,
            e.AdmissionCycleId,
            cycles.GetValueOrDefault(e.AdmissionCycleId, string.Empty),
            e.CourseId,
            e.CourseId.HasValue ? courses.GetValueOrDefault(e.CourseId.Value) : null,
            e.Code,
            e.Title,
            e.ExamDate,
            e.StartTime,
            e.DurationMinutes,
            e.Venue,
            e.MaxMarks,
            e.PassingMarks,
            e.WeightagePercentage,
            e.Status,
            e.Instructions,
            scoreCounts.GetValueOrDefault(e.Id, 0))).ToArray();
    }

    public async Task<EntranceExamDto> CreateEntranceExamAsync(UpsertEntranceExamRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.AdmissionCycles.AnyAsync(c => c.Id == request.AdmissionCycleId && c.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(AdmissionCycle), request.AdmissionCycleId);
        }

        if (request.CourseId.HasValue && !await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId.Value && c.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(Course), request.CourseId.Value);
        }

        var code = request.Code.Trim().ToUpperInvariant();
        if (await dbContext.EntranceExams.AnyAsync(e => e.TenantId == tenantId && e.Code == code, cancellationToken))
        {
            throw new ConflictException($"Entrance exam code '{code}' already exists.");
        }

        var exam = EntranceExam.Create(
            tenantId,
            request.AdmissionCycleId,
            request.CourseId,
            code,
            request.Title,
            request.ExamDate,
            request.StartTime,
            request.DurationMinutes,
            request.Venue,
            request.MaxMarks,
            request.PassingMarks,
            request.WeightagePercentage,
            request.Status,
            request.Instructions);

        dbContext.EntranceExams.Add(exam);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ENTRANCE_EXAM_CREATED", nameof(EntranceExam), exam.Id.ToString(), new { exam.Code, exam.Title }, tenantId, cancellationToken: cancellationToken);

        return (await GetEntranceExamsAsync(tenantId, request.AdmissionCycleId, cancellationToken)).First(x => x.Id == exam.Id);
    }

    public async Task<EntranceExamDto> UpdateEntranceExamAsync(Guid id, UpsertEntranceExamRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var exam = await dbContext.EntranceExams.FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(EntranceExam), id);

        if (request.CourseId.HasValue && !await dbContext.Courses.AnyAsync(c => c.Id == request.CourseId.Value && c.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(Course), request.CourseId.Value);
        }

        exam.Update(
            request.CourseId,
            request.Title,
            request.ExamDate,
            request.StartTime,
            request.DurationMinutes,
            request.Venue,
            request.MaxMarks,
            request.PassingMarks,
            request.WeightagePercentage,
            request.Status,
            request.Instructions);

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ENTRANCE_EXAM_UPDATED", nameof(EntranceExam), exam.Id.ToString(), new { exam.Code, exam.Status }, tenantId, cancellationToken: cancellationToken);

        return (await GetEntranceExamsAsync(tenantId, exam.AdmissionCycleId, cancellationToken)).First(x => x.Id == exam.Id);
    }

    public async Task<IReadOnlyList<EntranceExamScoreDto>> GetExamScoresAsync(Guid examId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var examExists = await dbContext.EntranceExams.AnyAsync(e => e.Id == examId && e.TenantId == tenantId, cancellationToken);
        if (!examExists)
        {
            throw new NotFoundException(nameof(EntranceExam), examId);
        }

        var scores = await dbContext.EntranceExamScores.AsNoTracking()
            .Where(s => s.TenantId == tenantId && s.EntranceExamId == examId)
            .OrderByDescending(s => s.MarksObtained)
            .ToListAsync(cancellationToken);

        var appIds = scores.Select(s => s.ApplicationId).Distinct().ToList();
        var apps = await dbContext.AdmissionApplications.AsNoTracking()
            .Where(a => a.TenantId == tenantId && appIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => new { a.ApplicationNumber, FullName = $"{a.FirstName} {a.LastName}" }, cancellationToken);

        return scores.Select(s =>
        {
            var appInfo = apps.GetValueOrDefault(s.ApplicationId);
            return new EntranceExamScoreDto(
                s.Id,
                s.EntranceExamId,
                s.ApplicationId,
                appInfo?.ApplicationNumber ?? string.Empty,
                appInfo?.FullName ?? string.Empty,
                s.HallTicketNumber,
                s.MarksObtained,
                s.Percentage,
                s.IsPresent,
                s.IsQualified,
                s.Remarks,
                s.RecordedAtUtc);
        }).ToArray();
    }

    public async Task<EntranceExamScoreDto> RecordExamScoreAsync(Guid examId, RecordEntranceExamScoreRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var exam = await dbContext.EntranceExams.FirstOrDefaultAsync(e => e.Id == examId && e.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(EntranceExam), examId);

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == request.ApplicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), request.ApplicationId);

        var now = dateTimeProvider.UtcNow;
        var existing = await dbContext.EntranceExamScores
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.EntranceExamId == examId && s.ApplicationId == request.ApplicationId, cancellationToken);

        if (existing is null)
        {
            existing = EntranceExamScore.Record(
                tenantId,
                examId,
                request.ApplicationId,
                request.HallTicketNumber,
                request.MarksObtained,
                exam.MaxMarks,
                exam.PassingMarks,
                request.IsPresent,
                request.Remarks,
                now);
            dbContext.EntranceExamScores.Add(existing);
        }
        else
        {
            existing.UpdateScore(
                request.HallTicketNumber,
                request.MarksObtained,
                exam.MaxMarks,
                exam.PassingMarks,
                request.IsPresent,
                request.Remarks,
                now);
        }

        app.UpdateMerit(existing.Percentage, app.MeritScore, app.MeritRank, moveToMeritStage: false);
        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId,
            app.Id,
            app.CurrentStage,
            app.CurrentStage,
            "Entrance Exam Score Recorded",
            $"{exam.Code}: {existing.MarksObtained}/{exam.MaxMarks} ({existing.Percentage}%)",
            currentUserService.Email ?? "Admissions Office",
            now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ENTRANCE_SCORE_RECORDED", nameof(EntranceExamScore), existing.Id.ToString(), new { exam.Code, app.ApplicationNumber, existing.Percentage }, tenantId, cancellationToken: cancellationToken);

        return new EntranceExamScoreDto(
            existing.Id,
            existing.EntranceExamId,
            existing.ApplicationId,
            app.ApplicationNumber,
            $"{app.FirstName} {app.LastName}",
            existing.HallTicketNumber,
            existing.MarksObtained,
            existing.Percentage,
            existing.IsPresent,
            existing.IsQualified,
            existing.Remarks,
            existing.RecordedAtUtc);
    }

    public async Task<IReadOnlyList<CounselingSessionDto>> GetCounselingSessionsAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.CounselingSessions.AsNoTracking().Where(s => s.TenantId == tenantId);
        if (admissionCycleId.HasValue)
        {
            query = query.Where(s => s.AdmissionCycleId == admissionCycleId.Value);
        }

        var sessions = await query.OrderBy(s => s.SessionDate).ToListAsync(cancellationToken);
        var cycles = await dbContext.AdmissionCycles.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Title, cancellationToken);

        return sessions.Select(s => new CounselingSessionDto(
            s.Id,
            s.AdmissionCycleId,
            cycles.GetValueOrDefault(s.AdmissionCycleId, string.Empty),
            s.Title,
            s.SessionDate,
            s.StartTime,
            s.EndTime,
            s.VenueOrMeetingLink,
            s.CounselorName,
            s.MaxSlots,
            s.BookedSlots,
            s.Status,
            s.Notes)).ToArray();
    }

    public async Task<CounselingSessionDto> CreateCounselingSessionAsync(UpsertCounselingSessionRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        if (!await dbContext.AdmissionCycles.AnyAsync(c => c.Id == request.AdmissionCycleId && c.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(AdmissionCycle), request.AdmissionCycleId);
        }

        var session = CounselingSession.Create(
            tenantId,
            request.AdmissionCycleId,
            request.Title,
            request.SessionDate,
            request.StartTime,
            request.EndTime,
            request.VenueOrMeetingLink,
            request.CounselorName,
            request.MaxSlots,
            request.Status,
            request.Notes);

        dbContext.CounselingSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("COUNSELING_SESSION_CREATED", nameof(CounselingSession), session.Id.ToString(), new { session.Title, session.SessionDate }, tenantId, cancellationToken: cancellationToken);

        return (await GetCounselingSessionsAsync(tenantId, request.AdmissionCycleId, cancellationToken)).First(x => x.Id == session.Id);
    }

    public async Task<IReadOnlyList<CounselingAppointmentDto>> GetAppointmentsAsync(Guid sessionId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var session = await dbContext.CounselingSessions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(CounselingSession), sessionId);

        var appointments = await dbContext.CounselingAppointments.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.CounselingSessionId == sessionId)
            .OrderBy(a => a.SlotNumber)
            .ToListAsync(cancellationToken);

        var appIds = appointments.Select(a => a.ApplicationId).Distinct().ToList();
        var apps = await dbContext.AdmissionApplications.AsNoTracking()
            .Where(a => a.TenantId == tenantId && appIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, a => new { a.ApplicationNumber, FullName = $"{a.FirstName} {a.LastName}" }, cancellationToken);

        return appointments.Select(a =>
        {
            var info = apps.GetValueOrDefault(a.ApplicationId);
            return new CounselingAppointmentDto(
                a.Id,
                a.CounselingSessionId,
                session.Title,
                a.ApplicationId,
                info?.ApplicationNumber ?? string.Empty,
                info?.FullName ?? string.Empty,
                a.SlotNumber,
                a.Attended,
                a.CounselorNotes,
                a.ScheduledAtUtc);
        }).ToArray();
    }

    public async Task<CounselingAppointmentDto> ScheduleAppointmentAsync(Guid sessionId, ScheduleCounselingAppointmentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var session = await dbContext.CounselingSessions.FirstOrDefaultAsync(s => s.Id == sessionId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(CounselingSession), sessionId);

        if (session.Status == CounselingSessionStatus.Cancelled || session.BookedSlots >= session.MaxSlots)
        {
            throw new ConflictException("Counseling session has no remaining slots available.");
        }

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == request.ApplicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), request.ApplicationId);

        if (await dbContext.CounselingAppointments.AnyAsync(x => x.TenantId == tenantId && x.CounselingSessionId == sessionId && x.ApplicationId == app.Id, cancellationToken))
        {
            throw new ConflictException("Applicant is already scheduled for this counseling session.");
        }

        var now = dateTimeProvider.UtcNow;
        var slot = session.ReserveNextSlot();
        var appointment = CounselingAppointment.Create(tenantId, sessionId, app.Id, slot, request.CounselorNotes, now);
        dbContext.CounselingAppointments.Add(appointment);

        var previousStage = app.CurrentStage;
        if (previousStage is AdmissionStage.Submitted or AdmissionStage.Verification or AdmissionStage.EligibilityReview or AdmissionStage.MeritSelection)
        {
            app.SetStage(AdmissionStage.CounselingScheduled, $"Scheduled counseling slot #{slot}");
        }

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId,
            app.Id,
            previousStage,
            app.CurrentStage,
            "Counseling Scheduled",
            $"{session.Title} on {session.SessionDate:yyyy-MM-dd} {session.StartTime} (Slot #{slot})",
            currentUserService.Email ?? "Admissions Office",
            now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("COUNSELING_APPOINTMENT_SCHEDULED", nameof(CounselingAppointment), appointment.Id.ToString(), new { session.Title, app.ApplicationNumber, slot }, tenantId, cancellationToken: cancellationToken);

        return new CounselingAppointmentDto(
            appointment.Id,
            session.Id,
            session.Title,
            app.Id,
            app.ApplicationNumber,
            $"{app.FirstName} {app.LastName}",
            appointment.SlotNumber,
            appointment.Attended,
            appointment.CounselorNotes,
            appointment.ScheduledAtUtc);
    }

    public async Task<CounselingAppointmentDto> MarkAttendanceAsync(Guid appointmentId, MarkCounselingAttendanceRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var appointment = await dbContext.CounselingAppointments.FirstOrDefaultAsync(a => a.Id == appointmentId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(CounselingAppointment), appointmentId);

        appointment.MarkAttendance(request.Attended, request.CounselorNotes);
        await dbContext.SaveChangesAsync(cancellationToken);

        return (await GetAppointmentsAsync(appointment.CounselingSessionId, tenantId, cancellationToken)).First(x => x.Id == appointmentId);
    }

    private async Task EnsureCycleCourseBranchExistAsync(Guid tenantId, Guid cycleId, Guid courseId, Guid? branchId, CancellationToken cancellationToken)
    {
        if (!await dbContext.AdmissionCycles.AnyAsync(c => c.Id == cycleId && c.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(AdmissionCycle), cycleId);
        }

        if (!await dbContext.Courses.AnyAsync(c => c.Id == courseId && c.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(Course), courseId);
        }

        if (branchId.HasValue && !await dbContext.Branches.AnyAsync(b => b.Id == branchId.Value && b.CourseId == courseId && b.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(Branch), branchId.Value);
        }
    }
}
