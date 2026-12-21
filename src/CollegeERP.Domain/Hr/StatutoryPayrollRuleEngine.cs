using System.Text.Json;

namespace CollegeERP.Domain.Hr;

public sealed record StatutoryTaxSlab(
    decimal MinAnnualAmount,
    decimal? MaxAnnualAmount,
    decimal RatePercent,
    decimal FlatAddition = 0m);

public sealed record EvaluatedStatutoryRule(
    string Code,
    string Name,
    StatutoryRuleCategory Category,
    StatutoryRuleParty AppliesTo,
    decimal Amount);

/// <summary>
/// Pure, jurisdiction-agnostic statutory payroll engine driven strictly by tenant-configured
/// rules and bracket JSON definitions. Contains zero hardcoded regional tax rates or thresholds.
/// </summary>
public static class StatutoryPayrollRuleEngine
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public static decimal EvaluateRule(
        HrStatutoryRule rule,
        decimal baseSalary,
        decimal grossEarnings,
        decimal taxableIncomeForPeriod,
        int periodsPerYear = 12)
    {
        if (!rule.IsActive)
        {
            return 0m;
        }

        if (rule.MinThreshold.HasValue && grossEarnings < rule.MinThreshold.Value)
        {
            return 0m;
        }

        var safePeriods = Math.Max(1, periodsPerYear);

        return rule.CalculationMethod switch
        {
            StatutoryCalculationMethod.FlatAmount =>
                Math.Max(0m, Math.Round(rule.FlatAmount, 2, MidpointRounding.AwayFromZero)),

            StatutoryCalculationMethod.PercentageOfBase =>
                ComputePercentageAmount(baseSalary, rule.RatePercent, rule.WageCeiling),

            StatutoryCalculationMethod.PercentageOfGross =>
                ComputePercentageAmount(grossEarnings, rule.RatePercent, rule.WageCeiling),

            StatutoryCalculationMethod.ProgressiveSlab =>
                ComputeProgressiveSlabAmount(taxableIncomeForPeriod, safePeriods, rule.ProgressiveSlabsJson),

            _ => 0m
        };
    }

    public static IReadOnlyList<StatutoryTaxSlab> ParseSlabs(string? progressiveSlabsJson)
    {
        if (string.IsNullOrWhiteSpace(progressiveSlabsJson))
        {
            return [];
        }

        var parsed = JsonSerializer.Deserialize<List<StatutoryTaxSlab>>(progressiveSlabsJson, JsonOptions);
        return parsed is null
            ? []
            : parsed.OrderBy(s => s.MinAnnualAmount).ToList();
    }

    private static decimal ComputePercentageAmount(decimal basis, decimal ratePercent, decimal? wageCeiling)
    {
        if (basis <= 0m || ratePercent <= 0m)
        {
            return 0m;
        }

        var cappedBasis = wageCeiling.HasValue ? Math.Min(basis, wageCeiling.Value) : basis;
        return Math.Round(cappedBasis * (ratePercent / 100m), 2, MidpointRounding.AwayFromZero);
    }

    private static decimal ComputeProgressiveSlabAmount(
        decimal taxableIncomeForPeriod,
        int periodsPerYear,
        string? progressiveSlabsJson)
    {
        if (taxableIncomeForPeriod <= 0m)
        {
            return 0m;
        }

        var slabs = ParseSlabs(progressiveSlabsJson);
        if (slabs.Count == 0)
        {
            return 0m;
        }

        var annualizedIncome = taxableIncomeForPeriod * periodsPerYear;
        var annualTax = 0m;

        foreach (var slab in slabs)
        {
            if (annualizedIncome <= slab.MinAnnualAmount)
            {
                continue;
            }

            var upperBound = slab.MaxAnnualAmount.HasValue
                ? Math.Min(annualizedIncome, slab.MaxAnnualAmount.Value)
                : annualizedIncome;

            var taxableSlice = Math.Max(0m, upperBound - slab.MinAnnualAmount);
            if (taxableSlice > 0m)
            {
                annualTax += taxableSlice * (Math.Max(0m, slab.RatePercent) / 100m) + Math.Max(0m, slab.FlatAddition);
            }
        }

        return Math.Round(annualTax / periodsPerYear, 2, MidpointRounding.AwayFromZero);
    }
}
