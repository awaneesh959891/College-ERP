using System.Globalization;
using System.Text.RegularExpressions;
using CollegeERP.Application.Finance.Dtos;
using CollegeERP.Domain.Finance;
using FluentValidation;

namespace CollegeERP.Application.Finance.Validators;

internal static partial class SensitivePaymentDataGuard
{
    [GeneratedRegex(@"\b(?:\d[ -]*?){13,19}\b", RegexOptions.Compiled)]
    private static partial Regex PanPattern();

    [GeneratedRegex(@"\b(?:cvv|cvc)\s*[:=]?\s*\d{3,4}\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex CvvPattern();

    public static bool DoesNotContainSensitiveCardData(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return true;
        }

        return !PanPattern().IsMatch(text) && !CvvPattern().IsMatch(text);
    }
}

public sealed class UpsertTaxConfigurationValidator : AbstractValidator<UpsertTaxConfigurationRequest>
{
    public UpsertTaxConfigurationValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.RatePercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.RegistrationNumber).MaximumLength(64);
        RuleFor(x => x.Description).MaximumLength(512);
    }
}

public sealed class UpsertFeeStructureValidator : AbstractValidator<UpsertFeeStructureRequest>
{
    public UpsertFeeStructureValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.DueDaysAfterAssignment).InclusiveBetween(0, 365);
        RuleFor(x => x.LateFeeGraceDays).InclusiveBetween(0, 90);
        RuleFor(x => x.LateFeeValue).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.Lines).NotEmpty().WithMessage("At least one fee component line is required.");

        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ComponentCode).NotEmpty().MaximumLength(32);
            line.RuleFor(l => l.ComponentName).NotEmpty().MaximumLength(128);
            line.RuleFor(l => l.Amount).GreaterThan(0m);
        });
    }
}

public sealed class UpsertInstallmentPlanValidator : AbstractValidator<UpsertInstallmentPlanRequest>
{
    public UpsertInstallmentPlanValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.InstallmentCount).InclusiveBetween(1, 24);
        RuleFor(x => x.IntervalDays).InclusiveBetween(1, 365);
        RuleFor(x => x.SplitPercentagesCsv)
            .NotEmpty()
            .Must((req, csv) =>
            {
                var parts = csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length != req.InstallmentCount)
                {
                    return false;
                }

                decimal sum = 0m;
                foreach (var p in parts)
                {
                    if (!decimal.TryParse(p, NumberStyles.Number, CultureInfo.InvariantCulture, out var val) || val <= 0m)
                    {
                        return false;
                    }
                    sum += val;
                }

                return Math.Abs(sum - 100m) <= 0.01m;
            })
            .WithMessage("Installment split percentages must match the installment count and sum to 100%.");
    }
}

public sealed class UpsertConcessionSchemeValidator : AbstractValidator<UpsertConcessionSchemeRequest>
{
    public UpsertConcessionSchemeValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(128);
        RuleFor(x => x.DiscountValue).GreaterThan(0m);
        When(x => x.DiscountType == DiscountType.Percentage, () =>
        {
            RuleFor(x => x.DiscountValue).LessThanOrEqualTo(100m);
        });
    }
}

public sealed class AssignStudentFeeValidator : AbstractValidator<AssignStudentFeeRequest>
{
    public AssignStudentFeeValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.FeeStructureId).NotEmpty();
    }
}

public sealed class InitiateOnlinePaymentValidator : AbstractValidator<InitiateOnlinePaymentRequest>
{
    public InitiateOnlinePaymentValidator()
    {
        RuleFor(x => x.FeeInvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Notes)
            .Must(SensitivePaymentDataGuard.DoesNotContainSensitiveCardData)
            .WithMessage("Raw card numbers or CVV values must never be submitted or stored.");
    }
}

public sealed class RecordOfflinePaymentValidator : AbstractValidator<RecordOfflinePaymentRequest>
{
    public RecordOfflinePaymentValidator()
    {
        RuleFor(x => x.FeeInvoiceId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
        RuleFor(x => x.Channel)
            .Must(c => c != PaymentChannel.OnlineGateway)
            .WithMessage("Use online checkout initiation for gateway payments.");
        RuleFor(x => x.ExternalReference)
            .Must(SensitivePaymentDataGuard.DoesNotContainSensitiveCardData)
            .WithMessage("Raw card numbers or CVV values must never be submitted or stored.");
        RuleFor(x => x.PaymentMethodSummary)
            .Must(SensitivePaymentDataGuard.DoesNotContainSensitiveCardData)
            .WithMessage("Raw card numbers or CVV values must never be submitted or stored.");
        RuleFor(x => x.Notes)
            .Must(SensitivePaymentDataGuard.DoesNotContainSensitiveCardData)
            .WithMessage("Raw card numbers or CVV values must never be submitted or stored.");
    }
}

public sealed class RefundRequestValidator : AbstractValidator<RefundRequestCommand>
{
    public RefundRequestValidator()
    {
        RuleFor(x => x.FinancePaymentId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class CreateManualJournalEntryValidator : AbstractValidator<CreateManualJournalEntryRequest>
{
    public CreateManualJournalEntryValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Lines).NotNull().Must(l => l.Count >= 2).WithMessage("At least two journal lines are required.");
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.LedgerAccountId).NotEmpty();
            line.RuleFor(l => l.Amount).GreaterThan(0m);
        });
        RuleFor(x => x.Lines)
            .Must(lines =>
            {
                if (lines is null || lines.Count < 2) return false;
                var debits = lines.Where(l => l.Direction == LedgerEntryDirection.Debit).Sum(l => l.Amount);
                var credits = lines.Where(l => l.Direction == LedgerEntryDirection.Credit).Sum(l => l.Amount);
                return debits > 0m && Math.Abs(debits - credits) == 0m;
            })
            .WithMessage("Total debit amount must equal total credit amount.");
    }
}
