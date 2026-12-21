using CollegeERP.Application.Reporting.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Reporting.Validators;

public sealed class ReportFilterRequestValidator : AbstractValidator<ReportFilterRequest>
{
    public ReportFilterRequestValidator()
    {
        RuleFor(x => x)
            .Must(x => !x.FromDateUtc.HasValue || !x.ToDateUtc.HasValue || x.FromDateUtc.Value <= x.ToDateUtc.Value)
            .WithMessage("FromDateUtc must be earlier than or equal to ToDateUtc.");
        RuleFor(x => x.SearchText).MaximumLength(120);
        RuleFor(x => x.StatusFilter).MaximumLength(80);
    }
}

public sealed class GenerateReportRunValidator : AbstractValidator<GenerateReportRunRequest>
{
    public GenerateReportRunValidator()
    {
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x)
            .Must(x => !x.FromDateUtc.HasValue || !x.ToDateUtc.HasValue || x.FromDateUtc.Value <= x.ToDateUtc.Value)
            .WithMessage("FromDateUtc must be earlier than or equal to ToDateUtc.");
        RuleFor(x => x.SearchText).MaximumLength(120);
        RuleFor(x => x.StatusFilter).MaximumLength(80);
    }
}

public sealed class UpsertScheduledReportValidator : AbstractValidator<UpsertScheduledReportRequest>
{
    public UpsertScheduledReportValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.RecipientsCsv).NotEmpty().MaximumLength(1000);
        RuleFor(x => x)
            .Must(x => !x.FromDateUtc.HasValue || !x.ToDateUtc.HasValue || x.FromDateUtc.Value <= x.ToDateUtc.Value)
            .WithMessage("FromDateUtc must be earlier than or equal to ToDateUtc.");
    }
}
