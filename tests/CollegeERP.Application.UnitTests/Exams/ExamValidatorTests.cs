using CollegeERP.Application.Exams.Dtos;
using CollegeERP.Application.Exams.Validators;
using CollegeERP.Domain.Exams;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Exams;

public sealed class ExamValidatorTests
{
    [Fact]
    public void BatchMarksValidator_ShouldRejectDuplicateStudentsAndNegativeScores()
    {
        var validator = new BatchEnterExamMarksRequestValidator();
        var stuId = Guid.NewGuid();

        var invalid = new BatchEnterExamMarksRequest(
            null,
            Guid.NewGuid(),
            true,
            [
                new StudentMarkEntryCommand(stuId, -5m, 0m, 50m, 0m, false, null),
                new StudentMarkEntryCommand(stuId, 20m, 0m, 50m, 0m, false, null)
            ]);

        var res = validator.Validate(invalid);
        res.IsValid.ShouldBeFalse();
        res.Errors.ShouldContain(e => e.PropertyName == nameof(BatchEnterExamMarksRequest.Entries));
    }

    [Fact]
    public void CreateExamSlotValidator_ShouldRejectEndBeforeStartAndZeroMaxMarks()
    {
        var validator = new CreateExamSlotRequestValidator();
        var invalid = new CreateExamSlotRequest(
            null,
            Guid.NewGuid(),
            false,
            new DateOnly(2026, 12, 1),
            new TimeOnly(12, 0),
            new TimeOnly(10, 0),
            0m, 0m, 0m, 40m,
            null, null, true);

        var res = validator.Validate(invalid);
        res.IsValid.ShouldBeFalse();
        res.Errors.ShouldContain(e => e.PropertyName == nameof(CreateExamSlotRequest.EndTime));
    }

    [Fact]
    public void GradingSystemAndRevaluationValidators_ShouldEnforceRequiredFields()
    {
        var gradingValidator = new UpsertGradingSystemRequestValidator();
        var invalidGrading = new UpsertGradingSystemRequest(
            null, null, "", "", 10m, 40m, 4m, true, null,
            [new UpsertGradingBandInput("A", 90m, 80m, 9m, true, null, 1)]);

        gradingValidator.Validate(invalidGrading).IsValid.ShouldBeFalse();

        var revalValidator = new SubmitRevaluationRequestValidator();
        revalValidator.Validate(new SubmitRevaluationRequest(null, Guid.Empty, "")).IsValid.ShouldBeFalse();
    }
}
