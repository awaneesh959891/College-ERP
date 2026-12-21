using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Admissions.Abstractions;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Domain.Administration;
using CollegeERP.Domain.Admissions;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Students;
using CollegeERP.Infrastructure.Administration.ExportImport;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Admissions.Services;

internal sealed class AdmissionWorkflowService(
    CollegeErpDbContext dbContext,
    AdminTenantResolver resolver,
    ICurrentUserService currentUserService,
    ITenantFileStorageService fileStorage,
    IDateTimeProvider dateTimeProvider,
    IEmailSenderService emailSender,
    IOptions<SecurityOptions> securityOptions,
    ILogger<AdmissionWorkflowService> logger,
    ISecurityAuditLogger auditLogger) : IAdmissionWorkflowService
{
    public async Task<PagedResponse<AdmissionApplicationListItemDto>> GetApplicationsAsync(
        AdmissionApplicationFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.AdmissionApplications.AsNoTracking().Where(a => a.TenantId == tenantId);

        if (request.AdmissionCycleId.HasValue)
        {
            query = query.Where(a => a.AdmissionCycleId == request.AdmissionCycleId.Value);
        }

        if (request.CourseId.HasValue)
        {
            query = query.Where(a => a.PreferredCourseId == request.CourseId.Value);
        }

        if (request.Stage.HasValue)
        {
            query = query.Where(a => a.CurrentStage == request.Stage.Value);
        }

        if (request.Category.HasValue)
        {
            query = query.Where(a => a.Category == request.Category.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLowerInvariant();
            query = query.Where(a =>
                a.ApplicationNumber.ToLower().Contains(term) ||
                a.FirstName.ToLower().Contains(term) ||
                a.LastName.ToLower().Contains(term) ||
                a.Email.ToLower().Contains(term) ||
                (a.GeneratedStudentId != null && a.GeneratedStudentId.ToLower().Contains(term)));
        }

        var desc = !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);
        var items = await query.ToListAsync(cancellationToken);

        IEnumerable<AdmissionApplication> ordered = (request.SortBy?.ToLowerInvariant()) switch
        {
            "applicationnumber" => desc ? items.OrderByDescending(x => x.ApplicationNumber) : items.OrderBy(x => x.ApplicationNumber),
            "meritscore" => desc ? items.OrderByDescending(x => x.MeritScore) : items.OrderBy(x => x.MeritScore),
            "previouspercentage" => desc ? items.OrderByDescending(x => x.PreviousPercentage) : items.OrderBy(x => x.PreviousPercentage),
            "fullname" => desc ? items.OrderByDescending(x => x.FirstName).ThenByDescending(x => x.LastName) : items.OrderBy(x => x.FirstName).ThenBy(x => x.LastName),
            _ => desc ? items.OrderByDescending(x => x.CreatedAtUtc) : items.OrderBy(x => x.CreatedAtUtc)
        };

        var pageNumber = Math.Max(1, request.PageNumber);
        var pageSize = Math.Clamp(request.PageSize, 1, 200);
        var paged = ordered.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

        var cycles = await dbContext.AdmissionCycles.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Title, cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId)
            .ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);

        var dtos = paged.Select(a => new AdmissionApplicationListItemDto(
            a.Id,
            a.AdmissionCycleId,
            cycles.GetValueOrDefault(a.AdmissionCycleId, string.Empty),
            a.ApplicationNumber,
            $"{a.FirstName} {a.LastName}",
            a.Email,
            a.PhoneNumber,
            a.Category,
            courses.GetValueOrDefault(a.PreferredCourseId, string.Empty),
            a.PreferredBranchId.HasValue ? branches.GetValueOrDefault(a.PreferredBranchId.Value) : null,
            a.PreviousPercentage,
            a.EntranceExamScore,
            a.MeritScore,
            a.MeritRank,
            a.CurrentStage,
            a.IsEligible,
            a.ApplicationFeePaid,
            a.AdmissionFeePaid,
            a.GeneratedStudentId,
            a.SubmittedAtUtc,
            a.CreatedAtUtc)).ToArray();

        return new PagedResponse<AdmissionApplicationListItemDto>(dtos, pageNumber, pageSize, items.Count);
    }

    public async Task<AdmissionApplicationDetailDto> GetApplicationDetailAsync(Guid id, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);
        return await AdmissionMappingHelpers.BuildApplicationDetailAsync(dbContext, id, tenantId, cancellationToken);
    }

    public async Task<ExcelExportFileDto> ExportApplicationsAsync(AdmissionApplicationFilterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, true, cancellationToken);
        var all = await GetApplicationsAsync(new AdmissionApplicationFilterRequest
        {
            CollegeId = tenantId,
            AdmissionCycleId = request.AdmissionCycleId,
            CourseId = request.CourseId,
            Stage = request.Stage,
            Category = request.Category,
            SearchTerm = request.SearchTerm,
            SortBy = request.SortBy,
            SortDirection = request.SortDirection,
            PageNumber = 1,
            PageSize = 5000
        }, cancellationToken);

        var headers = new[]
        {
            "Application Number", "Applicant Name", "Email", "Phone", "Category",
            "Course", "Branch", "Qualification %", "Entrance Score", "Merit Score", "Rank",
            "Stage", "App Fee Paid", "Admission Fee Paid", "Student ID"
        };

        var rows = all.Items.Select(a => (IReadOnlyList<object?>)
        [
            a.ApplicationNumber, a.FullName, a.Email, a.PhoneNumber, a.Category.ToString(),
            a.PreferredCourseName, a.PreferredBranchName ?? "", a.PreviousPercentage,
            a.EntranceExamScore, a.MeritScore, a.MeritRank, a.CurrentStage.ToString(),
            a.ApplicationFeePaid ? "Yes" : "No", a.AdmissionFeePaid ? "Yes" : "No",
            a.GeneratedStudentId ?? ""
        ]).ToList();

        await auditLogger.LogAsync("ADMISSION_APPLICATIONS_EXPORTED", nameof(AdmissionApplication), tenantId.ToString(), new { Count = rows.Count }, tenantId, cancellationToken: cancellationToken);
        return XlsxWorkbookBuilder.Build("admission-applications.xlsx", "Applications", headers, rows);
    }

    private static readonly HashSet<string> AllowedDocumentExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".pdf", ".png", ".jpg", ".jpeg", ".webp"
    };

    public async Task<AdmissionDocumentDto> UploadDocumentAsync(
        Guid applicationId,
        Guid? collegeId,
        string documentTypeCode,
        string documentName,
        string fileName,
        string contentType,
        long sizeBytes,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        var ext = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(ext) || !AllowedDocumentExtensions.Contains(ext))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Only PDF, PNG, JPG, JPEG, and WEBP files are permitted."]
            });
        }

        if (sizeBytes <= 0 || sizeBytes > 5_242_880)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Uploaded document must be between 1 byte and 5 MB."]
            });
        }

        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.AdmissionApplications
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        var safeTypeCode = string.IsNullOrWhiteSpace(documentTypeCode) ? "SUPPLEMENTAL" : documentTypeCode.Trim();
        var safeDocName = string.IsNullOrWhiteSpace(documentName) ? Path.GetFileNameWithoutExtension(fileName) : documentName.Trim();

        var stored = await fileStorage.SaveAsync(tenantId, "admissions", fileName, contentType, content, cancellationToken);
        var doc = AdmissionDocument.Create(
            tenantId,
            app.Id,
            safeTypeCode,
            safeDocName,
            stored.FileName,
            stored.ContentType,
            stored.SizeBytes,
            stored.StorageKey);

        dbContext.AdmissionDocuments.Add(doc);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Admissions Reviewer";
        var prevStage = app.CurrentStage;
        if (prevStage == AdmissionStage.Submitted)
        {
            app.SetStage(AdmissionStage.Verification);
        }

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId,
            app.Id,
            prevStage,
            app.CurrentStage,
            "Document Uploaded",
            $"Staff uploaded {doc.DocumentName} ({doc.FileName})",
            actor,
            now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync(
            "ADMISSION_DOCUMENT_UPLOADED",
            nameof(AdmissionDocument),
            doc.Id.ToString(),
            new { app.ApplicationNumber, doc.DocumentTypeCode, doc.FileName },
            tenantId,
            cancellationToken: cancellationToken);

        return new AdmissionDocumentDto(
            doc.Id, doc.DocumentTypeCode, doc.DocumentName, doc.FileName, doc.ContentType,
            doc.SizeBytes, doc.Status, doc.VerificationRemarks, doc.VerifiedBy, doc.VerifiedAtUtc, doc.CreatedAtUtc);
    }

    public async Task<AdmissionDocumentDto> VerifyDocumentAsync(Guid documentId, VerifyAdmissionDocumentRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.AdmissionDocuments.FirstOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionDocument), documentId);

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == doc.ApplicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), doc.ApplicationId);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Admissions Reviewer";
        doc.Verify(request.Status, request.Remarks, actor, now);

        var prevStage = app.CurrentStage;
        if (prevStage == AdmissionStage.Submitted)
        {
            app.SetStage(AdmissionStage.Verification);
        }

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId,
            app.Id,
            prevStage,
            app.CurrentStage,
            $"Document {request.Status}",
            $"{doc.DocumentName}: {request.Remarks ?? request.Status.ToString()}",
            actor,
            now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_DOCUMENT_VERIFIED", nameof(AdmissionDocument), doc.Id.ToString(), new { app.ApplicationNumber, doc.Status }, tenantId, cancellationToken: cancellationToken);

        return new AdmissionDocumentDto(
            doc.Id, doc.DocumentTypeCode, doc.DocumentName, doc.FileName, doc.ContentType,
            doc.SizeBytes, doc.Status, doc.VerificationRemarks, doc.VerifiedBy, doc.VerifiedAtUtc, doc.CreatedAtUtc);
    }

    public async Task<TenantFileStreamResult> DownloadDocumentAsync(Guid documentId, Guid? collegeId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var doc = await dbContext.AdmissionDocuments.AsNoTracking()
            .FirstOrDefaultAsync(d => d.Id == documentId && d.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionDocument), documentId);

        return await fileStorage.OpenReadAsync(tenantId, doc.StorageKey, cancellationToken);
    }

    public async Task<AdmissionApplicationDetailDto> EvaluateEligibilityAsync(
        Guid applicationId,
        EvaluateEligibilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == applicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        var cycle = await dbContext.AdmissionCycles.AsNoTracking()
            .FirstAsync(c => c.Id == app.AdmissionCycleId && c.TenantId == tenantId, cancellationToken);

        var rule = await dbContext.AdmissionQuotaRules.AsNoTracking()
            .Where(q => q.TenantId == tenantId &&
                        q.AdmissionCycleId == app.AdmissionCycleId &&
                        q.CourseId == app.PreferredCourseId &&
                        (q.BranchId == app.PreferredBranchId || q.BranchId == null) &&
                        q.IsActive)
            .OrderByDescending(q => q.Category == app.Category)
            .ThenByDescending(q => q.BranchId == app.PreferredBranchId)
            .FirstOrDefaultAsync(cancellationToken);

        var minPercentage = rule?.MinimumQualificationPercentage ?? cycle.DefaultMinimumPercentage;
        var minEntrance = rule?.MinimumEntranceScore ?? 0m;
        var reasons = new List<string>();

        if (app.PreviousPercentage < minPercentage)
        {
            reasons.Add($"Qualification score {app.PreviousPercentage}% is below required {minPercentage}%.");
        }

        if (cycle.RequiresEntranceExam && minEntrance > 0 && (!app.EntranceExamScore.HasValue || app.EntranceExamScore.Value < minEntrance))
        {
            reasons.Add($"Entrance exam score ({app.EntranceExamScore?.ToString("F2") ?? "missing"}) is below minimum {minEntrance:F2}.");
        }

        if (rule?.MaxAgeYears is { } maxAge)
        {
            var refDate = DateOnly.FromDateTime(dateTimeProvider.UtcNow.UtcDateTime);
            var age = refDate.Year - app.DateOfBirth.Year;
            if (app.DateOfBirth > refDate.AddYears(-age)) age--;
            if (age > maxAge)
            {
                reasons.Add($"Applicant age ({age}) exceeds limit ({maxAge}).");
            }
        }

        bool isEligible;
        string notes;
        if (request.OverrideEligible.HasValue)
        {
            isEligible = request.OverrideEligible.Value;
            notes = string.IsNullOrWhiteSpace(request.Notes)
                ? (isEligible ? "Manually marked eligible." : "Manually marked ineligible.")
                : request.Notes.Trim();
        }
        else
        {
            isEligible = reasons.Count == 0;
            notes = isEligible
                ? $"Eligible (Qualified >= {minPercentage}%)."
                : string.Join(" ", reasons);
        }

        var prevStage = app.CurrentStage;
        app.SetEligibility(isEligible, notes, advanceStage: true);

        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Admissions Reviewer";
        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId, app.Id, prevStage, app.CurrentStage,
            isEligible ? "Eligibility Confirmed" : "Eligibility Rejected",
            notes, actor, now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_ELIGIBILITY_EVALUATED", nameof(AdmissionApplication), app.Id.ToString(), new { app.ApplicationNumber, isEligible }, tenantId, cancellationToken: cancellationToken);

        return await AdmissionMappingHelpers.BuildApplicationDetailAsync(dbContext, app.Id, tenantId, cancellationToken);
    }

    public async Task<IReadOnlyList<MeritListEntryDto>> GenerateMeritListAsync(
        GenerateMeritListRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var cycle = await dbContext.AdmissionCycles.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == request.AdmissionCycleId && c.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionCycle), request.AdmissionCycleId);

        var query = dbContext.AdmissionApplications
            .Where(a => a.TenantId == tenantId &&
                        a.AdmissionCycleId == request.AdmissionCycleId &&
                        a.CurrentStage != AdmissionStage.Rejected &&
                        a.CurrentStage != AdmissionStage.Withdrawn &&
                        a.CurrentStage != AdmissionStage.Draft &&
                        (a.IsEligible == null || a.IsEligible == true));

        if (request.CourseId.HasValue)
        {
            query = query.Where(a => a.PreferredCourseId == request.CourseId.Value);
        }

        var candidates = await query.ToListAsync(cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? "Admissions Committee";

        foreach (var app in candidates)
        {
            decimal score;
            if (cycle.RequiresEntranceExam && app.EntranceExamScore.HasValue)
            {
                var totalWeight = Math.Max(1m, request.QualificationWeightPercent + request.EntranceWeightPercent);
                score = ((app.PreviousPercentage * request.QualificationWeightPercent) +
                         (app.EntranceExamScore.Value * request.EntranceWeightPercent)) / totalWeight;
            }
            else
            {
                score = app.PreviousPercentage;
            }

            app.UpdateMerit(null, score, null, moveToMeritStage: false);
        }

        var ranked = candidates
            .OrderByDescending(a => a.MeritScore)
            .ThenByDescending(a => a.PreviousPercentage)
            .ThenBy(a => a.SubmittedAtUtc ?? a.CreatedAtUtc)
            .ToList();

        for (var i = 0; i < ranked.Count; i++)
        {
            var app = ranked[i];
            var prev = app.CurrentStage;
            app.UpdateMerit(null, app.MeritScore, i + 1, moveToMeritStage: true);

            if (prev != app.CurrentStage)
            {
                dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
                    tenantId, app.Id, prev, app.CurrentStage,
                    "Merit Ranked", $"Merit Score {app.MeritScore:F2}, Rank #{i + 1}", actor, now));
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_MERIT_LIST_GENERATED", nameof(AdmissionCycle), cycle.Id.ToString(), new { cycle.Code, RankedCount = ranked.Count }, tenantId, cancellationToken: cancellationToken);

        return await GetMeritListAsync(request.AdmissionCycleId, request.CourseId, tenantId, cancellationToken);
    }

    public async Task<IReadOnlyList<MeritListEntryDto>> GetMeritListAsync(
        Guid admissionCycleId,
        Guid? courseId,
        Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var query = dbContext.AdmissionApplications.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.AdmissionCycleId == admissionCycleId && a.MeritRank != null);

        if (courseId.HasValue)
        {
            query = query.Where(a => a.PreferredCourseId == courseId.Value);
        }

        var items = (await query.ToListAsync(cancellationToken))
            .OrderBy(a => a.MeritRank)
            .ToList();

        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId)
            .ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);

        return items.Select(a => new MeritListEntryDto(
            a.MeritRank ?? 0,
            a.Id,
            a.ApplicationNumber,
            $"{a.FirstName} {a.LastName}",
            a.Category,
            courses.GetValueOrDefault(a.PreferredCourseId, string.Empty),
            a.PreviousPercentage,
            a.EntranceExamScore,
            a.MeritScore,
            a.CurrentStage)).ToArray();
    }

    public async Task<SeatAllocationRunSummaryDto> RunSeatAllocationAsync(
        RunSeatAllocationRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var rulesQuery = dbContext.AdmissionQuotaRules
            .Where(q => q.TenantId == tenantId && q.AdmissionCycleId == request.AdmissionCycleId && q.IsActive);
        if (request.CourseId.HasValue)
        {
            rulesQuery = rulesQuery.Where(q => q.CourseId == request.CourseId.Value);
        }

        var rules = await rulesQuery.ToListAsync(cancellationToken);
        var activeAllocations = await dbContext.SeatAllocations
            .Where(s => s.TenantId == tenantId &&
                        s.AdmissionCycleId == request.AdmissionCycleId &&
                        (s.Status == SeatAllocationStatus.Allocated ||
                         s.Status == SeatAllocationStatus.Confirmed ||
                         s.Status == SeatAllocationStatus.Promoted))
            .ToListAsync(cancellationToken);

        var existingAppIds = activeAllocations.Select(s => s.ApplicationId).ToHashSet();

        // Track remaining seats per (CourseId, BranchId, Category)
        var remaining = new Dictionary<(Guid, Guid?, ReservationCategory), int>();
        foreach (var r in rules)
        {
            var used = activeAllocations.Count(s => s.CourseId == r.CourseId && s.BranchId == r.BranchId && s.AllocatedCategory == r.Category);
            remaining[(r.CourseId, r.BranchId, r.Category)] = Math.Max(0, r.TotalSeats - used);
        }

        var candidatesQuery = dbContext.AdmissionApplications
            .Where(a => a.TenantId == tenantId &&
                        a.AdmissionCycleId == request.AdmissionCycleId &&
                        a.CurrentStage != AdmissionStage.Rejected &&
                        a.CurrentStage != AdmissionStage.Withdrawn &&
                        a.CurrentStage != AdmissionStage.Enrolled &&
                        a.CurrentStage != AdmissionStage.Draft &&
                        (a.IsEligible == null || a.IsEligible == true));

        if (request.CourseId.HasValue)
        {
            candidatesQuery = candidatesQuery.Where(a => a.PreferredCourseId == request.CourseId.Value);
        }

        var candidates = (await candidatesQuery.ToListAsync(cancellationToken))
            .Where(a => !existingAppIds.Contains(a.Id))
            .OrderBy(a => a.MeritRank ?? int.MaxValue)
            .ThenByDescending(a => a.MeritScore)
            .ToList();

        // Remove stale waitlisted allocations for these candidates before recomputing
        var staleWaitlist = await dbContext.SeatAllocations
            .Where(s => s.TenantId == tenantId && s.AdmissionCycleId == request.AdmissionCycleId && s.Status == SeatAllocationStatus.Waitlisted)
            .ToListAsync(cancellationToken);
        foreach (var stale in staleWaitlist)
        {
            stale.Revoke("Recomputed in seat allocation run.");
        }

        var now = dateTimeProvider.UtcNow;
        var expiresAt = now.AddDays(Math.Clamp(request.OfferExpiryDays, 1, 60));
        var actor = currentUserService.Email ?? "Seat Allocation Engine";

        var waitlistCounters = new Dictionary<(Guid, Guid?), int>();
        var createdAllocations = new List<SeatAllocation>();
        var allocatedCount = 0;
        var waitlistedCount = 0;

        foreach (var app in candidates)
        {
            var rank = app.MeritRank ?? 1;
            ReservationCategory? assignedCategory = null;

            if (TryConsumeSeat(remaining, app.PreferredCourseId, app.PreferredBranchId, app.Category))
            {
                assignedCategory = app.Category;
            }
            else if (app.Category != ReservationCategory.General &&
                     TryConsumeSeat(remaining, app.PreferredCourseId, app.PreferredBranchId, ReservationCategory.General))
            {
                assignedCategory = ReservationCategory.General;
            }

            var prevStage = app.CurrentStage;
            if (assignedCategory.HasValue)
            {
                var alloc = SeatAllocation.CreateAllocated(
                    tenantId, request.AdmissionCycleId, app.Id,
                    app.PreferredCourseId, app.PreferredBranchId,
                    assignedCategory.Value, rank, now, expiresAt,
                    $"Allocated under {assignedCategory.Value} quota (Merit Rank #{rank}).");

                dbContext.SeatAllocations.Add(alloc);
                createdAllocations.Add(alloc);
                app.SetStage(AdmissionStage.SeatAllocated);
                allocatedCount++;

                dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
                    tenantId, app.Id, prevStage, app.CurrentStage,
                    "Seat Allocated", alloc.Remarks, actor, now));
            }
            else
            {
                var key = (app.PreferredCourseId, app.PreferredBranchId);
                waitlistCounters[key] = waitlistCounters.GetValueOrDefault(key, 0) + 1;
                var pos = waitlistCounters[key];

                var wait = SeatAllocation.CreateWaitlisted(
                    tenantId, request.AdmissionCycleId, app.Id,
                    app.PreferredCourseId, app.PreferredBranchId,
                    app.Category, rank, pos, now,
                    $"Placed on waitlist position #{pos} for {app.Category}.");

                dbContext.SeatAllocations.Add(wait);
                createdAllocations.Add(wait);
                app.SetStage(AdmissionStage.Waitlisted);
                waitlistedCount++;

                dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
                    tenantId, app.Id, prevStage, app.CurrentStage,
                    "Waitlisted", wait.Remarks, actor, now));
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("SEAT_ALLOCATION_EXECUTED", nameof(AdmissionCycle), request.AdmissionCycleId.ToString(),
            new { Evaluated = candidates.Count, Allocated = allocatedCount, Waitlisted = waitlistedCount }, tenantId, cancellationToken: cancellationToken);

        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToDictionaryAsync(c => c.Id, c => c.Name, cancellationToken);
        var branches = await dbContext.Branches.AsNoTracking().Where(b => b.TenantId == tenantId).ToDictionaryAsync(b => b.Id, b => b.Name, cancellationToken);
        var appLookup = candidates.ToDictionary(a => a.Id);

        var dtos = createdAllocations.Select(s =>
        {
            var a = appLookup[s.ApplicationId];
            return new SeatAllocationDto(
                s.Id, s.AdmissionCycleId, s.ApplicationId, a.ApplicationNumber, $"{a.FirstName} {a.LastName}",
                s.CourseId, courses.GetValueOrDefault(s.CourseId, string.Empty),
                s.BranchId, s.BranchId.HasValue ? branches.GetValueOrDefault(s.BranchId.Value) : null,
                s.AllocatedCategory, s.MeritRankSnapshot, s.WaitlistPosition, s.Status,
                s.AllocatedAtUtc, s.ExpiresAtUtc, s.Remarks);
        }).ToArray();

        return new SeatAllocationRunSummaryDto(candidates.Count, allocatedCount, waitlistedCount, dtos);
    }

    public async Task<SeatAllocationDto> PromoteWaitlistedAsync(
        Guid allocationId,
        PromoteWaitlistedRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var alloc = await dbContext.SeatAllocations.FirstOrDefaultAsync(s => s.Id == allocationId && s.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(SeatAllocation), allocationId);

        if (alloc.Status != SeatAllocationStatus.Waitlisted)
        {
            throw new ConflictException("Only waitlisted seat entries can be promoted.");
        }

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == alloc.ApplicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), alloc.ApplicationId);

        var now = dateTimeProvider.UtcNow;
        var prevStage = app.CurrentStage;
        alloc.PromoteFromWaitlist(now, now.AddDays(Math.Clamp(request.OfferExpiryDays, 1, 60)), request.Remarks ?? "Promoted from waitlist.");
        app.SetStage(AdmissionStage.SeatAllocated, alloc.Remarks);

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId, app.Id, prevStage, app.CurrentStage,
            "Waitlist Promoted", alloc.Remarks, currentUserService.Email ?? "Admissions Office", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("WAITLIST_PROMOTED", nameof(SeatAllocation), alloc.Id.ToString(), new { app.ApplicationNumber }, tenantId, cancellationToken: cancellationToken);

        var courseName = await dbContext.Courses.Where(c => c.Id == alloc.CourseId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? string.Empty;
        var branchName = alloc.BranchId.HasValue
            ? await dbContext.Branches.Where(b => b.Id == alloc.BranchId.Value).Select(b => b.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        return new SeatAllocationDto(
            alloc.Id, alloc.AdmissionCycleId, alloc.ApplicationId, app.ApplicationNumber, $"{app.FirstName} {app.LastName}",
            alloc.CourseId, courseName, alloc.BranchId, branchName, alloc.AllocatedCategory,
            alloc.MeritRankSnapshot, alloc.WaitlistPosition, alloc.Status, alloc.AllocatedAtUtc, alloc.ExpiresAtUtc, alloc.Remarks);
    }

    public async Task<AdmissionApplicationDetailDto> AdvanceStageAsync(Guid applicationId, AdvanceStageRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == applicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        var now = dateTimeProvider.UtcNow;
        var prev = app.CurrentStage;
        app.SetStage(request.TargetStage, request.Remarks);

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId, app.Id, prev, app.CurrentStage,
            $"Stage Updated to {request.TargetStage}", request.Remarks,
            currentUserService.Email ?? "Admissions Reviewer", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        return await AdmissionMappingHelpers.BuildApplicationDetailAsync(dbContext, app.Id, tenantId, cancellationToken);
    }

    public async Task<AdmissionApplicationDetailDto> DecideApplicationAsync(Guid applicationId, DecideApplicationRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == applicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        var now = dateTimeProvider.UtcNow;
        var prev = app.CurrentStage;
        var actor = currentUserService.Email ?? "Admissions Committee";

        if (request.Approve)
        {
            app.Approve(now, request.Remarks);
        }
        else
        {
            var reason = string.IsNullOrWhiteSpace(request.Remarks) ? "Application rejected by admissions review." : request.Remarks.Trim();
            app.Reject(reason);
        }

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId, app.Id, prev, app.CurrentStage,
            request.Approve ? "Admission Approved" : "Admission Rejected",
            request.Remarks, actor, now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync(request.Approve ? "ADMISSION_APPROVED" : "ADMISSION_REJECTED", nameof(AdmissionApplication), app.Id.ToString(), new { app.ApplicationNumber }, tenantId, cancellationToken: cancellationToken);

        return await AdmissionMappingHelpers.BuildApplicationDetailAsync(dbContext, app.Id, tenantId, cancellationToken);
    }

    public async Task<AdmissionOfferLetterDto> IssueOfferLetterAsync(Guid applicationId, IssueOfferLetterRequest request, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == applicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        var seat = await dbContext.SeatAllocations
            .Where(s => s.TenantId == tenantId && s.ApplicationId == app.Id &&
                        (s.Status == SeatAllocationStatus.Allocated || s.Status == SeatAllocationStatus.Promoted || s.Status == SeatAllocationStatus.Confirmed))
            .OrderByDescending(s => s.AllocatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (seat is null)
        {
            // Auto-create an allocated seat if directly approved without quota run
            var nowSeat = dateTimeProvider.UtcNow;
            seat = SeatAllocation.CreateAllocated(
                tenantId, app.AdmissionCycleId, app.Id,
                app.PreferredCourseId, app.PreferredBranchId,
                app.Category, app.MeritRank ?? 1, nowSeat, nowSeat.AddDays(request.ValidDays),
                "Direct allocation on offer issuance.");
            dbContext.SeatAllocations.Add(seat);
        }

        var collegeInfo = await dbContext.Colleges.IgnoreQueryFilters()
            .Where(c => (c.TenantId == tenantId || c.Id == tenantId) && !c.IsDeleted)
            .Select(c => new { c.Name, c.Slug, c.SupportEmail, c.PrimaryEmail })
            .FirstOrDefaultAsync(cancellationToken);
        var collegeName = collegeInfo?.Name ?? "College";
        var courseName = await dbContext.Courses.Where(c => c.Id == seat.CourseId).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken) ?? "Course";
        var branchName = seat.BranchId.HasValue
            ? await dbContext.Branches.Where(b => b.Id == seat.BranchId.Value).Select(b => b.Name).FirstOrDefaultAsync(cancellationToken)
            : null;
        var cycle = await dbContext.AdmissionCycles.AsNoTracking().FirstAsync(c => c.Id == app.AdmissionCycleId, cancellationToken);

        var now = dateTimeProvider.UtcNow;
        var validUntil = now.AddDays(Math.Clamp(request.ValidDays, 1, 90));
        var offerNumber = $"OFR-{cycle.Code}-{app.ApplicationNumber[^4..]}";
        var feeSummary = string.IsNullOrWhiteSpace(request.CustomTuitionSummary)
            ? $"Admission Fee: {cycle.CurrencyCode} {cycle.AdmissionFeeAmount:F2} due before {validUntil:yyyy-MM-dd}"
            : request.CustomTuitionSummary.Trim();

        var template = await dbContext.DocumentTemplates.AsNoTracking()
            .Where(t => t.TenantId == tenantId && t.Category == DocumentTemplateCategory.Offer && t.IsActive)
            .OrderByDescending(t => t.Version)
            .FirstOrDefaultAsync(cancellationToken);

        string subject;
        string body;
        string? tplCode = null;
        if (template is not null)
        {
            tplCode = template.Code;
            subject = ReplacePlaceholders(template.SubjectLine, app, collegeName, courseName, offerNumber, validUntil, feeSummary);
            body = ReplacePlaceholders(template.BodyTemplate, app, collegeName, courseName, offerNumber, validUntil, feeSummary);
        }
        else
        {
            subject = $"Provisional Offer of Admission — {courseName} ({collegeName})";
            body = $"Dear {app.FirstName} {app.LastName},\n\nCongratulations! {collegeName} is pleased to offer you provisional admission to {courseName} under the {seat.AllocatedCategory} category (Application {app.ApplicationNumber}).\n\n{feeSummary}.\n\nSincerely,\nOffice of Admissions";
        }

        // Revoke previous active offer letters
        var prevOffers = await dbContext.AdmissionOfferLetters
            .Where(o => o.TenantId == tenantId && o.ApplicationId == app.Id && o.Status == OfferLetterStatus.Issued)
            .ToListAsync(cancellationToken);
        foreach (var prev in prevOffers)
        {
            prev.Revoke();
        }

        var offer = AdmissionOfferLetter.Create(tenantId, app.Id, seat.Id, offerNumber, tplCode, subject, body, feeSummary, validUntil, now);
        dbContext.AdmissionOfferLetters.Add(offer);

        var prevStage = app.CurrentStage;
        app.SetStage(AdmissionStage.OfferIssued);
        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId, app.Id, prevStage, app.CurrentStage,
            "Offer Letter Issued", $"Offer {offerNumber} valid until {validUntil:yyyy-MM-dd}",
            currentUserService.Email ?? "Admissions Office", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("OFFER_LETTER_ISSUED", nameof(AdmissionOfferLetter), offer.Id.ToString(), new { app.ApplicationNumber, offerNumber }, tenantId, cancellationToken: cancellationToken);

        try
        {
            var (emailSubject, htmlBody, plainBody) = AdmissionEmailBuilder.BuildOfferLetterEmail(
                collegeName,
                collegeInfo?.Slug,
                collegeInfo?.SupportEmail ?? collegeInfo?.PrimaryEmail,
                $"{app.FirstName} {app.LastName}",
                app.ApplicationNumber,
                offer.OfferNumber,
                courseName,
                branchName,
                seat.AllocatedCategory.ToString(),
                seat.MeritRankSnapshot,
                offer.TuitionFeeSummary,
                offer.ValidUntilUtc,
                offer.SubjectLine,
                offer.RenderedBody,
                securityOptions.Value.ClientAppBaseUrl);

            await emailSender.SendEmailAsync(app.Email, emailSubject, htmlBody, plainBody, cancellationToken);
            await auditLogger.LogAsync("OFFER_LETTER_EMAIL_SENT", nameof(AdmissionOfferLetter), offer.Id.ToString(), new { app.Email, offerNumber }, tenantId, cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send offer letter email for application {ApplicationNumber} to {Email}.", app.ApplicationNumber, app.Email);
        }

        return new AdmissionOfferLetterDto(
            offer.Id, offer.ApplicationId, offer.SeatAllocationId, offer.OfferNumber, offer.TemplateCode,
            offer.SubjectLine, offer.RenderedBody, offer.TuitionFeeSummary, offer.ValidUntilUtc,
            offer.Status, offer.IssuedAtUtc, offer.RespondedAtUtc);
    }

    public async Task<AdmissionPaymentDto> RecordPaymentAsync(
        Guid applicationId,
        RecordAdmissionPaymentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == applicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        var cycle = await dbContext.AdmissionCycles.AsNoTracking().FirstAsync(c => c.Id == app.AdmissionCycleId, cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var receipt = $"RCP-{now:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";

        var payment = AdmissionPayment.Create(
            tenantId, app.Id, request.Purpose, request.Amount, cycle.CurrencyCode,
            request.PaymentMethod, request.TransactionReference, receipt, now, request.Notes);

        var prevStage = app.CurrentStage;
        app.MarkPayment(request.Purpose);
        dbContext.AdmissionPayments.Add(payment);

        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId, app.Id, prevStage, app.CurrentStage,
            $"{request.Purpose} Recorded", $"Receipt {receipt} · {cycle.CurrencyCode} {request.Amount:F2}",
            currentUserService.Email ?? "Finance Office", now));

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_PAYMENT_RECORDED", nameof(AdmissionPayment), payment.Id.ToString(), new { app.ApplicationNumber, request.Purpose, receipt }, tenantId, cancellationToken: cancellationToken);

        return new AdmissionPaymentDto(
            payment.Id, payment.Purpose, payment.Amount, payment.CurrencyCode,
            payment.PaymentMethod, payment.TransactionReference, payment.ReceiptNumber,
            payment.Status, payment.PaidAtUtc, payment.Notes);
    }

    public async Task<EnrolledStudentRecordDto> ConfirmEnrollmentAsync(
        Guid applicationId,
        ConfirmEnrollmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(request.CollegeId, false, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var app = await dbContext.AdmissionApplications.FirstOrDefaultAsync(a => a.Id == applicationId && a.TenantId == tenantId, cancellationToken)
            ?? throw new NotFoundException(nameof(AdmissionApplication), applicationId);

        if (app.CurrentStage == AdmissionStage.Enrolled)
        {
            throw new ConflictException($"Applicant is already enrolled with Student ID '{app.GeneratedStudentId}'.");
        }

        if (app.CurrentStage is AdmissionStage.Rejected or AdmissionStage.Withdrawn)
        {
            throw new ConflictException("Cannot enroll a rejected or withdrawn application.");
        }

        var cycle = await dbContext.AdmissionCycles.FirstAsync(c => c.Id == app.AdmissionCycleId && c.TenantId == tenantId, cancellationToken);
        if (cycle.AdmissionFeeAmount > 0 && !app.AdmissionFeePaid)
        {
            throw new ConflictException("Admission fee must be recorded as paid before confirming enrollment.");
        }

        if (request.SectionId.HasValue && !await dbContext.Sections.AnyAsync(s => s.Id == request.SectionId.Value && s.TenantId == tenantId, cancellationToken))
        {
            throw new NotFoundException(nameof(Section), request.SectionId.Value);
        }

        var seat = await dbContext.SeatAllocations
            .Where(s => s.TenantId == tenantId && s.ApplicationId == app.Id &&
                        (s.Status == SeatAllocationStatus.Allocated || s.Status == SeatAllocationStatus.Promoted || s.Status == SeatAllocationStatus.Confirmed))
            .OrderByDescending(s => s.AllocatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        seat?.Confirm();

        var now = dateTimeProvider.UtcNow;
        var studentIdNumber = cycle.GenerateNextStudentId(cycle.StartDate.Year);
        var prevStage = app.CurrentStage;
        app.CompleteEnrollment(studentIdNumber, request.SectionId, now);

        var enrolled = EnrolledStudentRecord.Create(
            tenantId,
            app.Id,
            studentIdNumber,
            app.FirstName,
            app.LastName,
            app.Email,
            app.PhoneNumber,
            cycle.AcademicYearId,
            seat?.CourseId ?? app.PreferredCourseId,
            seat?.BranchId ?? app.PreferredBranchId,
            request.SectionId,
            seat?.AllocatedCategory ?? app.Category,
            DateOnly.FromDateTime(now.UtcDateTime),
            now);

        dbContext.EnrolledStudentRecords.Add(enrolled);
        dbContext.AdmissionApplicationHistories.Add(AdmissionApplicationHistory.Create(
            tenantId, app.Id, prevStage, app.CurrentStage,
            "Enrollment Confirmed", $"Generated Student ID: {studentIdNumber}. {request.Remarks}".Trim(),
            currentUserService.Email ?? "Registrar", now));

        var sisStudent = await dbContext.Students
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.StudentIdNumber == studentIdNumber, cancellationToken);
        if (sisStudent is null)
        {
            var enrolledCourseId = seat?.CourseId ?? app.PreferredCourseId;
            var enrolledBranchId = seat?.BranchId ?? app.PreferredBranchId;
            var enrolledCourse = await dbContext.Courses.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == enrolledCourseId && c.TenantId == tenantId, cancellationToken);
            var enrolledProgram = enrolledCourse is null
                ? null
                : await dbContext.AcademicPrograms.AsNoTracking()
                    .FirstOrDefaultAsync(p => p.Id == enrolledCourse.ProgramId && p.TenantId == tenantId, cancellationToken);
            var firstSemesterId = await dbContext.Semesters.AsNoTracking()
                .Where(s => s.TenantId == tenantId && s.AcademicYearId == cycle.AcademicYearId)
                .OrderBy(s => s.SequenceNumber)
                .Select(s => (Guid?)s.Id)
                .FirstOrDefaultAsync(cancellationToken);

            var parsedGender = Enum.TryParse<StudentGender>(app.Gender, true, out var g)
                ? g
                : StudentGender.Unspecified;
            var graduationDate = enrolledProgram is not null && enrolledProgram.DurationYears > 0
                ? DateOnly.FromDateTime(now.UtcDateTime).AddYears(enrolledProgram.DurationYears)
                : DateOnly.FromDateTime(now.UtcDateTime).AddYears(4);

            sisStudent = Student.Create(
                tenantId,
                studentIdNumber,
                app.FirstName,
                null,
                app.LastName,
                app.Email,
                app.PhoneNumber,
                app.DateOfBirth,
                parsedGender,
                null,
                "Domestic",
                app.Category.ToString(),
                app.Address,
                null,
                app.City,
                app.State,
                app.Country,
                null,
                null,
                enrolledProgram?.DepartmentId,
                enrolledCourse?.ProgramId,
                enrolledCourseId,
                enrolledBranchId,
                cycle.AcademicYearId,
                firstSemesterId,
                request.SectionId,
                1,
                $"{cycle.StartDate.Year}-{graduationDate.Year}",
                DateOnly.FromDateTime(now.UtcDateTime),
                graduationDate,
                "Regular",
                null,
                app.Id,
                null,
                now);

            dbContext.Students.Add(sisStudent);

            if (!string.IsNullOrWhiteSpace(app.GuardianName))
            {
                dbContext.StudentGuardians.Add(StudentGuardian.Create(
                    tenantId,
                    sisStudent.Id,
                    app.GuardianName,
                    GuardianRelationship.LegalGuardian,
                    app.GuardianPhone ?? app.PhoneNumber,
                    null,
                    null,
                    app.Address,
                    isPrimaryGuardian: true,
                    receivesPortalNotifications: true));
            }

            if (!string.IsNullOrWhiteSpace(app.PreviousQualification))
            {
                dbContext.StudentAcademicHistories.Add(StudentAcademicHistory.Create(
                    tenantId,
                    sisStudent.Id,
                    app.PreviousQualification,
                    app.PreviousInstitution,
                    app.PreviousBoard,
                    app.PassingYear,
                    app.PreviousPercentage,
                    null,
                    app.ApplicationNumber,
                    "Imported from admission application"));
            }

            dbContext.StudentLifecycleEvents.Add(StudentLifecycleEvent.Create(
                tenantId,
                sisStudent.Id,
                LifecycleActionType.Enrolled,
                "Enrolled from Admissions",
                $"Student enrolled via admission application {app.ApplicationNumber} with Student ID {studentIdNumber}.",
                app.CurrentStage.ToString(),
                StudentStatus.Active.ToString(),
                currentUserService.Email ?? "Registrar",
                now));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await auditLogger.LogAsync("ADMISSION_ENROLLMENT_CONFIRMED", nameof(EnrolledStudentRecord), enrolled.Id.ToString(), new { app.ApplicationNumber, studentIdNumber }, tenantId, cancellationToken: cancellationToken);

        var normalizedEmail = app.Email.Trim().ToLowerInvariant();
        var normalizedStudentRole = SystemRoles.Student.ToUpperInvariant();
        var studentRole = await dbContext.Roles.IgnoreQueryFilters()
            .FirstOrDefaultAsync(r => r.TenantId == tenantId && r.NormalizedName == normalizedStudentRole, cancellationToken)
            ?? await dbContext.Roles.IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.TenantId == null && r.NormalizedName == normalizedStudentRole, cancellationToken);

        var existingUser = await dbContext.Users.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => !u.IsDeleted && u.NormalizedEmail == normalizedEmail.ToUpperInvariant(), cancellationToken);

        string? activationUrl = null;
        var expiryHours = Math.Max(1, securityOptions.Value.InvitationExpiryHours);
        var clientBaseUrl = string.IsNullOrWhiteSpace(securityOptions.Value.ClientAppBaseUrl)
            ? "http://localhost:4200"
            : securityOptions.Value.ClientAppBaseUrl.Trim().TrimEnd('/');

        if (existingUser is null && studentRole is not null)
        {
            var priorInvitations = await dbContext.UserInvitations
                .Where(i => i.Email == normalizedEmail && i.AcceptedAtUtc == null && i.RevokedAtUtc == null && i.ExpiresAtUtc > now)
                .ToListAsync(cancellationToken);
            foreach (var prior in priorInvitations)
            {
                prior.Revoke(now);
            }

            var rawToken = IdentityHelpers.GenerateSecureToken();
            var inviterId = Guid.TryParse(currentUserService.UserId, out var parsedActorId) ? parsedActorId : Guid.Empty;
            var invitation = UserInvitation.Create(
                tenantId,
                normalizedEmail,
                app.FirstName,
                app.LastName,
                studentRole.Id,
                IdentityHelpers.HashToken(rawToken),
                now.AddHours(expiryHours),
                inviterId,
                now);

            dbContext.UserInvitations.Add(invitation);
            await dbContext.SaveChangesAsync(cancellationToken);

            activationUrl = $"{clientBaseUrl}/auth/accept-invitation?token={Uri.EscapeDataString(rawToken)}&firstName={Uri.EscapeDataString(app.FirstName)}&lastName={Uri.EscapeDataString(app.LastName)}";
        }
        else if (existingUser is not null && existingUser.TenantId == tenantId)
        {
            var identityChanges = false;
            if (sisStudent is not null && sisStudent.UserId is null)
            {
                sisStudent.LinkUser(existingUser.Id);
                identityChanges = true;
            }

            if (studentRole is not null)
            {
                var hasStudentRole = await dbContext.UserRoles
                    .AnyAsync(ur => ur.UserId == existingUser.Id && ur.RoleId == studentRole.Id, cancellationToken);
                if (!hasStudentRole)
                {
                    dbContext.UserRoles.Add(new IdentityUserRole<Guid>
                    {
                        UserId = existingUser.Id,
                        RoleId = studentRole.Id
                    });
                    identityChanges = true;
                }
            }

            if (identityChanges)
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        var detail = await AdmissionMappingHelpers.BuildApplicationDetailAsync(dbContext, app.Id, tenantId, cancellationToken);
        var enrolledRecord = detail.EnrolledRecord!;

        try
        {
            var collegeInfo = await dbContext.Colleges.IgnoreQueryFilters()
                .Where(c => (c.TenantId == tenantId || c.Id == tenantId) && !c.IsDeleted)
                .Select(c => new { c.Name, c.SupportEmail, c.PrimaryEmail })
                .FirstOrDefaultAsync(cancellationToken);

            var latestOffer = await dbContext.AdmissionOfferLetters.AsNoTracking()
                .Where(o => o.TenantId == tenantId && o.ApplicationId == app.Id && o.Status != OfferLetterStatus.Revoked)
                .OrderByDescending(o => o.IssuedAtUtc)
                .Select(o => new { o.OfferNumber, o.TuitionFeeSummary })
                .FirstOrDefaultAsync(cancellationToken);

            var feeReceipt = await dbContext.AdmissionPayments.AsNoTracking()
                .Where(p => p.TenantId == tenantId && p.ApplicationId == app.Id && p.Purpose == PaymentPurpose.AdmissionFee && p.Status == AdmissionPaymentStatus.Paid)
                .OrderByDescending(p => p.PaidAtUtc)
                .Select(p => p.ReceiptNumber)
                .FirstOrDefaultAsync(cancellationToken);

            var (subject, htmlBody, plainBody) = AdmissionEmailBuilder.BuildEnrollmentWelcomeEmail(
                collegeInfo?.Name ?? detail.CollegeName,
                collegeInfo?.SupportEmail ?? collegeInfo?.PrimaryEmail,
                enrolledRecord.FullName,
                enrolledRecord.StudentIdNumber,
                app.ApplicationNumber,
                latestOffer?.OfferNumber,
                enrolledRecord.AcademicYearName,
                enrolledRecord.CourseName,
                enrolledRecord.BranchName,
                enrolledRecord.SectionName,
                enrolledRecord.Category.ToString(),
                enrolledRecord.AdmissionDate,
                feeReceipt,
                latestOffer?.TuitionFeeSummary,
                normalizedEmail,
                clientBaseUrl,
                activationUrl,
                expiryHours);

            await emailSender.SendEmailAsync(normalizedEmail, subject, htmlBody, plainBody, cancellationToken);
            await auditLogger.LogAsync(
                "ENROLLMENT_WELCOME_EMAIL_SENT",
                nameof(EnrolledStudentRecord),
                enrolled.Id.ToString(),
                new { Email = normalizedEmail, studentIdNumber, InvitedAccount = activationUrl is not null },
                tenantId,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to send enrollment welcome email for Student ID {StudentIdNumber} to {Email}.", studentIdNumber, normalizedEmail);
        }

        return enrolledRecord;
    }

    public async Task<AdmissionReportDto> GetReportAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default)
    {
        var tenantId = await resolver.ResolveTargetTenantIdAsync(collegeId, true, cancellationToken);
        using var _ = resolver.BeginScopeIfPlatform(tenantId);

        var college = await dbContext.Colleges.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == tenantId && !c.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("College", tenantId);

        var appsQuery = dbContext.AdmissionApplications.AsNoTracking().Where(a => a.TenantId == tenantId);
        var quotasQuery = dbContext.AdmissionQuotaRules.AsNoTracking().Where(q => q.TenantId == tenantId && q.IsActive);
        var seatsQuery = dbContext.SeatAllocations.AsNoTracking().Where(s => s.TenantId == tenantId && s.Status != SeatAllocationStatus.Revoked);

        if (admissionCycleId.HasValue)
        {
            appsQuery = appsQuery.Where(a => a.AdmissionCycleId == admissionCycleId.Value);
            quotasQuery = quotasQuery.Where(q => q.AdmissionCycleId == admissionCycleId.Value);
            seatsQuery = seatsQuery.Where(s => s.AdmissionCycleId == admissionCycleId.Value);
        }

        var apps = await appsQuery.Select(a => new
        {
            a.Id, a.PreferredCourseId, a.Category, a.CurrentStage, a.IsEligible
        }).ToListAsync(cancellationToken);

        var appIds = apps.Select(a => a.Id).ToHashSet();
        var payments = await dbContext.AdmissionPayments.AsNoTracking()
            .Where(p => p.TenantId == tenantId && p.Status == AdmissionPaymentStatus.Paid)
            .Select(p => new { p.ApplicationId, p.Purpose, p.Amount })
            .ToListAsync(cancellationToken);

        var filteredPayments = admissionCycleId.HasValue
            ? payments.Where(p => appIds.Contains(p.ApplicationId)).ToList()
            : payments;

        var quotas = await quotasQuery.ToListAsync(cancellationToken);
        var seats = await seatsQuery.ToListAsync(cancellationToken);
        var courses = await dbContext.Courses.AsNoTracking().Where(c => c.TenantId == tenantId).ToListAsync(cancellationToken);

        var funnel = new[]
        {
            AdmissionStage.Submitted,
            AdmissionStage.Verification,
            AdmissionStage.EligibilityReview,
            AdmissionStage.MeritSelection,
            AdmissionStage.CounselingScheduled,
            AdmissionStage.SeatAllocated,
            AdmissionStage.Approved,
            AdmissionStage.OfferIssued,
            AdmissionStage.FeePaid,
            AdmissionStage.Enrolled,
            AdmissionStage.Waitlisted,
            AdmissionStage.Rejected
        }.Select(st => new AdmissionStageCountDto(st, st.ToString(), apps.Count(a => a.CurrentStage == st))).ToArray();

        var courseBreakdown = courses.Select(c => new CourseAdmissionSummaryDto(
            c.Id,
            c.Code,
            c.Name,
            apps.Count(a => a.PreferredCourseId == c.Id),
            quotas.Where(q => q.CourseId == c.Id).Sum(q => q.TotalSeats),
            seats.Count(s => s.CourseId == c.Id && (s.Status == SeatAllocationStatus.Allocated || s.Status == SeatAllocationStatus.Promoted || s.Status == SeatAllocationStatus.Confirmed)),
            seats.Count(s => s.CourseId == c.Id && s.Status == SeatAllocationStatus.Waitlisted),
            apps.Count(a => a.PreferredCourseId == c.Id && a.CurrentStage == AdmissionStage.Enrolled))).ToArray();

        var categoryDist = Enum.GetValues<ReservationCategory>()
            .Select(cat => new CategoryCountDto(cat, apps.Count(a => a.Category == cat)))
            .Where(x => x.Count > 0)
            .ToArray();

        return new AdmissionReportDto(
            college.Id,
            college.Name,
            admissionCycleId,
            apps.Count,
            apps.Count(a => a.IsEligible == true),
            seats.Count(s => s.Status == SeatAllocationStatus.Allocated || s.Status == SeatAllocationStatus.Promoted || s.Status == SeatAllocationStatus.Confirmed),
            seats.Count(s => s.Status == SeatAllocationStatus.Waitlisted),
            apps.Count(a => a.CurrentStage is AdmissionStage.Approved or AdmissionStage.OfferIssued or AdmissionStage.FeePaid or AdmissionStage.Enrolled),
            apps.Count(a => a.CurrentStage == AdmissionStage.Enrolled),
            apps.Count(a => a.CurrentStage == AdmissionStage.Rejected),
            filteredPayments.Where(p => p.Purpose == PaymentPurpose.ApplicationFee).Sum(p => p.Amount),
            filteredPayments.Where(p => p.Purpose != PaymentPurpose.ApplicationFee).Sum(p => p.Amount),
            funnel,
            courseBreakdown,
            categoryDist);
    }

    public async Task<ExcelExportFileDto> ExportReportAsync(Guid? collegeId, Guid? admissionCycleId, CancellationToken cancellationToken = default)
    {
        var report = await GetReportAsync(collegeId, admissionCycleId, cancellationToken);
        var headers = new[] { "Course Code", "Course Name", "Total Applicants", "Quota Seats", "Allocated Seats", "Waitlisted", "Enrolled" };
        var rows = report.CourseBreakdown.Select(c => (IReadOnlyList<object?>)
        [
            c.CourseCode, c.CourseName, c.TotalApplicants, c.TotalSeats, c.AllocatedSeats, c.WaitlistedCount, c.EnrolledCount
        ]).ToList();

        await auditLogger.LogAsync("ADMISSION_REPORT_EXPORTED", nameof(AdmissionReportDto), report.CollegeId.ToString(), new { report.TotalApplications, report.EnrolledCount }, report.CollegeId, cancellationToken: cancellationToken);
        return XlsxWorkbookBuilder.Build("admission-report.xlsx", "Course Summary", headers, rows);
    }

    private static bool TryConsumeSeat(
        Dictionary<(Guid, Guid?, ReservationCategory), int> remaining,
        Guid courseId,
        Guid? branchId,
        ReservationCategory category)
    {
        var exactKey = (courseId, branchId, category);
        if (remaining.TryGetValue(exactKey, out var exactSeats) && exactSeats > 0)
        {
            remaining[exactKey] = exactSeats - 1;
            return true;
        }

        if (branchId.HasValue)
        {
            var courseWideKey = (courseId, (Guid?)null, category);
            if (remaining.TryGetValue(courseWideKey, out var courseSeats) && courseSeats > 0)
            {
                remaining[courseWideKey] = courseSeats - 1;
                return true;
            }
        }

        return false;
    }

    private static string ReplacePlaceholders(
        string text,
        AdmissionApplication app,
        string collegeName,
        string courseName,
        string offerNumber,
        DateTimeOffset validUntil,
        string feeSummary) => text
            .Replace("{{ApplicantName}}", $"{app.FirstName} {app.LastName}", StringComparison.OrdinalIgnoreCase)
            .Replace("{{StudentName}}", $"{app.FirstName} {app.LastName}", StringComparison.OrdinalIgnoreCase)
            .Replace("{{ApplicationNumber}}", app.ApplicationNumber, StringComparison.OrdinalIgnoreCase)
            .Replace("{{CollegeName}}", collegeName, StringComparison.OrdinalIgnoreCase)
            .Replace("{{CourseName}}", courseName, StringComparison.OrdinalIgnoreCase)
            .Replace("{{OfferNumber}}", offerNumber, StringComparison.OrdinalIgnoreCase)
            .Replace("{{ValidUntil}}", validUntil.ToString("yyyy-MM-dd"), StringComparison.OrdinalIgnoreCase)
            .Replace("{{FeeSummary}}", feeSummary, StringComparison.OrdinalIgnoreCase);
}
