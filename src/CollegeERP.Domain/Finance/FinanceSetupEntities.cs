using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Finance;

public sealed class TaxConfiguration : AuditableEntity<Guid>, ITenantEntity
{
    private TaxConfiguration() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public decimal RatePercent { get; private set; }
    public TaxCalculationMode CalculationMode { get; private set; } = TaxCalculationMode.Exclusive;
    public string? RegistrationNumber { get; private set; }
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TaxConfiguration Create(
        Guid tenantId,
        string code,
        string name,
        decimal ratePercent,
        TaxCalculationMode calculationMode,
        string? registrationNumber,
        bool isDefault,
        string? description,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        RatePercent = Math.Clamp(ratePercent, 0m, 100m),
        CalculationMode = calculationMode,
        RegistrationNumber = string.IsNullOrWhiteSpace(registrationNumber) ? null : registrationNumber.Trim(),
        IsDefault = isDefault,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsActive = isActive
    };

    public void Update(
        string name,
        decimal ratePercent,
        TaxCalculationMode calculationMode,
        string? registrationNumber,
        bool isDefault,
        string? description,
        bool isActive)
    {
        Name = name.Trim();
        RatePercent = Math.Clamp(ratePercent, 0m, 100m);
        CalculationMode = calculationMode;
        RegistrationNumber = string.IsNullOrWhiteSpace(registrationNumber) ? null : registrationNumber.Trim();
        IsDefault = isDefault;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }

    /// <summary>Computes taxable net amount and tax component for exclusive or inclusive tax rules.</summary>
    public (decimal NetBaseAmount, decimal TaxAmount, decimal TotalAmount) ComputeTax(decimal lineAmount)
    {
        var amount = Math.Max(0m, Math.Round(lineAmount, 2, MidpointRounding.AwayFromZero));
        if (RatePercent <= 0m || amount == 0m)
        {
            return (amount, 0m, amount);
        }

        if (CalculationMode == TaxCalculationMode.Exclusive)
        {
            var tax = Math.Round(amount * (RatePercent / 100m), 2, MidpointRounding.AwayFromZero);
            return (amount, tax, amount + tax);
        }

        // Inclusive: tax is already embedded in lineAmount
        var netBase = Math.Round(amount / (1m + (RatePercent / 100m)), 2, MidpointRounding.AwayFromZero);
        var taxInclusive = Math.Round(amount - netBase, 2, MidpointRounding.AwayFromZero);
        return (netBase, taxInclusive, amount);
    }
}

