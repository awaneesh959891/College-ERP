using CollegeERP.Application.Exams.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Exams.Validators;

public sealed class UpsertGradingSystemRequestValidator : AbstractValidator<UpsertGradingSystemRequest>
{
    public UpsertGradingSystemRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.ScaleMaxPoints).InclusiveBetween(4m, 100m);
        RuleFor(x => x.PassingPercentage).InclusiveBetween(1m, 100m);
        RuleFor(x => x.Bands).NotEmpty();
        RuleForEach(x => x.Bands).ChildRules(b =>
        {
            b.RuleFor(i => i.LetterGrade).NotEmpty().MaximumLength(8);
            b.RuleFor(i => i.MinPercentage).InclusiveBetween(0m, 100m);
            b.RuleFor(i => i.MaxPercentage).GreaterThanOrEqualTo(i => i.MinPercentage).LessThanOrEqualTo(100m);
        });
    }
}

public sealed class UpsertExamTypeRequestValidator : AbstractValidator<UpsertExamTypeRequest>
{
    public UpsertExamTypeRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.DefaultWeightagePercentage).InclusiveBetween(1m, 100m);
        RuleFor(x => x.PassingPercentage).InclusiveBetween(1m, 100m);
    }
}

public sealed class CreateExamCycleRequestValidator : AbstractValidator<CreateExamCycleRequest>
{
    public CreateExamCycleRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.SemesterId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.ExamTypeConfigId).NotEmpty();
        RuleFor(x => x.GradingSystemId).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.MinimumAttendanceForHallTicket).InclusiveBetween(0m, 100m);
    }
}

public sealed class CreateExamSlotRequestValidator : AbstractValidator<CreateExamSlotRequest>
{
    public CreateExamSlotRequestValidator()
    {
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
        RuleFor(x => x.InternalMaxMarks).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.ExternalMaxMarks).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.PracticalMaxMarks).GreaterThanOrEqualTo(0m);
        RuleFor(x => x).Must(x => x.InternalMaxMarks + x.ExternalMaxMarks + x.PracticalMaxMarks > 0m)
            .WithMessage("Total exam maximum marks must be greater than zero.");
    }
}

public sealed class AllocateExamHallRequestValidator : AbstractValidator<AllocateExamHallRequest>
{
    public AllocateExamHallRequestValidator()
    {
        RuleFor(x => x.ExamScheduleSlotId).NotEmpty();
        RuleFor(x => x.ClassroomId).NotEmpty();
    }
}

public sealed class CreateQuestionBankItemRequestValidator : AbstractValidator<CreateQuestionBankItemRequest>
{
    public CreateQuestionBankItemRequestValidator()
    {
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.UnitOrTopic).NotEmpty().MaximumLength(120);
        RuleFor(x => x.QuestionText).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Marks).GreaterThan(0m);
    }
}

public sealed class CreateQuestionPaperRequestValidator : AbstractValidator<CreateQuestionPaperRequest>
{
    public CreateQuestionPaperRequestValidator()
    {
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.PaperCode).NotEmpty().MaximumLength(40);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.TotalMarks).GreaterThan(0m);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(15, 360);
    }
}

public sealed class BatchEnterExamMarksRequestValidator : AbstractValidator<BatchEnterExamMarksRequest>
{
    public BatchEnterExamMarksRequestValidator()
    {
        RuleFor(x => x.ExamScheduleSlotId).NotEmpty();
        RuleFor(x => x.Entries).NotEmpty();
        RuleFor(x => x.Entries)
            .Must(e => e.Select(i => i.StudentId).Distinct().Count() == e.Count)
            .WithMessage("Duplicate student marks in a single batch submission are not allowed.");
        RuleForEach(x => x.Entries).ChildRules(i =>
        {
            i.RuleFor(r => r.StudentId).NotEmpty();
            i.RuleFor(r => r.InternalMarks).GreaterThanOrEqualTo(0m);
            i.RuleFor(r => r.PracticalMarks).GreaterThanOrEqualTo(0m);
            i.RuleFor(r => r.ExternalMarks).GreaterThanOrEqualTo(0m);
            i.RuleFor(r => r.GraceMarks).GreaterThanOrEqualTo(0m);
        });
    }
}

public sealed class SubmitRevaluationRequestValidator : AbstractValidator<SubmitRevaluationRequest>
{
    public SubmitRevaluationRequestValidator()
    {
        RuleFor(x => x.StudentExamMarkId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
