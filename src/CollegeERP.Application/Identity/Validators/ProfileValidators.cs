using CollegeERP.Application.Identity.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Identity.Validators;

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().Length(2, 80);
        RuleFor(x => x.LastName).NotEmpty().Length(2, 80);
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
        RuleFor(x => x.JobTitle).MaximumLength(120);
        RuleFor(x => x.TimeZone).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Locale).NotEmpty().MaximumLength(16);
    }
}

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(128);
        RuleFor(x => x.NewPassword).ApplyStrongPasswordPolicy();
        RuleFor(x => x)
            .Must(x => !string.Equals(x.CurrentPassword, x.NewPassword, StringComparison.Ordinal))
            .WithMessage("New password must differ from the current password.");
    }
}

public sealed class EnableMfaRequestValidator : AbstractValidator<EnableMfaRequest>
{
    public EnableMfaRequestValidator()
    {
        RuleFor(x => x.VerificationCode)
            .NotEmpty()
            .Must(code => code.Replace(" ", "").Replace("-", "").Length == 6)
            .WithMessage("Enter the 6-digit code from your authenticator app.");
    }
}

public sealed class DisableMfaRequestValidator : AbstractValidator<DisableMfaRequest>
{
    public DisableMfaRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty().MaximumLength(128);
    }
}
