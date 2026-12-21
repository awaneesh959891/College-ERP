using System.Net;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Identity;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Administration.Services;
using CollegeERP.Infrastructure.Identity.Configuration;
using CollegeERP.Infrastructure.Identity.Entities;
using CollegeERP.Infrastructure.Identity.Services;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CollegeERP.Infrastructure.Tenancy.Services;

public sealed class CollegeManagementService(
    CollegeErpDbContext dbContext,
    ITenantExecutionScope tenantExecutionScope,
    ITenantAccessGuard tenantAccessGuard,
    ICurrentTenantService currentTenantService,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ITenantFileStorageService fileStorageService,
    ITenantCacheService cacheService,
    ITenantFeatureService featureService,
    ITenantUsageLimitService usageLimitService,
    IEmailSenderService emailSender,
    ISecurityAuditLogger auditLogger,
    UserManager<ApplicationUser> userManager,
    IOptions<SecurityOptions> securityOptions,
    AdminTenantResolver adminTenantResolver) : ICollegeManagementService
{
    private static readonly HashSet<string> AllowedLogoContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/png",
        "image/jpeg",
        "image/jpg",
        "image/webp",
        "image/svg+xml"
    };

    public async Task<CollegeDetailDto> RegisterCollegeAsync(
        RegisterCollegeRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var slug = request.Slug.Trim().ToLowerInvariant();
        await EnsureUniqueCodeAndSlugAsync(code, slug, cancellationToken);

        SubscriptionPlan? plan = null;
        if (request.SubscriptionPlanId.HasValue)
        {
            plan = await dbContext.SubscriptionPlans
                .FirstOrDefaultAsync(p => p.Id == request.SubscriptionPlanId.Value && p.IsActive, cancellationToken)
                ?? throw new NotFoundException("SubscriptionPlan", request.SubscriptionPlanId.Value);
        }
        else
        {
            plan = await dbContext.SubscriptionPlans
                .Where(p => p.IsActive && p.IsPublic)
                .OrderBy(p => p.SortOrder)
                .FirstOrDefaultAsync(cancellationToken)
                ?? throw new NotFoundException("SubscriptionPlan", "DefaultPublicPlan");
        }

        var now = dateTimeProvider.UtcNow;
        var collegeId = Guid.NewGuid();

        using (tenantExecutionScope.BeginTenantScope(collegeId, slug))
        {
            var college = College.Register(
                collegeId,
                code,
                slug,
                request.Name,
                request.ShortName,
                request.PrimaryContactName,
                request.PrimaryEmail,
                request.PhoneNumber,
                request.City,
                request.State,
                request.Country,
                startAsOnboarding: false);

            var mainCampus = Campus.Create(
                collegeId,
                "MAIN",
                $"{college.ShortName ?? college.Name} Main Campus",
                null,
                request.City,
                request.State,
                request.Country,
                null,
                request.PhoneNumber,
                request.PrimaryEmail,
                studentCapacity: 1000,
                isMainCampus: true);

            var subscription = CollegeSubscription.Create(
                collegeId,
                plan,
                request.BillingCycle,
                startTrial: true,
                autoRenew: true,
                now: now,
                notes: "Self-service college registration");

            dbContext.Colleges.Add(college);
            dbContext.Campuses.Add(mainCampus);
            dbContext.CollegeSubscriptions.Add(subscription);
            await dbContext.SaveChangesAsync(cancellationToken);

            await auditLogger.LogAsync(
                "COLLEGE_REGISTERED",
                nameof(College),
                college.Id.ToString(),
                new { college.Code, college.Slug, college.Name, Plan = plan.Code },
                college.Id,
                request.PrimaryEmail.Trim().ToLowerInvariant(),
                cancellationToken);

            return await BuildCollegeDetailDtoAsync(college, cancellationToken);
        }
    }

    public async Task<CollegeDetailDto> CreateCollegeAsync(
        CreateCollegeRequest request,
        CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();
        var slug = request.Slug.Trim().ToLowerInvariant();
        await EnsureUniqueCodeAndSlugAsync(code, slug, cancellationToken);

        var plan = await dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(p => p.Id == request.SubscriptionPlanId && p.IsActive, cancellationToken)
            ?? throw new NotFoundException("SubscriptionPlan", request.SubscriptionPlanId);

        var now = dateTimeProvider.UtcNow;
        var collegeId = Guid.NewGuid();
        College college;

        using (tenantExecutionScope.BeginTenantScope(collegeId, slug))
        {
            college = College.Register(
                collegeId,
                code,
                slug,
                request.Name,
                request.ShortName,
                request.PrimaryContactName,
                request.PrimaryEmail,
                request.PhoneNumber,
                request.City,
                request.State,
                request.Country,
                startAsOnboarding: true);

            if (request.ActivateImmediately)
            {
                college.Approve(now, currentUserService.Email ?? currentUserService.UserId, activateImmediately: true);
            }

            var mainCampus = Campus.Create(
                collegeId,
                "MAIN",
                $"{college.ShortName ?? college.Name} Main Campus",
                null,
                request.City,
                request.State,
                request.Country,
                null,
                request.PhoneNumber,
                request.PrimaryEmail,
                studentCapacity: 1500,
                isMainCampus: true);

            var subscription = CollegeSubscription.Create(
                collegeId,
                plan,
                request.BillingCycle,
                request.StartTrial,
                autoRenew: true,
                now: now,
                notes: "Platform-onboarded college subscription");

            dbContext.Colleges.Add(college);
            dbContext.Campuses.Add(mainCampus);
            dbContext.CollegeSubscriptions.Add(subscription);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        if (!string.IsNullOrWhiteSpace(request.AssignOwnerEmail))
        {
            await AssignCollegeAdminAsync(
                college.Id,
                new AssignCollegeAdminRequest(
                    request.AssignOwnerEmail,
                    request.AssignOwnerFirstName ?? request.PrimaryContactName,
                    request.AssignOwnerLastName ?? "Owner",
                    AssignAsOwner: true),
                cancellationToken);
        }

        await auditLogger.LogAsync(
            "COLLEGE_CREATED",
            nameof(College),
            college.Id.ToString(),
            new { college.Code, college.Slug, college.Name, Plan = plan.Code, college.Status },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<PagedResponse<CollegeListItemDto>> GetCollegesAsync(
        CollegeFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        IQueryable<College> query = dbContext.Colleges.AsNoTracking();

        if (!currentTenantService.IsPlatformScope)
        {
            var tenantId = tenantAccessGuard.RequireCurrentTenantId();
            query = query.Where(c => c.TenantId == tenantId);
        }

        if (request.Status.HasValue)
        {
            query = query.Where(c => c.Status == request.Status.Value);
        }

        if (request.SubscriptionPlanId.HasValue)
        {
            var subscribedIds = dbContext.CollegeSubscriptions
                .IgnoreQueryFilters()
                .Where(s => !s.IsDeleted && s.SubscriptionPlanId == request.SubscriptionPlanId.Value)
                .Select(s => s.CollegeId);
            query = query.Where(c => subscribedIds.Contains(c.Id));
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(c =>
                c.Name.Contains(term) ||
                c.Code.Contains(term) ||
                c.Slug.Contains(term) ||
                c.PrimaryEmail.Contains(term) ||
                (c.City != null && c.City.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var descending = string.Equals(request.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() switch
        {
            "code" => descending ? query.OrderByDescending(c => c.Code) : query.OrderBy(c => c.Code),
            "status" => descending ? query.OrderByDescending(c => c.Status) : query.OrderBy(c => c.Status),
            "createdatutc" => descending ? query.OrderByDescending(c => c.CreatedAtUtc) : query.OrderBy(c => c.CreatedAtUtc),
            _ => descending ? query.OrderByDescending(c => c.Name) : query.OrderBy(c => c.Name)
        };

        var colleges = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var collegeIds = colleges.Select(c => c.Id).ToList();

        var subs = await (
            from s in dbContext.CollegeSubscriptions.IgnoreQueryFilters().AsNoTracking()
            join p in dbContext.SubscriptionPlans.AsNoTracking() on s.SubscriptionPlanId equals p.Id
            where !s.IsDeleted && collegeIds.Contains(s.CollegeId)
            orderby s.CreatedAtUtc descending
            select new { s.CollegeId, PlanName = p.Name, s.Status }
        ).ToListAsync(cancellationToken);

        var subLookup = subs
            .GroupBy(x => x.CollegeId)
            .ToDictionary(g => g.Key, g => g.First());

        var campusCounts = await dbContext.Campuses
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => !c.IsDeleted && collegeIds.Contains(c.TenantId))
            .GroupBy(c => c.TenantId)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);

        var userCounts = await dbContext.Users
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => !u.IsDeleted && u.IsActive && u.TenantId.HasValue && collegeIds.Contains(u.TenantId.Value))
            .GroupBy(u => u.TenantId!.Value)
            .Select(g => new { TenantId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.TenantId, x => x.Count, cancellationToken);

        var items = colleges.Select(c =>
        {
            subLookup.TryGetValue(c.Id, out var sub);
            return new CollegeListItemDto(
                Id: c.Id,
                Code: c.Code,
                Slug: c.Slug,
                Name: c.Name,
                ShortName: c.ShortName,
                PrimaryContactName: c.PrimaryContactName,
                PrimaryEmail: c.PrimaryEmail,
                City: c.City,
                Country: c.Country,
                Status: c.Status,
                OnboardingStep: c.OnboardingStep,
                PrimaryColor: c.PrimaryColor,
                HasLogo: !string.IsNullOrWhiteSpace(c.LogoStorageKey),
                SubscriptionPlanName: sub?.PlanName,
                SubscriptionStatus: sub?.Status,
                CampusCount: campusCounts.GetValueOrDefault(c.Id, 0),
                ActiveUserCount: userCounts.GetValueOrDefault(c.Id, 0),
                CreatedAtUtc: c.CreatedAtUtc);
        }).ToList();

        return new PagedResponse<CollegeListItemDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<CollegeDetailDto> GetCollegeByIdAsync(Guid collegeId, CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        var college = await FindCollegeAsync(collegeId, cancellationToken);
        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> GetCurrentCollegeAsync(CancellationToken cancellationToken = default)
    {
        var tenantId = currentTenantService.IsPlatformScope
            ? await adminTenantResolver.ResolveTargetTenantIdAsync(null, allowFirstActiveFallbackForPlatformRead: true, cancellationToken)
            : tenantAccessGuard.RequireCurrentTenantId();
        var college = await FindCollegeAsync(tenantId, cancellationToken);
        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> ApproveCollegeAsync(
        Guid collegeId,
        ApproveCollegeRequest request,
        CancellationToken cancellationToken = default)
    {
        var college = await FindCollegeAsync(collegeId, cancellationToken);
        var now = dateTimeProvider.UtcNow;
        var actor = currentUserService.Email ?? currentUserService.UserId ?? "system";

        college.Approve(now, actor, request.ActivateImmediately);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_APPROVED",
            nameof(College),
            college.Id.ToString(),
            new { college.Code, request.ActivateImmediately, college.Status },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> RejectCollegeAsync(
        Guid collegeId,
        RejectCollegeRequest request,
        CancellationToken cancellationToken = default)
    {
        var college = await FindCollegeAsync(collegeId, cancellationToken);
        var now = dateTimeProvider.UtcNow;

        college.Reject(now, request.Reason);
        await RevokeAllTenantSessionsAsync(college.Id, now, "College registration rejected", cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_REJECTED",
            nameof(College),
            college.Id.ToString(),
            new { college.Code, request.Reason },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> ActivateCollegeAsync(Guid collegeId, CancellationToken cancellationToken = default)
    {
        var college = await FindCollegeAsync(collegeId, cancellationToken);
        college.Activate();
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_ACTIVATED",
            nameof(College),
            college.Id.ToString(),
            new { college.Code },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> DeactivateCollegeAsync(Guid collegeId, CancellationToken cancellationToken = default)
    {
        var college = await FindCollegeAsync(collegeId, cancellationToken);
        var now = dateTimeProvider.UtcNow;

        college.Deactivate();
        await RevokeAllTenantSessionsAsync(college.Id, now, "College tenant deactivated", cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_DEACTIVATED",
            nameof(College),
            college.Id.ToString(),
            new { college.Code },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> SuspendCollegeAsync(
        Guid collegeId,
        SuspendCollegeRequest request,
        CancellationToken cancellationToken = default)
    {
        var college = await FindCollegeAsync(collegeId, cancellationToken);
        var now = dateTimeProvider.UtcNow;

        college.Suspend(now, request.Reason);
        await RevokeAllTenantSessionsAsync(college.Id, now, $"Tenant suspended: {request.Reason}", cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_SUSPENDED",
            nameof(College),
            college.Id.ToString(),
            new { college.Code, request.Reason },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> ResumeCollegeAsync(Guid collegeId, CancellationToken cancellationToken = default)
    {
        var college = await FindCollegeAsync(collegeId, cancellationToken);
        college.Resume();
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_RESUMED",
            nameof(College),
            college.Id.ToString(),
            new { college.Code },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> UpdateProfileAsync(
        Guid collegeId,
        UpdateCollegeProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        var college = await FindCollegeAsync(collegeId, cancellationToken);

        college.UpdateProfile(
            request.Name,
            request.ShortName,
            request.AffiliationNumber,
            request.AccreditationGrade,
            request.EstablishedYear,
            request.WebsiteUrl);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_PROFILE_UPDATED",
            nameof(College),
            college.Id.ToString(),
            new { college.Name, college.ShortName, college.AccreditationGrade },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> UpdateContactAsync(
        Guid collegeId,
        UpdateCollegeContactRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        var college = await FindCollegeAsync(collegeId, cancellationToken);

        college.UpdateContact(
            request.PrimaryContactName,
            request.PrimaryEmail,
            request.SupportEmail,
            request.PhoneNumber,
            request.AddressLine1,
            request.AddressLine2,
            request.City,
            request.State,
            request.Country,
            request.PostalCode);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_CONTACT_UPDATED",
            nameof(College),
            college.Id.ToString(),
            new { college.PrimaryEmail, college.City, college.Country },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> UpdateBrandingAsync(
        Guid collegeId,
        UpdateCollegeBrandingRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        await featureService.EnsureFeatureEnabledAsync(collegeId, SaasFeatures.CustomBranding, cancellationToken);

        if (!string.IsNullOrWhiteSpace(request.CustomDomain))
        {
            await featureService.EnsureFeatureEnabledAsync(collegeId, SaasFeatures.CustomDomain, cancellationToken);
        }

        var college = await FindCollegeAsync(collegeId, cancellationToken);
        college.UpdateBranding(
            request.PrimaryColor,
            request.SecondaryColor,
            request.AccentColor,
            request.ThemeMode,
            request.CustomDomain,
            request.CustomCssNotes);
        await dbContext.SaveChangesAsync(cancellationToken);

        await cacheService.RemoveAsync(collegeId, "branding", cancellationToken);
        await auditLogger.LogAsync(
            "COLLEGE_BRANDING_UPDATED",
            nameof(College),
            college.Id.ToString(),
            new { college.PrimaryColor, college.ThemeMode, college.CustomDomain },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> UploadLogoAsync(
        Guid collegeId,
        string fileName,
        string contentType,
        Stream content,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        await featureService.EnsureFeatureEnabledAsync(collegeId, SaasFeatures.CustomBranding, cancellationToken);

        if (!AllowedLogoContentTypes.Contains(contentType))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Logo must be a PNG, JPEG, WebP, or SVG image."]
            });
        }

        if (content.CanSeek && content.Length > 2 * 1024 * 1024)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["file"] = ["Logo file size must not exceed 2 MB."]
            });
        }

        await usageLimitService.EnsureWithinLimitAsync(collegeId, UsageResourceType.StorageMb, 1, cancellationToken);

        var college = await FindCollegeAsync(collegeId, cancellationToken);
        var previousKey = college.LogoStorageKey;

        var stored = await fileStorageService.SaveAsync(collegeId, "branding", fileName, contentType, content, cancellationToken);
        college.SetLogo(stored.StorageKey, stored.FileName, contentType);
        await dbContext.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(previousKey))
        {
            await fileStorageService.DeleteAsync(collegeId, previousKey, cancellationToken);
        }

        await auditLogger.LogAsync(
            "COLLEGE_LOGO_UPLOADED",
            nameof(College),
            college.Id.ToString(),
            new { stored.FileName, stored.SizeBytes },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<TenantFileStreamResult> GetLogoAsync(Guid collegeId, CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        var college = await FindCollegeAsync(collegeId, cancellationToken);

        if (string.IsNullOrWhiteSpace(college.LogoStorageKey))
        {
            throw new NotFoundException("CollegeLogo", collegeId);
        }

        var result = await fileStorageService.OpenReadAsync(collegeId, college.LogoStorageKey, cancellationToken);
        return result with
        {
            FileName = college.LogoFileName ?? result.FileName,
            ContentType = college.LogoContentType ?? result.ContentType
        };
    }

    public async Task<CollegeDetailDto> UpdateAcademicConfigAsync(
        Guid collegeId,
        UpdateAcademicConfigRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        var college = await FindCollegeAsync(collegeId, cancellationToken);

        college.UpdateAcademicConfiguration(
            request.AcademicYearStartMonth,
            request.CurrentAcademicYear,
            request.AcademicSystem,
            request.GradingScale,
            request.MinimumAttendancePercentage,
            request.TimeZone,
            request.CurrencyCode,
            request.Locale);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_ACADEMIC_CONFIG_UPDATED",
            nameof(College),
            college.Id.ToString(),
            new { college.CurrentAcademicYear, college.AcademicSystem, college.GradingScale },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<CollegeDetailDto> UpdateOnboardingStepAsync(
        Guid collegeId,
        UpdateOnboardingStepRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        var college = await FindCollegeAsync(collegeId, cancellationToken);

        if (request.MarkActive && college.Status == CollegeStatus.PendingApproval && !currentTenantService.IsPlatformScope)
        {
            throw new ForbiddenAccessException("A platform administrator must approve this college before activation.");
        }

        college.AdvanceOnboardingStep(request.Step, request.MarkActive);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_ONBOARDING_UPDATED",
            nameof(College),
            college.Id.ToString(),
            new { college.OnboardingStep, college.Status },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<IReadOnlyList<CampusDto>> GetCampusesAsync(Guid collegeId, CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        var campuses = await dbContext.Campuses
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => !c.IsDeleted && c.TenantId == collegeId)
            .OrderByDescending(c => c.IsMainCampus)
            .ThenBy(c => c.Name)
            .ToListAsync(cancellationToken);

        return campuses.Select(MapCampusDto).ToList();
    }

    public async Task<CampusDto> CreateCampusAsync(
        Guid collegeId,
        CreateCampusRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        _ = await FindCollegeAsync(collegeId, cancellationToken);

        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var duplicate = await dbContext.Campuses
            .IgnoreQueryFilters()
            .AnyAsync(c => !c.IsDeleted && c.TenantId == collegeId && c.Code == normalizedCode, cancellationToken);
        if (duplicate)
        {
            throw new ConflictException($"Campus code '{normalizedCode}' already exists in this college.");
        }

        var existingCount = await dbContext.Campuses
            .IgnoreQueryFilters()
            .CountAsync(c => !c.IsDeleted && c.TenantId == collegeId && c.IsActive, cancellationToken);

        if (existingCount >= 1)
        {
            await featureService.EnsureFeatureEnabledAsync(collegeId, SaasFeatures.MultiCampus, cancellationToken);
        }

        await usageLimitService.EnsureWithinLimitAsync(collegeId, UsageResourceType.Campuses, 1, cancellationToken);

        using var tenantScope = currentTenantService.IsPlatformScope
            ? tenantExecutionScope.BeginTenantScope(collegeId)
            : null;

        if (request.IsMainCampus)
        {
            var currentMains = await dbContext.Campuses
                .Where(c => c.TenantId == collegeId && c.IsMainCampus)
                .ToListAsync(cancellationToken);
            foreach (var m in currentMains)
            {
                m.SetMainCampus(false);
            }
        }

        var campus = Campus.Create(
            collegeId,
            normalizedCode,
            request.Name,
            request.AddressLine1,
            request.City,
            request.State,
            request.Country,
            request.PostalCode,
            request.PhoneNumber,
            request.Email,
            request.StudentCapacity,
            request.IsMainCampus);

        dbContext.Campuses.Add(campus);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "CAMPUS_CREATED",
            nameof(Campus),
            campus.Id.ToString(),
            new { campus.Code, campus.Name, campus.IsMainCampus },
            collegeId,
            cancellationToken: cancellationToken);

        return MapCampusDto(campus);
    }

    public async Task<CampusDto> UpdateCampusAsync(
        Guid collegeId,
        Guid campusId,
        UpdateCampusRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        using var tenantScope = currentTenantService.IsPlatformScope
            ? tenantExecutionScope.BeginTenantScope(collegeId)
            : null;

        var campus = await dbContext.Campuses
            .FirstOrDefaultAsync(c => c.Id == campusId && c.TenantId == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(Campus), campusId);

        if (request.IsMainCampus && !campus.IsMainCampus)
        {
            var currentMains = await dbContext.Campuses
                .Where(c => c.TenantId == collegeId && c.IsMainCampus && c.Id != campusId)
                .ToListAsync(cancellationToken);
            foreach (var m in currentMains)
            {
                m.SetMainCampus(false);
            }
        }

        campus.Update(
            request.Name,
            request.AddressLine1,
            request.City,
            request.State,
            request.Country,
            request.PostalCode,
            request.PhoneNumber,
            request.Email,
            request.StudentCapacity,
            request.IsMainCampus,
            request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "CAMPUS_UPDATED",
            nameof(Campus),
            campus.Id.ToString(),
            new { campus.Code, campus.Name, campus.IsActive },
            collegeId,
            cancellationToken: cancellationToken);

        return MapCampusDto(campus);
    }

    public async Task DeleteCampusAsync(Guid collegeId, Guid campusId, CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        using var tenantScope = currentTenantService.IsPlatformScope
            ? tenantExecutionScope.BeginTenantScope(collegeId)
            : null;

        var campus = await dbContext.Campuses
            .FirstOrDefaultAsync(c => c.Id == campusId && c.TenantId == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(Campus), campusId);

        if (campus.IsMainCampus)
        {
            throw new ConflictException("The main campus cannot be deleted. Designate another main campus first.");
        }

        campus.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email ?? currentUserService.UserId);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "CAMPUS_DELETED",
            nameof(Campus),
            campus.Id.ToString(),
            new { campus.Code, campus.Name },
            collegeId,
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<CollegeSettingDto>> GetSettingsAsync(
        Guid collegeId,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        var settings = await dbContext.CollegeSettings
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.TenantId == collegeId)
            .OrderBy(s => s.Category)
            .ThenBy(s => s.Key)
            .ToListAsync(cancellationToken);

        return settings.Select(s => new CollegeSettingDto(
            s.Id,
            s.Category,
            s.Key,
            s.IsSecret ? "••••••••" : s.Value,
            s.ValueType,
            s.Description,
            s.IsSecret,
            s.UpdatedAtUtc ?? s.CreatedAtUtc)).ToList();
    }

    public async Task<CollegeSettingDto> UpsertSettingAsync(
        Guid collegeId,
        UpsertCollegeSettingRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        _ = await FindCollegeAsync(collegeId, cancellationToken);

        using var tenantScope = currentTenantService.IsPlatformScope
            ? tenantExecutionScope.BeginTenantScope(collegeId)
            : null;

        var category = request.Category.Trim();
        var key = request.Key.Trim();

        var existing = await dbContext.CollegeSettings
            .FirstOrDefaultAsync(
                s => s.TenantId == collegeId && s.Category == category && s.Key == key,
                cancellationToken);

        if (existing is null)
        {
            existing = CollegeSetting.Create(
                collegeId,
                category,
                key,
                request.Value,
                request.ValueType,
                request.Description,
                request.IsSecret);
            dbContext.CollegeSettings.Add(existing);
        }
        else
        {
            existing.Update(request.Value, request.ValueType, request.Description, request.IsSecret);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveAsync(collegeId, $"settings:{category}", cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_SETTING_UPSERTED",
            nameof(CollegeSetting),
            existing.Id.ToString(),
            new { existing.Category, existing.Key, existing.IsSecret },
            collegeId,
            cancellationToken: cancellationToken);

        return new CollegeSettingDto(
            existing.Id,
            existing.Category,
            existing.Key,
            existing.IsSecret ? "••••••••" : existing.Value,
            existing.ValueType,
            existing.Description,
            existing.IsSecret,
            existing.UpdatedAtUtc ?? existing.CreatedAtUtc);
    }

    public async Task DeleteSettingAsync(Guid collegeId, Guid settingId, CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        using var tenantScope = currentTenantService.IsPlatformScope
            ? tenantExecutionScope.BeginTenantScope(collegeId)
            : null;

        var setting = await dbContext.CollegeSettings
            .FirstOrDefaultAsync(s => s.Id == settingId && s.TenantId == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(CollegeSetting), settingId);

        setting.SoftDelete(dateTimeProvider.UtcNow, currentUserService.Email ?? currentUserService.UserId);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_SETTING_DELETED",
            nameof(CollegeSetting),
            setting.Id.ToString(),
            new { setting.Category, setting.Key },
            collegeId,
            cancellationToken: cancellationToken);
    }

    public async Task<CollegeDetailDto> AssignCollegeAdminAsync(
        Guid collegeId,
        AssignCollegeAdminRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        var college = await FindCollegeAsync(collegeId, cancellationToken);
        var roleName = request.AssignAsOwner ? SystemRoles.CollegeOwner : SystemRoles.CollegeAdmin;

        var role = await dbContext.Roles
            .FirstOrDefaultAsync(r => r.NormalizedName == roleName.ToUpperInvariant() && r.TenantId == null, cancellationToken)
            ?? throw new NotFoundException("Role", roleName);

        var email = request.Email.Trim().ToLowerInvariant();
        var existingUser = await dbContext.Users
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.NormalizedEmail == email.ToUpperInvariant(), cancellationToken);

        if (existingUser is not null)
        {
            if (existingUser.TenantId != college.Id)
            {
                throw new ConflictException($"Email '{email}' belongs to another user or tenant and cannot be reassigned.");
            }

            if (!await userManager.IsInRoleAsync(existingUser, role.Name!))
            {
                await userManager.AddToRoleAsync(existingUser, role.Name!);
            }

            await auditLogger.LogAsync(
                "COLLEGE_ADMIN_ASSIGNED",
                nameof(College),
                college.Id.ToString(),
                new { Email = email, Role = role.Name, ExistingUser = true },
                college.Id,
                cancellationToken: cancellationToken);

            return await BuildCollegeDetailDtoAsync(college, cancellationToken);
        }

        await usageLimitService.EnsureWithinLimitAsync(collegeId, UsageResourceType.Users, 1, cancellationToken);

        using var _ = tenantExecutionScope.BeginTenantScope(college.Id, college.Slug);
        var now = dateTimeProvider.UtcNow;

        var priorPending = await dbContext.UserInvitations
            .Where(i => i.TenantId == college.Id && i.Email == email && i.AcceptedAtUtc == null && i.RevokedAtUtc == null && i.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);
        foreach (var p in priorPending)
        {
            p.Revoke(now);
        }

        var rawToken = IdentityHelpers.GenerateSecureToken();
        var inviterId = Guid.TryParse(currentUserService.UserId, out var parsed) ? parsed : Guid.Empty;
        var invitation = UserInvitation.Create(
            college.Id,
            email,
            request.FirstName,
            request.LastName,
            role.Id,
            IdentityHelpers.HashToken(rawToken),
            now.AddHours(Math.Max(24, securityOptions.Value.InvitationExpiryHours)),
            inviterId,
            now);

        dbContext.UserInvitations.Add(invitation);
        await dbContext.SaveChangesAsync(cancellationToken);

        var inviteUrl = $"{securityOptions.Value.ClientAppBaseUrl.TrimEnd('/')}/auth/accept-invitation?token={Uri.EscapeDataString(rawToken)}";
        await emailSender.SendEmailAsync(
            email,
            $"You have been designated {role.Name} for {college.Name}",
            $"<p>Hello {WebUtility.HtmlEncode(invitation.FirstName)},</p><p>You have been assigned as <strong>{WebUtility.HtmlEncode(role.Name!)}</strong> for <strong>{WebUtility.HtmlEncode(college.Name)}</strong>.</p><p><a href=\"{inviteUrl}\">Activate your administrator account</a></p>",
            $"Hello {invitation.FirstName}, accept your {role.Name} invitation for {college.Name}: {inviteUrl}",
            cancellationToken);

        await auditLogger.LogAsync(
            "COLLEGE_ADMIN_INVITED",
            nameof(College),
            college.Id.ToString(),
            new { Email = email, Role = role.Name, InvitationId = invitation.Id },
            college.Id,
            cancellationToken: cancellationToken);

        return await BuildCollegeDetailDtoAsync(college, cancellationToken);
    }

    public async Task<PagedResponse<AuditLogDto>> GetTenantAuditLogsAsync(
        Guid collegeId,
        PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        var query = dbContext.AuditLogs
            .AsNoTracking()
            .Where(a => a.TenantId == collegeId);

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(a =>
                a.Action.Contains(term) ||
                a.ActorId.Contains(term) ||
                a.EntityName.Contains(term) ||
                a.EntityId.Contains(term));
        }

        var total = await query.CountAsync(cancellationToken);
        var descending = !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);

        query = descending
            ? query.OrderByDescending(a => a.OccurredAtUtc)
            : query.OrderBy(a => a.OccurredAtUtc);

        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(a => new AuditLogDto(
                a.Id,
                a.TenantId,
                a.ActorId,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.CorrelationId,
                a.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResponse<AuditLogDto>(items, request.PageNumber, request.PageSize, total);
    }

    private async Task EnsureUniqueCodeAndSlugAsync(string code, string slug, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AnyAsync(c => !c.IsDeleted && (c.Code == code || c.Slug == slug), cancellationToken);
        if (exists)
        {
            throw new ConflictException($"A college with code '{code}' or slug '{slug}' already exists.");
        }
    }

    private async Task<College> FindCollegeAsync(Guid collegeId, CancellationToken cancellationToken)
    {
        return await dbContext.Colleges
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(College), collegeId);
    }

    private async Task RevokeAllTenantSessionsAsync(
        Guid collegeId,
        DateTimeOffset now,
        string reason,
        CancellationToken cancellationToken)
    {
        var activeSessions = await dbContext.UserSessions
            .IgnoreQueryFilters()
            .Where(s => s.TenantId == collegeId && s.RevokedAtUtc == null && s.ExpiresAtUtc > now)
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.Revoke(now, reason);
        }
    }

    private async Task<CollegeDetailDto> BuildCollegeDetailDtoAsync(College college, CancellationToken cancellationToken)
    {
        var subscription = await (
            from s in dbContext.CollegeSubscriptions.IgnoreQueryFilters().AsNoTracking()
            join p in dbContext.SubscriptionPlans.AsNoTracking() on s.SubscriptionPlanId equals p.Id
            where !s.IsDeleted && s.CollegeId == college.Id
            orderby s.CreatedAtUtc descending
            select new CollegeSubscriptionDto(
                s.Id,
                s.CollegeId,
                s.SubscriptionPlanId,
                p.Code,
                p.Name,
                s.Status,
                s.BillingCycle,
                s.StartsAtUtc,
                s.CurrentPeriodStartUtc,
                s.CurrentPeriodEndUtc,
                s.TrialEndsAtUtc,
                s.CancelledAtUtc,
                s.AutoRenew,
                s.UnitPriceSnapshot,
                s.CurrencyCode,
                s.CustomMaxCampuses,
                s.CustomMaxUsers,
                s.CustomMaxStudents,
                s.CustomMaxFaculty,
                s.CustomMaxStorageMb,
                s.Notes)
        ).FirstOrDefaultAsync(cancellationToken);

        var usage = await usageLimitService.GetUsageSummaryAsync(college.Id, cancellationToken);
        var campuses = await GetCampusesAsync(college.Id, cancellationToken);
        var features = await featureService.GetEffectiveFeaturesAsync(college.Id, cancellationToken);

        return new CollegeDetailDto(
            Id: college.Id,
            Code: college.Code,
            Slug: college.Slug,
            Name: college.Name,
            ShortName: college.ShortName,
            AffiliationNumber: college.AffiliationNumber,
            AccreditationGrade: college.AccreditationGrade,
            EstablishedYear: college.EstablishedYear,
            WebsiteUrl: college.WebsiteUrl,
            PrimaryContactName: college.PrimaryContactName,
            PrimaryEmail: college.PrimaryEmail,
            SupportEmail: college.SupportEmail,
            PhoneNumber: college.PhoneNumber,
            AddressLine1: college.AddressLine1,
            AddressLine2: college.AddressLine2,
            City: college.City,
            State: college.State,
            Country: college.Country,
            PostalCode: college.PostalCode,
            PrimaryColor: college.PrimaryColor,
            SecondaryColor: college.SecondaryColor,
            AccentColor: college.AccentColor,
            ThemeMode: college.ThemeMode,
            CustomDomain: college.CustomDomain,
            CustomCssNotes: college.CustomCssNotes,
            HasLogo: !string.IsNullOrWhiteSpace(college.LogoStorageKey),
            LogoFileName: college.LogoFileName,
            AcademicYearStartMonth: college.AcademicYearStartMonth,
            CurrentAcademicYear: college.CurrentAcademicYear,
            AcademicSystem: college.AcademicSystem,
            GradingScale: college.GradingScale,
            MinimumAttendancePercentage: college.MinimumAttendancePercentage,
            TimeZone: college.TimeZone,
            CurrencyCode: college.CurrencyCode,
            Locale: college.Locale,
            Status: college.Status,
            OnboardingStep: college.OnboardingStep,
            ApprovedAtUtc: college.ApprovedAtUtc,
            ApprovedBy: college.ApprovedBy,
            RejectedAtUtc: college.RejectedAtUtc,
            RejectionReason: college.RejectionReason,
            SuspendedAtUtc: college.SuspendedAtUtc,
            SuspensionReason: college.SuspensionReason,
            Subscription: subscription,
            Usage: usage,
            Campuses: campuses,
            EffectiveFeatures: features,
            CreatedAtUtc: college.CreatedAtUtc,
            UpdatedAtUtc: college.UpdatedAtUtc);
    }

    private static CampusDto MapCampusDto(CollegeERP.Domain.Tenancy.Campus c) => new(
        c.Id,
        c.CollegeId,
        c.Code,
        c.Name,
        c.AddressLine1,
        c.City,
        c.State,
        c.Country,
        c.PostalCode,
        c.PhoneNumber,
        c.Email,
        c.StudentCapacity,
        c.IsMainCampus,
        c.IsActive,
        c.CreatedAtUtc);
}
