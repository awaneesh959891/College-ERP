using CollegeERP.Application.Lms.Dtos;
using CollegeERP.Application.Lms.Validators;
using CollegeERP.Domain.Lms;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Lms;

public sealed class LmsValidatorTests
{
    [Fact]
    public void QuestionBankValidator_ShouldRequireOptionsForSingleChoiceQuestions()
    {
        var validator = new CreateLmsQuestionBankItemValidator();

        var invalid = new CreateLmsQuestionBankItemRequest(
            null, null, null, "Graphs", "What is BFS complexity?",
            LmsQuestionKind.SingleChoice,
            [new QuizOptionDto("A", "O(V+E)")],
            ["A"],
            null,
            2m,
            "Medium");
        validator.Validate(invalid).IsValid.ShouldBeFalse();

        var valid = invalid with
        {
            Options = [new QuizOptionDto("A", "O(V+E)"), new QuizOptionDto("B", "O(V^3)")]
        };
        validator.Validate(valid).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void QuizValidator_ShouldRequireAtLeastOneQuestion()
    {
        var validator = new UpsertLmsQuizValidator();

        var invalid = new UpsertLmsQuizRequest(
            null, null, null, "Quiz 1", LmsAssessmentKind.GradedQuiz, null, 20, 50m, 2, false, true, true, null, null, []);
        validator.Validate(invalid).IsValid.ShouldBeFalse();

        var valid = invalid with
        {
            Questions = [new UpsertLmsQuizQuestionInput(Guid.NewGuid(), 5m, 1)]
        };
        validator.Validate(valid).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void FacultyFeedbackValidator_ShouldValidateRatingBounds()
    {
        var validator = new CreateLmsFacultyFeedbackValidator();

        var outOfRange = new CreateLmsFacultyFeedbackRequest(null, Guid.NewGuid(), "Lab Mastery", 6, "Great improvement");
        validator.Validate(outOfRange).IsValid.ShouldBeFalse();

        var valid = new CreateLmsFacultyFeedbackRequest(null, Guid.NewGuid(), "Lab Mastery", 5, "Great improvement");
        validator.Validate(valid).IsValid.ShouldBeTrue();
    }
}
