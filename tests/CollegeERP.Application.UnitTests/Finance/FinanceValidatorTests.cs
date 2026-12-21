using CollegeERP.Application.Finance.Dtos;
using CollegeERP.Application.Finance.Validators;
using CollegeERP.Domain.Finance;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Finance;

public sealed class FinanceValidatorTests
{
    [Fact]
    public void InstallmentPlanValidator_ShouldRequireSplitsToSumTo100Percent()
    {
        var validator = new UpsertInstallmentPlanValidator();

        var invalid = new UpsertInstallmentPlanRequest(null, null, "BAD", "Bad Splits", 2, 30, "60,30", false, null, true);
        validator.Validate(invalid).IsValid.ShouldBeFalse();

        var valid = new UpsertInstallmentPlanRequest(null, null, "OK2", "Two Halves", 2, 30, "50,50", true, null, true);
        validator.Validate(valid).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void OfflinePaymentValidator_ShouldBlockRawCardOrCvvValuesAndGatewayChannel()
    {
        var validator = new RecordOfflinePaymentValidator();

        var panLeak = new RecordOfflinePaymentRequest(
            null,
            Guid.NewGuid(),
            null,
            PaymentChannel.Cash,
            500m,
            "IDEM-1",
            "4111111111111111",
            "Card copy",
            null,
            true,
            null);
        validator.Validate(panLeak).IsValid.ShouldBeFalse();

        var cvvLeak = new RecordOfflinePaymentRequest(
            null,
            Guid.NewGuid(),
            null,
            PaymentChannel.BankTransfer,
            500m,
            "IDEM-2",
            "UTR-12345",
            "NEFT",
            null,
            true,
            "cvv: 999");
        validator.Validate(cvvLeak).IsValid.ShouldBeFalse();

        var clean = new RecordOfflinePaymentRequest(
            null,
            Guid.NewGuid(),
            null,
            PaymentChannel.BankTransfer,
            500m,
            "IDEM-3",
            "UTR-987654",
            "NEFT Transfer",
            null,
            true,
            "Settled cleanly");
        validator.Validate(clean).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ManualJournalValidator_ShouldEnforceBalancedDebitsAndCredits()
    {
        var validator = new CreateManualJournalEntryValidator();
        var acc1 = Guid.NewGuid();
        var acc2 = Guid.NewGuid();

        var unbalanced = new CreateManualJournalEntryRequest(
            null,
            new DateOnly(2026, 9, 10),
            "Adjustment",
            [
                new ManualJournalLineInput(acc1, LedgerEntryDirection.Debit, 300m, null),
                new ManualJournalLineInput(acc2, LedgerEntryDirection.Credit, 250m, null)
            ]);
        validator.Validate(unbalanced).IsValid.ShouldBeFalse();

        var balanced = new CreateManualJournalEntryRequest(
            null,
            new DateOnly(2026, 9, 10),
            "Adjustment",
            [
                new ManualJournalLineInput(acc1, LedgerEntryDirection.Debit, 300m, null),
                new ManualJournalLineInput(acc2, LedgerEntryDirection.Credit, 300m, null)
            ]);
        validator.Validate(balanced).IsValid.ShouldBeTrue();
    }
}
