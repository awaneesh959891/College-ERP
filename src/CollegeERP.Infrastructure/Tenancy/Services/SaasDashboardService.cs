using CollegeERP.Application.Abstractions;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Tenancy.Services;

public sealed class SaasDashboardService(
    CollegeErpDbContext dbContext,
    ICollegeManagementService collegeManagementService,
    IDateTimeProvider dateTimeProvider) : ISaasDashboardService
{
    public async Task<SaasDashboardDto> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var now = dateTimeProvider.UtcNow;

        var colleges = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => !c.IsDeleted)
            .Select(c => new { c.Id, c.Status, c.CreatedAtUtc })
            .ToListAsync(cancellationToken);

        var totalColleges = colleges.Count;
        var activeColleges = colleges.Count(c => c.Status == CollegeStatus.Active);
        var onboardingColleges = colleges.Count(c => c.Status == CollegeStatus.Onboarding);
        var pendingApprovals = colleges.Count(c => c.Status == CollegeStatus.PendingApproval);
        var suspendedColleges = colleges.Count(c => c.Status is CollegeStatus.Suspended or CollegeStatus.Inactive);

        var totalCampuses = await dbContext.Campuses
            .IgnoreQueryFilters()
            .CountAsync(c => !c.IsDeleted && c.IsActive, cancellationToken);

        var totalTenantUsers = await dbContext.Users
            .IgnoreQueryFilters()
            .CountAsync(u => !u.IsDeleted && u.IsActive && u.TenantId.HasValue, cancellationToken);

        var subscriptions = await (
            from s in dbContext.CollegeSubscriptions.IgnoreQueryFilters().AsNoTracking()
            join p in dbContext.SubscriptionPlans.AsNoTracking() on s.SubscriptionPlanId equals p.Id
            where !s.IsDeleted
            select new
            {
                s.CollegeId,
                s.Status,
                s.BillingCycle,
                s.UnitPriceSnapshot,
                PlanCode = p.Code,
                PlanName = p.Name,
                p.SortOrder
            }
        ).ToListAsync(cancellationToken);

        var trialSubs = subscriptions.Count(s => s.Status == SubscriptionStatus.Trial);
        var activeSubs = subscriptions.Count(s => s.Status == SubscriptionStatus.Active);

        static decimal ToMonthlyRevenue(SubscriptionStatus status, BillingCycle cycle, decimal unitPrice)
        {
            if (status != SubscriptionStatus.Active)
            {
                return 0m;
            }

            return cycle switch
            {
                BillingCycle.Annual => Math.Round(unitPrice / 12m, 2),
                BillingCycle.Quarterly => Math.Round(unitPrice / 3m, 2),
                _ => unitPrice
            };
        }

        var totalMrr = subscriptions.Sum(s => ToMonthlyRevenue(s.Status, s.BillingCycle, s.UnitPriceSnapshot));

        var statusBreakdown = new List<ChartSliceDto>
        {
            new("Active", activeColleges, "var(--status-success-text)"),
            new("Onboarding", onboardingColleges, "var(--text-brand)"),
            new("Pending Approval", pendingApprovals, "var(--status-warning-text)"),
            new("Suspended / Inactive", suspendedColleges, "var(--status-danger-text)")
        };

        var planBreakdown = subscriptions
            .GroupBy(s => new { s.PlanCode, s.PlanName, s.SortOrder })
            .OrderBy(g => g.Key.SortOrder)
            .Select(g => new PlanBreakdownDto(
                g.Key.PlanCode,
                g.Key.PlanName,
                g.Select(x => x.CollegeId).Distinct().Count(),
                g.Sum(x => ToMonthlyRevenue(x.Status, x.BillingCycle, x.UnitPriceSnapshot))))
            .ToList();

        var trend = new List<MonthlyTrendPointDto>();
        for (var i = 5; i >= 0; i--)
        {
            var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero).AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1);
            var count = colleges.Count(c => c.CreatedAtUtc >= monthStart && c.CreatedAtUtc < monthEnd);
            trend.Add(new MonthlyTrendPointDto(monthStart.ToString("MMM yyyy"), count));
        }

        var pendingQueue = await collegeManagementService.GetCollegesAsync(
            new CollegeFilterRequest
            {
                PageNumber = 1,
                PageSize = 5,
                Status = CollegeStatus.PendingApproval,
                SortBy = "createdatutc",
                SortDirection = "desc"
            },
            cancellationToken);

        var recentActivity = await dbContext.AuditLogs
            .AsNoTracking()
            .OrderByDescending(a => a.OccurredAtUtc)
            .Take(8)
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

        return new SaasDashboardDto(
            TotalColleges: totalColleges,
            ActiveColleges: activeColleges,
            OnboardingColleges: onboardingColleges,
            PendingApprovals: pendingApprovals,
            SuspendedColleges: suspendedColleges,
            TotalCampuses: totalCampuses,
            TotalUsersAcrossTenants: totalTenantUsers,
            TrialSubscriptions: trialSubs,
            ActiveSubscriptions: activeSubs,
            EstimatedMonthlyRecurringRevenue: totalMrr,
            StatusBreakdown: statusBreakdown,
            PlanBreakdown: planBreakdown,
            OnboardingTrend: trend,
            PendingApprovalQueue: pendingQueue.Items.ToList(),
            RecentActivity: recentActivity);
    }
}
