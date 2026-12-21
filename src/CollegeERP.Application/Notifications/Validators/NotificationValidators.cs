using CollegeERP.Application.Notifications.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Notifications.Validators;

public sealed class CreateNotificationTemplateValidator : AbstractValidator<CreateNotificationTemplateRequest>
{
    public CreateNotificationTemplateValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.SubjectTemplate).NotEmpty().MaximumLength(300);
        RuleFor(x => x.BodyTemplate).NotEmpty().MaximumLength(4000);
    }
}

public sealed class UpsertChannelConfigValidator : AbstractValidator<UpsertChannelConfigRequest>
{
    public UpsertChannelConfigValidator()
    {
        RuleFor(x => x.ProviderName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.MaxRetries).InclusiveBetween(1, 10);
        RuleFor(x => x.BaseRetryDelaySeconds).InclusiveBetween(1, 3600);
        RuleFor(x => x.DailyRateLimit).InclusiveBetween(10, 1000000);
    }
}

public sealed class DispatchNotificationValidator : AbstractValidator<DispatchNotificationRequest>
{
    public DispatchNotificationValidator()
    {
        RuleFor(x => x.RecipientAddress).NotEmpty().MaximumLength(256);
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.TemplateCode) || (!string.IsNullOrWhiteSpace(x.Subject) && !string.IsNullOrWhiteSpace(x.Body)))
            .WithMessage("Either TemplateCode or both Subject and Body must be provided.");
    }
}

public sealed class BulkNotificationValidator : AbstractValidator<BulkNotificationRequest>
{
    public BulkNotificationValidator()
    {
        RuleFor(x => x.Channels).NotEmpty();
        RuleFor(x => x.Recipients).NotEmpty();
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.TemplateCode) || (!string.IsNullOrWhiteSpace(x.Subject) && !string.IsNullOrWhiteSpace(x.Body)))
            .WithMessage("Either TemplateCode or both Subject and Body must be provided.");
    }
}

public sealed class CreateAutomationJobValidator : AbstractValidator<CreateAutomationJobRequest>
{
    public CreateAutomationJobValidator()
    {
        RuleFor(x => x.JobKey).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.TargetChannelsCsv).NotEmpty().MaximumLength(120);
        RuleFor(x => x.IntervalMinutes).InclusiveBetween(5, 43200);
    }
}