public sealed class FeeStructure : AuditableEntity<Guid>, ITenantEntity
{
    private FeeStructure() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public Guid? CourseId { get; private set; }
    public Guid? BranchId { get; private set; }
    public Guid? AcademicYearId { get; private set; }
    public Guid? SemesterId { get; private set; }
    public string CurrencyCode { get; private set; } = "INR";
    public int DueDaysAfterAssignment { get; private set; } = 30;
    public int LateFeeGraceDays { get; private set; } = 5;
    public LateFeeRuleType LateFeeRuleType { get; private set; } = LateFeeRuleType.FlatOnce;
    public decimal LateFeeValue { get; private set; }
    public decimal? LateFeeMaxCap { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FeeStructure Create(
        Guid tenantId,
        string code,
        string name,
        Guid? courseId,
        Guid? branchId,
        Guid? academicYearId,
        Guid? semesterId,
        string currencyCode,
        int dueDaysAfterAssignment,
        int lateFeeGraceDays,
        LateFeeRuleType lateFeeRuleType,
        decimal lateFeeValue,
        decimal? lateFeeMaxCap,
        string? description,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        CourseId = courseId,
        BranchId = branchId,
        AcademicYearId = academicYearId,
        SemesterId = semesterId,
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant(),
        DueDaysAfterAssignment = Math.Clamp(dueDaysAfterAssignment, 0, 365),
        LateFeeGraceDays = Math.Clamp(lateFeeGraceDays, 0, 90),
        LateFeeRuleType = lateFeeRuleType,
        LateFeeValue = Math.Max(0m, lateFeeValue),
        LateFeeMaxCap = lateFeeMaxCap.HasValue ? Math.Max(0m, lateFeeMaxCap.Value) : null,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsActive = isActive
    };

    public void Update(
        string name,
        Guid? courseId,
        Guid? branchId,
        Guid? academicYearId,
        Guid? semesterId,
        string currencyCode,
        int dueDaysAfterAssignment,
        int lateFeeGraceDays,
        LateFeeRuleType lateFeeRuleType,
        decimal lateFeeValue,
        decimal? lateFeeMaxCap,
        string? description,
        bool isActive)
    {
        Name = name.Trim();
        CourseId = courseId;
        BranchId = branchId;
        AcademicYearId = academicYearId;
        SemesterId = semesterId;
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "INR" : currencyCode.Trim().ToUpperInvariant();
        DueDaysAfterAssignment = Math.Clamp(dueDaysAfterAssignment, 0, 365);
        LateFeeGraceDays = Math.Clamp(lateFeeGraceDays, 0, 90);
        LateFeeRuleType = lateFeeRuleType;
        LateFeeValue = Math.Max(0m, lateFeeValue);
        LateFeeMaxCap = lateFeeMaxCap.HasValue ? Math.Max(0m, lateFeeMaxCap.Value) : null;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }

    /// <summary>Computes late fee for overdue principal balance after grace days.</summary>
    public decimal CalculateLateFee(decimal overdueBalance, int daysOverdueAfterDueDate)
    {
        if (overdueBalance <= 0m || LateFeeRuleType == LateFeeRuleType.None || LateFeeValue <= 0m)
        {
            return 0m;
        }

        var chargeableDays = daysOverdueAfterDueDate - LateFeeGraceDays;
        if (chargeableDays <= 0)
        {
            return 0m;
        }

        var fee = LateFeeRuleType switch
        {
            LateFeeRuleType.FlatOnce => LateFeeValue,
            LateFeeRuleType.DailyFixed => LateFeeValue * chargeableDays,
            LateFeeRuleType.PercentageOfOverdue => Math.Round(overdueBalance * (LateFeeValue / 100m), 2, MidpointRounding.AwayFromZero),
            _ => 0m
        };

        if (LateFeeMaxCap.HasValue && fee > LateFeeMaxCap.Value)
        {
            fee = LateFeeMaxCap.Value;
        }

        return Math.Max(0m, Math.Round(fee, 2, MidpointRounding.AwayFromZero));
    }
}

public sealed class FeeStructureLine : AuditableEntity<Guid>, ITenantEntity
{
    private FeeStructureLine() { }

    public Guid TenantId { get; private set; }
    public Guid FeeStructureId { get; private set; }
    public string ComponentCode { get; private set; } = string.Empty;
    public string ComponentName { get; private set; } = string.Empty;
    public FeeComponentCategory Category { get; private set; } = FeeComponentCategory.Tuition;
    public decimal Amount { get; private set; }
    public Guid? TaxConfigurationId { get; private set; }
    public bool IsOptional { get; private set; }
    public int DisplayOrder { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static FeeStructureLine Create(
        Guid tenantId,
        Guid feeStructureId,
        string componentCode,
        string componentName,
        FeeComponentCategory category,
        decimal amount,
        Guid? taxConfigurationId,
        bool isOptional,
        int displayOrder) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        FeeStructureId = feeStructureId,
        ComponentCode = componentCode.Trim().ToUpperInvariant(),
        ComponentName = componentName.Trim(),
        Category = category,
        Amount = Math.Max(0m, Math.Round(amount, 2, MidpointRounding.AwayFromZero)),
        TaxConfigurationId = taxConfigurationId,
        IsOptional = isOptional,
        DisplayOrder = Math.Max(1, displayOrder)
    };
}

public sealed class InstallmentPlanTemplate : AuditableEntity<Guid>, ITenantEntity
{
    private InstallmentPlanTemplate() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int InstallmentCount { get; private set; }
    public int IntervalDays { get; private set; }
    /// <summary>Comma-separated percentage splits summing to 100 (e.g. "50,25,25").</summary>
    public string SplitPercentagesCsv { get; private set; } = "100";
    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static InstallmentPlanTemplate Create(
        Guid tenantId,
        string code,
        string name,
        int installmentCount,
        int intervalDays,
        string splitPercentagesCsv,
        bool isDefault,
        string? description,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        InstallmentCount = Math.Clamp(installmentCount, 1, 24),
        IntervalDays = Math.Clamp(intervalDays, 1, 365),
        SplitPercentagesCsv = splitPercentagesCsv.Trim(),
        IsDefault = isDefault,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsActive = isActive
    };

