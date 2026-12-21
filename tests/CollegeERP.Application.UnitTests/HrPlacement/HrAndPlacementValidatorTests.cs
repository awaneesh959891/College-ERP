using CollegeERP.Application.Hr.Dtos;
using CollegeERP.Application.Hr.Validators;
using CollegeERP.Application.Placement.Dtos;
using CollegeERP.Application.Placement.Validators;
using CollegeERP.Domain.Hr;
using CollegeERP.Domain.Placement;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.HrPlacement;

public sealed class HrAndPlacementValidatorTests
{
    [Fact]
    public void HrValidators_EnforceEmployeePayrollStatutoryRuleAndLeaveConstraints()
    {
        var ruleValidator = new CreateStatutoryRuleValidator();
        // ProgressiveSlab without slabs must fail
        ruleValidator.Validate(new CreateStatutoryRuleRequest(
            null, "TAX1", "Income Tax", StatutoryRuleCategory.IncomeTaxSlab,
            StatutoryCalculationMethod.ProgressiveSlab, StatutoryRuleParty.EmployeeDeduction,
            0m, 0m, null, null, null, 1)).IsValid.ShouldBeFalse();

        // ProgressiveSlab with configured slabs succeeds
        ruleValidator.Validate(new CreateStatutoryRuleRequest(
            null, "TAX1", "Income Tax", StatutoryRuleCategory.IncomeTaxSlab,
            StatutoryCalculationMethod.ProgressiveSlab, StatutoryRuleParty.EmployeeDeduction,
            0m, 0m, null, null, [new StatutoryTaxSlab(0m, 50000m, 10m, 0m)], 1)).IsValid.ShouldBeTrue();

        var empValidator = new OnboardEmployeeValidator();
        empValidator.Validate(new OnboardEmployeeRequest(
            null, "E1", "John", "Doe", "bad-email", "555", new DateOnly(2026, 8, 1),
            HrEmploymentType.FullTime, null, null, null, null, 4000m, 48000m, "USD",
            null, null, null, null, null, true)).IsValid.ShouldBeFalse();

        var leaveValidator = new CreateHrLeaveRequestValidator();
        leaveValidator.Validate(new CreateHrLeaveRequest(
            null, Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 9, 15), new DateOnly(2026, 9, 10), "Invalid dates"))
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public void PlacementValidators_ValidateCompanyDriveOfferAndAlumniRequests()
    {
        var driveValidator = new CreatePlacementDriveValidator();
        driveValidator.Validate(new CreatePlacementDriveRequest(
            null, "DRV1", Guid.NewGuid(), null, null, "SWE Drive", "SWE",
            OpportunityType.FullTime, "Remote", 90000m, 80000m, "USD",
            DateTimeOffset.UtcNow.AddDays(10), null, null, 7.5m, 0, null, null, false, null))
            .IsValid.ShouldBeFalse();

        driveValidator.Validate(new CreatePlacementDriveRequest(
            null, "DRV1", Guid.NewGuid(), null, null, "SWE Drive", "SWE",
            OpportunityType.FullTime, "Remote", 90000m, 120000m, "USD",
            DateTimeOffset.UtcNow.AddDays(10), null, null, 7.5m, 0, null, null, false, null))
            .IsValid.ShouldBeTrue();

        var alumniValidator = new CreateAlumniPlacementValidator();
        alumniValidator.Validate(new CreateAlumniPlacementRequest(
            null, Guid.NewGuid(), 2026, "Acme Corp", "Engineer", "NYC", 120000m, "USD",
            new DateOnly(2026, 6, 15), true, false, null, null)).IsValid.ShouldBeTrue();
    }
}
