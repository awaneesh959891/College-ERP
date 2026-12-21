using CollegeERP.Application.System.Dtos;
using FluentValidation;

namespace CollegeERP.Application.System.Validators;

public sealed class ValidationProbeRequestValidator : AbstractValidator<ValidationProbeRequest>
{
    public ValidationProbeRequestValidator()
    {
        RuleFor(x => x.CorrelationTag)
            .NotEmpty().WithMessage("Correlation tag is required.")
            .Length(3, 50).WithMessage("Correlation tag must be between 3 and 50 characters.")
            .Matches("^[a-zA-Z0-9_-]+$").WithMessage("Correlation tag may only contain letters, numbers, underscores, or hyphens.");

        RuleFor(x => x.SampleEmail)
            .NotEmpty().WithMessage("Sample email is required.")
            .EmailAddress().WithMessage("Sample email must be a valid email address.")
            .MaximumLength(160);

        RuleFor(x => x.Priority)
            .InclusiveBetween(1, 5).WithMessage("Priority must be between 1 and 5.");
    }
}
