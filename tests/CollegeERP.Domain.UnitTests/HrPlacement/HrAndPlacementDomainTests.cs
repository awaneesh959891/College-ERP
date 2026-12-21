using System.Text.Json;
using CollegeERP.Domain.Hr;
using CollegeERP.Domain.Placement;
using Shouldly;
using Xunit;

namespace CollegeERP.Domain.UnitTests.HrPlacement;

public sealed class HrAndPlacementDomainTests
{
    [Fact]
    public void StatutoryPayrollRuleEngine_EvaluatesCustomTenantSlabsCeilingsAndFlatRules_WithoutHardcodedRates()
    {
        var tenantId = Guid.NewGuid();
        var slabs = new[]
        {
            new StatutoryTaxSlab(0m, 30000m, 0m, 0m),
            new StatutoryTaxSlab(30000m, 60000m, 12m, 0m),
            new StatutoryTaxSlab(60000m, null, 20m, 0m)
        };

        var progressiveTaxRule = HrStatutoryRule.Create(
            tenantId,
            "CUSTOM-TAX",
            "Custom Income Tax",
            StatutoryRuleCategory.IncomeTaxSlab,
            StatutoryCalculationMethod.ProgressiveSlab,
            StatutoryRuleParty.EmployeeDeduction,
            0m,
            0m,
            null,
            null,
            JsonSerializer.Serialize(slabs),
            1);

        // Monthly taxable income = 6,000 => Annualized = 72,000
        // Bracket 1 (0..30k): 0
        // Bracket 2 (30k..60k): 30,000 * 12% = 3,600
        // Bracket 3 (60k..72k): 12,000 * 20% = 2,400
        // Total annual = 6,000 => Monthly (div 12) = 500.00
        var tax = StatutoryPayrollRuleEngine.EvaluateRule(progressiveTaxRule, 5000m, 6000m, 6000m, 12);
        tax.ShouldBe(500.00m);

        var cappedSocialRule = HrStatutoryRule.Create(
            tenantId,
            "SOC-CAP",
            "Social Fund With Wage Ceiling",
            StatutoryRuleCategory.SocialSecurity,
            StatutoryCalculationMethod.PercentageOfBase,
            StatutoryRuleParty.EmployerContribution,
            8m,
            0m,
            wageCeiling: 4000m,
            minThreshold: null,
            null,
            2);

        // Base = 5,000 capped to 4,000 * 8% = 320.00
        StatutoryPayrollRuleEngine.EvaluateRule(cappedSocialRule, 5000m, 6000m, 6000m, 12).ShouldBe(320.00m);

        var flatBelowThreshold = HrStatutoryRule.Create(
            tenantId,
            "PROF-FLAT",
            "Flat Levy Above Threshold",
            StatutoryRuleCategory.ProfessionalTax,
            StatutoryCalculationMethod.FlatAmount,
            StatutoryRuleParty.EmployeeDeduction,
            0m,
            25m,
            wageCeiling: null,
            minThreshold: 7000m,
            null,
            3);

        StatutoryPayrollRuleEngine.EvaluateRule(flatBelowThreshold, 5000m, 6000m, 6000m, 12).ShouldBe(0m);
        StatutoryPayrollRuleEngine.EvaluateRule(flatBelowThreshold, 6000m, 7500m, 7500m, 12).ShouldBe(25m);
    }

    [Fact]
    public void HrLeaveAndExitWorkflows_RequireAllStepsAndClearancesBeforeCompletion()
    {
        var tenantId = Guid.NewGuid();
        var emp = HrEmployee.Create(
            tenantId, "EMP-01", "Alice", "Vance", "alice@college.edu", "555-1000",
            new DateOnly(2026, 1, 10), HrEmploymentType.FullTime, null, null, null, null,
            5000m, 60000m, "USD", null, null, null);

        emp.CompleteOnboarding(DateTimeOffset.UtcNow);
        emp.Status.ShouldBe(HrEmploymentStatus.Active);

        var leave = HrLeaveRequest.Create(
            tenantId, emp.Id, Guid.NewGuid(), "LR-1",
            new DateOnly(2026, 9, 10), new DateOnly(2026, 9, 12), "Family travel", totalApprovalSteps: 2);

        leave.TotalDays.ShouldBe(3);
        leave.ApproveStep("HOD", DateTimeOffset.UtcNow, "Approved step 1");
        leave.Status.ShouldBe(HrLeaveRequestStatus.ManagerApproved);

        leave.ApproveStep("HR", DateTimeOffset.UtcNow, "Final approval");
        leave.Status.ShouldBe(HrLeaveRequestStatus.Approved);

        var exit = HrExitRequest.Create(
            tenantId, "EX-1", emp.Id, new DateOnly(2026, 9, 20), new DateOnly(2026, 10, 20), HrExitType.Resignation, "Relocation");
        emp.TransitionToNotice();
        emp.Status.ShouldBe(HrEmploymentStatus.OnNotice);

        Should.Throw<InvalidOperationException>(() =>
            exit.UpdateClearance(true, false, true, true, 1200m, "Finance pending", markCompleted: true));

        exit.UpdateClearance(true, true, true, true, 1200m, "All cleared", markCompleted: true);
        exit.Status.ShouldBe(HrExitStatus.Completed);

        emp.CompleteExit(new DateOnly(2026, 10, 20), exit.ExitType);
        emp.Status.ShouldBe(HrEmploymentStatus.Exited);
    }

    [Fact]
    public void PlacementApplicationAndOfferLetter_TransitionsWorkCleanly()
    {
        var tenantId = Guid.NewGuid();
        var app = PlacementApplication.Create(
            tenantId, "PA-101", Guid.NewGuid(), Guid.NewGuid(), null, 8.8m, 0, DateTimeOffset.UtcNow);

        app.AdvanceStage("Technical Interview", PlacementApplicationStatus.Interviewing, "Cleared test");
        app.Status.ShouldBe(PlacementApplicationStatus.Interviewing);

        var offer = PlacementOfferLetter.Create(
            tenantId, "OFR-101", app.PlacementDriveId, app.Id, Guid.NewGuid(), app.StudentId,
            "Systems Engineer", 115000m, "USD", new DateOnly(2027, 6, 1), DateTimeOffset.UtcNow, null, "Welcome!");

        offer.Respond(true, DateTimeOffset.UtcNow, "Accepted");
        offer.Status.ShouldBe(OfferLetterStatus.Accepted);
        Should.Throw<InvalidOperationException>(() => offer.Respond(false, DateTimeOffset.UtcNow, "Too late"));
    }
}