    public void Update(
        string name,
        int installmentCount,
        int intervalDays,
        string splitPercentagesCsv,
        bool isDefault,
        string? description,
        bool isActive)
    {
        Name = name.Trim();
        InstallmentCount = Math.Clamp(installmentCount, 1, 24);
        IntervalDays = Math.Clamp(intervalDays, 1, 365);
        SplitPercentagesCsv = splitPercentagesCsv.Trim();
        IsDefault = isDefault;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }

    public IReadOnlyList<decimal> ParseSplits()
    {
        var parts = SplitPercentagesCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => decimal.TryParse(p, System.Globalization.CultureInfo.InvariantCulture, out var val) ? val : 0m)
            .ToList();

        if (parts.Count == 0 || Math.Abs(parts.Sum() - 100m) > 0.01m)
        {
            var even = Math.Round(100m / Math.Max(1, InstallmentCount), 2, MidpointRounding.AwayFromZero);
            var generated = Enumerable.Repeat(even, Math.Max(1, InstallmentCount)).ToList();
            generated[^1] += 100m - generated.Sum();
            return generated;
        }

        return parts;
    }
}

public sealed class ConcessionScholarshipScheme : AuditableEntity<Guid>, ITenantEntity
{
    private ConcessionScholarshipScheme() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public ConcessionOrScholarshipKind Kind { get; private set; } = ConcessionOrScholarshipKind.Scholarship;
    public DiscountType DiscountType { get; private set; } = DiscountType.Percentage;
    public decimal DiscountValue { get; private set; }
    public decimal? MaxCapAmount { get; private set; }
    public string? SponsorName { get; private set; }
    public bool RequiresApproval { get; private set; }
    public bool IsActive { get; private set; } = true;
    public string? Description { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static ConcessionScholarshipScheme Create(
        Guid tenantId,
        string code,
        string name,
        ConcessionOrScholarshipKind kind,
        DiscountType discountType,
        decimal discountValue,
        decimal? maxCapAmount,
        string? sponsorName,
        bool requiresApproval,
        string? description,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Kind = kind,
        DiscountType = discountType,
        DiscountValue = Math.Max(0m, discountValue),
        MaxCapAmount = maxCapAmount.HasValue ? Math.Max(0m, maxCapAmount.Value) : null,
        SponsorName = string.IsNullOrWhiteSpace(sponsorName) ? null : sponsorName.Trim(),
        RequiresApproval = requiresApproval,
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
        IsActive = isActive
    };

    public void Update(
        string name,
        ConcessionOrScholarshipKind kind,
        DiscountType discountType,
        decimal discountValue,
        decimal? maxCapAmount,
        string? sponsorName,
        bool requiresApproval,
        string? description,
        bool isActive)
    {
        Name = name.Trim();
        Kind = kind;
        DiscountType = discountType;
        DiscountValue = Math.Max(0m, discountValue);
        MaxCapAmount = maxCapAmount.HasValue ? Math.Max(0m, maxCapAmount.Value) : null;
        SponsorName = string.IsNullOrWhiteSpace(sponsorName) ? null : sponsorName.Trim();
        RequiresApproval = requiresApproval;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }

    public decimal CalculateDiscount(decimal applicableAmount)
    {
        if (applicableAmount <= 0m || DiscountValue <= 0m)
        {
            return 0m;
        }

        var rawDiscount = DiscountType == DiscountType.Percentage
            ? Math.Round(applicableAmount * (Math.Clamp(DiscountValue, 0m, 100m) / 100m), 2, MidpointRounding.AwayFromZero)
            : Math.Round(DiscountValue, 2, MidpointRounding.AwayFromZero);

        if (MaxCapAmount.HasValue && rawDiscount > MaxCapAmount.Value)
        {
            rawDiscount = MaxCapAmount.Value;
        }

        return Math.Min(applicableAmount, Math.Max(0m, rawDiscount));
    }
}
