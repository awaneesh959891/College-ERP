using CollegeERP.Application.Lms.Dtos;
using CollegeERP.Domain.Lms;
using FluentValidation;

namespace CollegeERP.Application.Lms.Validators;

public sealed class UpsertLmsCourseValidator : AbstractValidator<UpsertLmsCourseRequest>
{
    public UpsertLmsCourseValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.MinimumCompletionPercentForCertificate).InclusiveBetween(1m, 100m);
        RuleFor(x => x.MinimumPassScorePercent).InclusiveBetween(0m, 100m);
    }
}

public sealed class UpsertLmsModuleValidator : AbstractValidator<UpsertLmsModuleRequest>
{
    public UpsertLmsModuleValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.SequenceOrder).GreaterThanOrEqualTo(1);
    }
}

public sealed class UpsertLmsLessonValidator : AbstractValidator<UpsertLmsLessonRequest>
{
    public UpsertLmsLessonValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(1, 600);
        RuleFor(x => x.SequenceOrder).GreaterThanOrEqualTo(1);
    }
}

public sealed class UpsertLmsAssignmentValidator : AbstractValidator<UpsertLmsAssignmentRequest>
{
    public UpsertLmsAssignmentValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Instructions).NotEmpty().MaximumLength(4000);
        RuleFor(x => x.MaxScore).InclusiveBetween(1m, 1000m);
        RuleFor(x => x.LatePenaltyPercent).InclusiveBetween(0m, 100m);
    }
}

public sealed class SubmitLmsAssignmentValidator : AbstractValidator<SubmitLmsAssignmentRequest>
{
    public SubmitLmsAssignmentValidator()
    {
        RuleFor(x => x.SubmissionText).NotEmpty().MaximumLength(8000);
    }
}

public sealed class GradeLmsSubmissionValidator : AbstractValidator<GradeLmsSubmissionRequest>
{
    public GradeLmsSubmissionValidator()
    {
        RuleFor(x => x.RawScore).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.FeedbackNotes).MaximumLength(2000);
    }
}

public sealed class CreateLmsQuestionBankItemValidator : AbstractValidator<CreateLmsQuestionBankItemRequest>
{
    public CreateLmsQuestionBankItemValidator()
    {
        RuleFor(x => x.Topic).NotEmpty().MaximumLength(120);
        RuleFor(x => x.QuestionText).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.DefaultMarks).GreaterThanOrEqualTo(0.5m);
        RuleFor(x => x.CorrectAnswerKeys).NotEmpty().WithMessage("At least one correct answer key is required.");
        When(x => x.QuestionKind != LmsQuestionKind.ShortAnswer, () =>
        {
            RuleFor(x => x.Options).NotNull().Must(o => o.Count >= 2).WithMessage("Objective questions require at least two answer options.");
        });
    }
}

public sealed class UpsertLmsQuizValidator : AbstractValidator<UpsertLmsQuizRequest>
{
    public UpsertLmsQuizValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(1, 300);
        RuleFor(x => x.PassingPercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.MaxAttempts).InclusiveBetween(1, 20);
        RuleFor(x => x.Questions).NotEmpty().WithMessage("A quiz must include at least one question.");
    }
}

public sealed class CreateDiscussionThreadValidator : AbstractValidator<CreateDiscussionThreadRequest>
{
    public CreateDiscussionThreadValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Body).NotEmpty().MaximumLength(4000);
    }
}

public sealed class CreateDiscussionReplyValidator : AbstractValidator<CreateDiscussionReplyRequest>
{
    public CreateDiscussionReplyValidator()
    {
        RuleFor(x => x.Body).NotEmpty().MaximumLength(3000);
    }
}

public sealed class CreateLmsAnnouncementValidator : AbstractValidator<CreateLmsAnnouncementRequest>
{
    public CreateLmsAnnouncementValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Message).NotEmpty().MaximumLength(4000);
    }
}

public sealed class CreateLmsFacultyFeedbackValidator : AbstractValidator<CreateLmsFacultyFeedbackRequest>
{
    public CreateLmsFacultyFeedbackValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.FeedbackCategory).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Comments).NotEmpty().MaximumLength(2000);
        When(x => x.RatingOutOf5.HasValue, () =>
        {
            RuleFor(x => x.RatingOutOf5!.Value).InclusiveBetween(1, 5);
        });
    }
}
