using CollegeERP.Application.System.Dtos;
using CollegeERP.Domain.Tenancy;

namespace CollegeERP.Application.Tenancy.Dtos;

public sealed record SubscriptionPlanDto(
    Guid Id,
    string Code,
    string Name,
    string Description,
    decimal MonthlyPrice,
    decimal AnnualPrice,
    string CurrencyCode,
    int TrialDays,
    bool IsPublic,
    bool IsActive,
    int SortOrder,
    int MaxCampuses,
    int MaxUsers,
    int MaxStudents,
    int MaxFaculty,
    int MaxStorageMb,
    IReadOnlyList<string> Features,
    int ActiveCollegeCount);

public sealed record CreateSubscriptionPlanRequest(
    string Code,
    string Name,
    string Description,
    decimal MonthlyPrice,
    decimal AnnualPrice,
    string CurrencyCode,
    int TrialDays,
    bool IsPublic,
    bool IsActive,
    int SortOrder,
    int MaxCampuses,
    int MaxUsers,
    int MaxStudents,
    int MaxFaculty,
    int MaxStorageMb,
    IReadOnlyList<string> Features);

public sealed record UpdateSubscriptionPlanRequest(
    string Name,
    string Description,
    decimal MonthlyPrice,
    decimal AnnualPrice,
    string CurrencyCode,
    int TrialDays,
    bool IsPublic,
    bool IsActive,
    int SortOrder,
    int MaxCampuses,
    int MaxUsers,
    int MaxStudents,
    int MaxFaculty,
    int MaxStorageMb,
    IReadOnlyList<string> Features);

public sealed record SaasFeatureDefinitionDto(
    string Key,
    string Name,
    string Category,
    string Description,
    string MinimumTier);

public sealed record CollegeSubscriptionDto(
    Guid Id,
    Guid CollegeId,
    Guid SubscriptionPlanId,
    string PlanCode,
    string PlanName,
    SubscriptionStatus Status,
    BillingCycle BillingCycle,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset CurrentPeriodStartUtc,
    DateTimeOffset CurrentPeriodEndUtc,
    DateTimeOffset? TrialEndsAtUtc,
    DateTimeOffset? CancelledAtUtc,
    bool AutoRenew,
    decimal UnitPriceSnapshot,
    string CurrencyCode,
    int? CustomMaxCampuses,
    int? CustomMaxUsers,
    int? CustomMaxStudents,
    int? CustomMaxFaculty,
    int? CustomMaxStorageMb,
    string? Notes);

public sealed record AssignSubscriptionRequest(
    Guid SubscriptionPlanId,
    BillingCycle BillingCycle,
    bool AutoRenew = true,
    int? CustomMaxCampuses = null,
    int? CustomMaxUsers = null,
    int? CustomMaxStudents = null,
    int? CustomMaxFaculty = null,
    int? CustomMaxStorageMb = null,
    string? Notes = null);

public sealed record SubscriptionLifecycleRequest(
    string Action, // Activate | Renew | MarkPastDue | Suspend | Cancel | ExtendTrial
    int? ExtraTrialDays = null,
    string? Notes = null);

public sealed record CollegeFeatureOverrideDto(
    Guid Id,
    string FeatureKey,
    bool IsEnabled,
    string? Reason,
    DateTimeOffset? ExpiresAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record FeatureOverrideItemRequest(
    string FeatureKey,
    bool IsEnabled,
    string? Reason = null,
    DateTimeOffset? ExpiresAtUtc = null);

public sealed record SetFeatureOverridesRequest(
    IReadOnlyList<FeatureOverrideItemRequest> Overrides);

public sealed record ChartSliceDto(
    string Label,
    int Count,
    string ColorToken);

public sealed record PlanBreakdownDto(
    string PlanCode,
    string PlanName,
    int CollegeCount,
    decimal EstimatedMonthlyRevenue);

public sealed record MonthlyTrendPointDto(
    string MonthLabel,
    int NewColleges);

public sealed record SaasDashboardDto(
    int TotalColleges,
    int ActiveColleges,
    int OnboardingColleges,
    int PendingApprovals,
    int SuspendedColleges,
    int TotalCampuses,
    int TotalUsersAcrossTenants,
    int TrialSubscriptions,
    int ActiveSubscriptions,
    decimal EstimatedMonthlyRecurringRevenue,
    IReadOnlyList<ChartSliceDto> StatusBreakdown,
    IReadOnlyList<PlanBreakdownDto> PlanBreakdown,
    IReadOnlyList<MonthlyTrendPointDto> OnboardingTrend,
    IReadOnlyList<CollegeListItemDto> PendingApprovalQueue,
    IReadOnlyList<AuditLogDto> RecentActivity);

public sealed record TenantEntitlementsDto(
    Guid? CollegeId,
    string? PlanCode,
    string? PlanName,
    string? SubscriptionStatus,
    bool IsPlatformScope,
    IReadOnlyDictionary<string, bool> EffectiveFeatures);
