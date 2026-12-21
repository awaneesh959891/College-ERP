using CollegeERP.Domain.Finance;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.Finance;

public sealed class FinanceDomainTests
{
    [Fact]
    public void TaxConfiguration_ComputeTax_ShouldSupportExclusiveAndInclusiveModes()
    {
        var exclusive = TaxConfiguration.Create(
            Guid.NewGuid(), "GST-18", "GST 18%", 18m, TaxCalculationMode.Exclusive, null, true, null);
        var ex = exclusive.ComputeTax(1000m);
        ex.NetBaseAmount.ShouldBe(1000m);
        ex.TaxAmount.ShouldBe(180m);
        ex.TotalAmount.ShouldBe(1180m);

        var inclusive = TaxConfiguration.Create(
            Guid.NewGuid(), "GST-INC", "GST 18% Inclusive", 18m, TaxCalculationMode.Inclusive, null, false, null);
        var inc = inclusive.ComputeTax(1180m);
        inc.NetBaseAmount.ShouldBe(1000m);
        inc.TaxAmount.ShouldBe(180m);
        inc.TotalAmount.ShouldBe(1180m);
    }

    [Fact]
    public void ConcessionScheme_CalculateDiscount_ShouldRespectPercentageCap()
    {
        var scheme = ConcessionScholarshipScheme.Create(
            Guid.NewGuid(),
            "MERIT-50",
            "Merit Scholarship",
            ConcessionOrScholarshipKind.Scholarship,
            DiscountType.Percentage,
            50m,
            maxCapAmount: 600m,
            sponsorName: "Dean Endowment",
            requiresApproval: false,
            description: null);

        scheme.CalculateDiscount(2000m).ShouldBe(600m);
        scheme.CalculateDiscount(800m).ShouldBe(400m);
    }

    [Fact]
    public void FeeStructure_CalculateLateFee_ShouldRespectGraceDaysAndCap()
    {
        var fs = FeeStructure.Create(
            Guid.NewGuid(),
            "FEE-LATE",
            "B.Tech Sem 1",
            null, null, null, null,
            "USD",
            dueDaysAfterAssignment: 30,
            lateFeeGraceDays: 5,
            LateFeeRuleType.DailyFixed,
            lateFeeValue: 20m,
            lateFeeMaxCap: 150m,
            description: null);

        fs.CalculateLateFee(1000m, daysOverdueAfterDueDate: 4).ShouldBe(0m);
        fs.CalculateLateFee(1000m, daysOverdueAfterDueDate: 8).ShouldBe(60m);
        fs.CalculateLateFee(1000m, daysOverdueAfterDueDate: 20).ShouldBe(150m);
    }

    [Fact]
    public void LedgerJournalEntry_CreateBalanced_ShouldRejectUnbalancedLines()
    {
        var tenantId = Guid.NewGuid();
        var a1 = Guid.NewGuid();
        var a2 = Guid.NewGuid();

        Should.Throw<InvalidOperationException>(() =>
            LedgerJournalEntry.CreateBalanced(
                tenantId,
                "JRN-TEST-1",
                new DateOnly(2026, 9, 1),
                "Manual",
                null,
                "Unbalanced",
                [(a1, LedgerEntryDirection.Debit, 500m, "DR"), (a2, LedgerEntryDirection.Credit, 450m, "CR")],
                "tester@collegeerp.edu",
                DateTimeOffset.UtcNow));

        var (entry, lines) = LedgerJournalEntry.CreateBalanced(
            tenantId,
            "JRN-TEST-2",
            new DateOnly(2026, 9, 1),
            "Manual",
            null,
            "Balanced",
            [(a1, LedgerEntryDirection.Debit, 500m, "DR"), (a2, LedgerEntryDirection.Credit, 500m, "CR")],
            "tester@collegeerp.edu",
            DateTimeOffset.UtcNow);

        entry.TotalDebit.ShouldBe(500m);
        entry.TotalCredit.ShouldBe(500m);
        lines.Count.ShouldBe(2);
    }
}
