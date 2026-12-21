using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Tenancy.Services;

public sealed class TenantUsageLimitService(
    CollegeErpDbContext dbContext,
    ITenantAccessGuard tenantAccessGuard,
    ITenantFileStorageService fileStorageService) : ITenantUsageLimitService
{
    public async Task<CollegeUsageDto> GetUsageSummaryAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(tenantId);

        var subscription = await dbContext.CollegeSubscriptions
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(s => !s.IsDeleted && s.CollegeId == tenantId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        SubscriptionPlan? plan = null;
        if (subscription is not null)
        {
            plan = await dbContext.SubscriptionPlans
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == subscription.SubscriptionPlanId, cancellationToken);
        }

        var maxCampuses = subscription?.CustomMaxCampuses ?? plan?.MaxCampuses ?? 1;
        var maxUsers = subscription?.CustomMaxUsers ?? plan?.MaxUsers ?? 50;
        var maxStudents = subscription?.CustomMaxStudents ?? plan?.MaxStudents ?? 1000;
        var maxFaculty = subscription?.CustomMaxFaculty ?? plan?.MaxFaculty ?? 100;
        var maxStorageMb = subscription?.CustomMaxStorageMb ?? plan?.MaxStorageMb ?? 2048;

        var campusesUsed = await dbContext.Campuses
            .IgnoreQueryFilters()
            .CountAsync(c => !c.IsDeleted && c.TenantId == tenantId && c.IsActive, cancellationToken);

        var usersUsed = await dbContext.Users
            .IgnoreQueryFilters()
            .CountAsync(u => !u.IsDeleted && u.TenantId == tenantId && u.IsActive, cancellationToken);

        var storageBytes = await fileStorageService.GetTenantStorageUsageBytesAsync(tenantId, cancellationToken);
        var storageMb = Math.Round((decimal)storageBytes / (1024m * 1024m), 2);

        return new CollegeUsageDto(
            CollegeId: tenantId,
            CampusesUsed: campusesUsed,
            MaxCampuses: maxCampuses,
            UsersUsed: usersUsed,
            MaxUsers: maxUsers,
            MaxStudents: maxStudents,
            MaxFaculty: maxFaculty,
            StorageUsedMb: storageMb,
            MaxStorageMb: maxStorageMb);
    }

    public async Task EnsureWithinLimitAsync(
        Guid tenantId,
        UsageResourceType resource,
        long additionalCount = 1,
        CancellationToken cancellationToken = default)
    {
        var summary = await GetUsageSummaryAsync(tenantId, cancellationToken);

        switch (resource)
        {
            case UsageResourceType.Campuses when summary.CampusesUsed + additionalCount > summary.MaxCampuses:
                throw new ForbiddenAccessException(
                    $"Campus limit reached ({summary.CampusesUsed}/{summary.MaxCampuses}). Upgrade the college subscription plan or increase custom limits.");

            case UsageResourceType.Users when summary.UsersUsed + additionalCount > summary.MaxUsers:
                throw new ForbiddenAccessException(
                    $"Active user limit reached ({summary.UsersUsed}/{summary.MaxUsers}). Upgrade the college subscription plan or increase custom limits.");

            case UsageResourceType.Students:
                var studentsUsed = await dbContext.Students
                    .IgnoreQueryFilters()
                    .CountAsync(
                        s => !s.IsDeleted && s.TenantId == tenantId &&
                             (s.Status == CollegeERP.Domain.Students.StudentStatus.Active ||
                              s.Status == CollegeERP.Domain.Students.StudentStatus.OnLeave ||
                              s.Status == CollegeERP.Domain.Students.StudentStatus.Suspended),
                        cancellationToken);
                if (studentsUsed + additionalCount > summary.MaxStudents)
                {
                    throw new ForbiddenAccessException(
                        $"Active student limit reached ({studentsUsed}/{summary.MaxStudents}). Upgrade the college subscription plan or increase custom limits.");
                }
                break;

            case UsageResourceType.Faculty:
                var facultyUsed = await dbContext.FacultyMembers
                    .IgnoreQueryFilters()
                    .CountAsync(
                        f => !f.IsDeleted && f.TenantId == tenantId &&
                             (f.Status == CollegeERP.Domain.Faculty.FacultyStatus.Active ||
                              f.Status == CollegeERP.Domain.Faculty.FacultyStatus.Onboarding ||
                              f.Status == CollegeERP.Domain.Faculty.FacultyStatus.OnLeave ||
                              f.Status == CollegeERP.Domain.Faculty.FacultyStatus.Sabbatical),
                        cancellationToken);
                if (facultyUsed + additionalCount > summary.MaxFaculty)
                {
                    throw new ForbiddenAccessException(
                        $"Active faculty limit reached ({facultyUsed}/{summary.MaxFaculty}). Upgrade the college subscription plan or increase custom limits.");
                }
                break;

            case UsageResourceType.StorageMb when summary.StorageUsedMb + additionalCount > summary.MaxStorageMb:
                throw new ForbiddenAccessException(
                    $"Storage quota exceeded ({summary.StorageUsedMb:0.##}/{summary.MaxStorageMb} MB).");
        }
    }
}
