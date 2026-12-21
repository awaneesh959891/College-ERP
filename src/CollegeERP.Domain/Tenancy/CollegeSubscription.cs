using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Tenancy;

public sealed class CollegeSubscription : AuditableEntity<Guid>, ITenantEntity
{
    private CollegeSubscription()
    {
    }

    public Guid TenantId { get; private set; }
    public Guid CollegeId { get; private set; }
    public Guid SubscriptionPlanId { get; private set; }
    public SubscriptionStatus Status { get; private set; }
    public BillingCycle BillingCycle { get; private set; }
    public DateTimeOffset StartsAtUtc { get; private set; }
    public DateTimeOffset CurrentPeriodStartUtc { get; private set; }
    public DateTimeOffset CurrentPeriodEndUtc { get; private set; }
    public DateTimeOffset? TrialEndsAtUtc { get; private set; }
    public DateTimeOffset? CancelledAtUtc { get; private set; }
    public bool AutoRenew { get; private set; } = true;
    public decimal UnitPriceSnapshot { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public string? Notes { get; private set; }

    // Optional tenant-specific limit overrides
    public int? CustomMaxCampuses { get; private set; }
    public int? CustomMaxUsers { get; private set; }
    public int? CustomMaxStudents { get; private set; }
    public int? CustomMaxFaculty { get; private set; }
    public int? CustomMaxStorageMb { get; private set; }

    public void SetTenantId(Guid tenantId)
    {
        TenantId = tenantId;
        CollegeId = tenantId;
    }

    public static CollegeSubscription Create(
        Guid tenantId,
        SubscriptionPlan plan,
        BillingCycle billingCycle,
        bool startTrial,
        bool autoRenew,
        DateTimeOffset now,
        string? notes = null)
    {
        var isTrial = startTrial && plan.TrialDays > 0;
        var periodEnd = isTrial
            ? now.AddDays(plan.TrialDays)
            : AddBillingPeriod(now, billingCycle);

        return new CollegeSubscription
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CollegeId = tenantId,
            SubscriptionPlanId = plan.Id,
            Status = isTrial ? SubscriptionStatus.Trial : SubscriptionStatus.Active,
            BillingCycle = billingCycle,
            StartsAtUtc = now,
            CurrentPeriodStartUtc = now,
            CurrentPeriodEndUtc = periodEnd,
            TrialEndsAtUtc = isTrial ? periodEnd : null,
            AutoRenew = autoRenew,
            UnitPriceSnapshot = ResolvePrice(plan, billingCycle),
            CurrencyCode = plan.CurrencyCode,
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
        };
    }

    public void ChangePlan(
        SubscriptionPlan plan,
        BillingCycle billingCycle,
        bool autoRenew,
        DateTimeOffset now,
        int? customMaxCampuses,
        int? customMaxUsers,
        int? customMaxStudents,
        int? customMaxFaculty,
        int? customMaxStorageMb,
        string? notes)
    {
        SubscriptionPlanId = plan.Id;
        BillingCycle = billingCycle;
        AutoRenew = autoRenew;
        UnitPriceSnapshot = ResolvePrice(plan, billingCycle);
        CurrencyCode = plan.CurrencyCode;
        CustomMaxCampuses = customMaxCampuses;
        CustomMaxUsers = customMaxUsers;
        CustomMaxStudents = customMaxStudents;
        CustomMaxFaculty = customMaxFaculty;
        CustomMaxStorageMb = customMaxStorageMb;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        if (Status is SubscriptionStatus.Cancelled or SubscriptionStatus.Expired)
        {
            Status = SubscriptionStatus.Active;
            CurrentPeriodStartUtc = now;
            CurrentPeriodEndUtc = AddBillingPeriod(now, billingCycle);
            CancelledAtUtc = null;
        }
    }

    public void Activate(DateTimeOffset now)
    {
        Status = SubscriptionStatus.Active;
        TrialEndsAtUtc = null;
        CancelledAtUtc = null;
        CurrentPeriodStartUtc = now;
        CurrentPeriodEndUtc = AddBillingPeriod(now, BillingCycle);
    }

    public void Renew(DateTimeOffset now)
    {
        var anchor = CurrentPeriodEndUtc > now ? CurrentPeriodEndUtc : now;
        Status = SubscriptionStatus.Active;
        CancelledAtUtc = null;
        CurrentPeriodStartUtc = anchor;
        CurrentPeriodEndUtc = AddBillingPeriod(anchor, BillingCycle);
    }

    public void ExtendTrial(int extraDays, DateTimeOffset now)
    {
        var days = Math.Max(1, extraDays);
        var anchor = TrialEndsAtUtc.HasValue && TrialEndsAtUtc.Value > now ? TrialEndsAtUtc.Value : now;
        var extended = anchor.AddDays(days);
        Status = SubscriptionStatus.Trial;
        TrialEndsAtUtc = extended;
        CurrentPeriodEndUtc = extended;
    }

    public void MarkPastDue(string? notes = null)
    {
        Status = SubscriptionStatus.PastDue;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = notes.Trim();
        }
    }

    public void Suspend(string? notes = null)
    {
        Status = SubscriptionStatus.Suspended;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = notes.Trim();
        }
    }

    public void Cancel(DateTimeOffset now, string? notes = null)
    {
        Status = SubscriptionStatus.Cancelled;
        AutoRenew = false;
        CancelledAtUtc = now;
        if (!string.IsNullOrWhiteSpace(notes))
        {
            Notes = notes.Trim();
        }
    }

    public bool AllowsPlatformUsage(DateTimeOffset now) =>
        Status is SubscriptionStatus.Trial or SubscriptionStatus.Active or SubscriptionStatus.GracePeriod or SubscriptionStatus.PastDue
        && (Status != SubscriptionStatus.Trial || !TrialEndsAtUtc.HasValue || TrialEndsAtUtc.Value.AddDays(3) >= now);

    private static decimal ResolvePrice(SubscriptionPlan plan, BillingCycle cycle) => cycle switch
    {
        BillingCycle.Annual => plan.AnnualPrice,
        BillingCycle.Quarterly => Math.Round(plan.MonthlyPrice * 3m * 0.95m, 2),
        _ => plan.MonthlyPrice
    };

    private static DateTimeOffset AddBillingPeriod(DateTimeOffset start, BillingCycle cycle) => cycle switch
    {
        BillingCycle.Annual => start.AddYears(1),
        BillingCycle.Quarterly => start.AddMonths(3),
        _ => start.AddMonths(1)
    };
}
