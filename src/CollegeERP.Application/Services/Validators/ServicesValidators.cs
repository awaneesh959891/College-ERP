using CollegeERP.Application.Services.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Services.Validators;

public sealed class LinkParentStudentValidator : AbstractValidator<LinkParentStudentRequest>
{
    public LinkParentStudentValidator()
    {
        RuleFor(x => x.ParentEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.ParentName).NotEmpty().MaximumLength(160);
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.Relationship).NotEmpty().MaximumLength(64);
    }
}

public sealed class CreateParentFacultyMessageValidator : AbstractValidator<CreateParentFacultyMessageRequest>
{
    public CreateParentFacultyMessageValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.FacultyName).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
        RuleFor(x => x.MessageBody).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateParentMeetingValidator : AbstractValidator<CreateParentMeetingRequest>
{
    public CreateParentMeetingValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.FacultyName).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Topic).NotEmpty().MaximumLength(200);
        RuleFor(x => x.MeetingMode).NotEmpty().MaximumLength(64);
    }
}

public sealed class ParentFeePaymentValidator : AbstractValidator<ParentFeePaymentRequest>
{
    public ParentFeePaymentValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m).LessThanOrEqualTo(1000000m);
        RuleFor(x => x.PaymentMethodSummary).NotEmpty().MaximumLength(80);
        RuleFor(x => x)
            .Must(x => x.FeeInvoiceId.HasValue || x.StudentFeeItemId.HasValue)
            .WithMessage("Either FeeInvoiceId or StudentFeeItemId must be supplied.");
    }
}

public sealed class CreateApprovalChainValidator : AbstractValidator<UpsertServiceApprovalChainRequest>
{
    public CreateApprovalChainValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Steps).NotEmpty().WithMessage("Approval chain must contain at least one step.");
        RuleFor(x => x.Steps)
            .Must(steps =>
            {
                if (steps is null || steps.Count == 0) return false;
                var ordered = steps.Select(s => s.StepOrder).OrderBy(o => o).ToArray();
                for (var i = 0; i < ordered.Length; i++)
                {
                    if (ordered[i] != i + 1) return false;
                }
                return true;
            })
            .WithMessage("Approval chain steps must have sequential unique StepOrder numbers starting at 1.");
        RuleForEach(x => x.Steps).ChildRules(step =>
        {
            step.RuleFor(s => s.StepName).NotEmpty().MaximumLength(120);
            step.RuleFor(s => s.ApproverRole).NotEmpty().MaximumLength(80);
            step.RuleFor(s => s.DepartmentLabel).NotEmpty().MaximumLength(120);
            step.RuleFor(s => s.SlaHours).InclusiveBetween(1, 720);
        });
    }
}

public sealed class CreateServiceRequestValidator : AbstractValidator<CreateStudentServiceRequest>
{
    public CreateServiceRequestValidator()
    {
        RuleFor(x => x.Purpose).NotEmpty().MaximumLength(500);
        RuleFor(x => x.AdditionalDetails).MaximumLength(2000);
        RuleFor(x => x.TargetInstitutionName).MaximumLength(200);
        RuleFor(x => x.DocumentReferenceName).MaximumLength(200);
        RuleFor(x => x.DocumentReferenceUrl).MaximumLength(500);
    }
}

public sealed class DecideApprovalStepValidator : AbstractValidator<DecideServiceRequestStepCommand>
{
    public DecideApprovalStepValidator()
    {
        RuleFor(x => x.StepOrder).GreaterThanOrEqualTo(1);
        RuleFor(x => x.Remarks).MaximumLength(1000);
    }
}

public sealed class CreateGrievanceValidator : AbstractValidator<CreateGrievanceRequest>
{
    public CreateGrievanceValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(3000);
    }
}

public sealed class CreateHelpdeskTicketValidator : AbstractValidator<CreateHelpdeskTicketRequest>
{
    public CreateHelpdeskTicketValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(3000);
    }
}
