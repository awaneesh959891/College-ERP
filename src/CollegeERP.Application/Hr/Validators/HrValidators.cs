using CollegeERP.Application.Hr.Dtos;
using CollegeERP.Domain.Hr;
using FluentValidation;

namespace CollegeERP.Application.Hr.Validators;

public sealed class CreateHrDesignationValidator : AbstractValidator<CreateHrDesignationRequest>
{
    public CreateHrDesignationValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
        RuleFor(x => x.MinMonthlySalary).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.MaxMonthlySalary).GreaterThanOrEqualTo(x => x.MinMonthlySalary);
    }
}

public sealed class OnboardEmployeeValidator : AbstractValidator<OnboardEmployeeRequest>
{
    public OnboardEmployeeValidator()
    {
        RuleFor(x => x.EmployeeCode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.BaseMonthlySalary).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.AnnualCtc).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().MaximumLength(8);
    }
}

public sealed class CreateHrLeavePolicyValidator : AbstractValidator<CreateHrLeavePolicyRequest>
{
    public CreateHrLeavePolicyValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.AnnualAllocationDays).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(365m);
        RuleFor(x => x.RequiredApprovalSteps).InclusiveBetween(1, 5);
    }
}

public sealed class CreateHrLeaveRequestValidator : AbstractValidator<CreateHrLeaveRequest>
{
    public CreateHrLeaveRequestValidator()
    {
        RuleFor(x => x.LeavePolicyId).NotEmpty();
        RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}

public sealed class RecordHrAttendanceValidator : AbstractValidator<RecordHrAttendanceRequest>
{
    public RecordHrAttendanceValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.WorkedHours).InclusiveBetween(0m, 24m);
        RuleFor(x => x.OvertimeHours).InclusiveBetween(0m, 16m);
    }
}

public sealed class CreateStatutoryRuleValidator : AbstractValidator<CreateStatutoryRuleRequest>
{
    public CreateStatutoryRuleValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.RatePercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.FlatAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x)
            .Must(x => x.CalculationMethod != StatutoryCalculationMethod.ProgressiveSlab || (x.ProgressiveSlabs is not null && x.ProgressiveSlabs.Count > 0))
            .WithMessage("ProgressiveSlab rules require at least one configured bracket slab.");
    }
}

public sealed class CreateSalaryStructureValidator : AbstractValidator<CreateSalaryStructureRequest>
{
    public CreateSalaryStructureValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Components).NotEmpty();
    }
}

public sealed class ProcessPayrollRunValidator : AbstractValidator<ProcessPayrollRunRequest>
{
    public ProcessPayrollRunValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
    }
}

public sealed class CreateReimbursementClaimValidator : AbstractValidator<CreateReimbursementClaimRequest>
{
    public CreateReimbursementClaimValidator()
    {
        RuleFor(x => x.Category).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(1000);
    }
}

public sealed class CreateHrExitRequestValidator : AbstractValidator<CreateHrExitRequest>
{
    public CreateHrExitRequestValidator()
    {
        RuleFor(x => x.RequestedLastWorkingDate).GreaterThanOrEqualTo(x => x.ResignationDate);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1500);
    }
}
