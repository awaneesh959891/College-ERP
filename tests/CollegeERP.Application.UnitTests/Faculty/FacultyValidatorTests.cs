using CollegeERP.Application.Faculty.Dtos;
using CollegeERP.Application.Faculty.Validators;
using CollegeERP.Domain.Faculty;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Faculty;

public sealed class FacultyValidatorTests
{
    [Fact]
    public void CreateFacultyValidator_ShouldRejectInvalidEmailEmptyNamesAndOutOfRangeHours()
    {
        var validator = new CreateFacultyRequestValidator();
        var invalid = new CreateFacultyRequest(
            null, null, "", null, "", "bad-email", "",
            null, "Unspecified", "", "", "", "", null, null, null,
            FacultyDesignation.Lecturer, EmploymentType.FullTime, null,
            new DateOnly(2026, 8, 1), null, 95m, null, null, false);

        var result = validator.Validate(invalid);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateFacultyRequest.FirstName));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateFacultyRequest.Email));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateFacultyRequest.MaxWeeklyHours));
    }

    [Fact]
    public void CreateSubstitutionValidator_ShouldRejectSameFacultyAndInvalidTimeWindow()
    {
        var validator = new CreateFacultySubstitutionRequestValidator();
        var facultyId = Guid.NewGuid();

        var invalid = new CreateFacultySubstitutionRequest(
            null,
            facultyId,
            facultyId,
            null,
            null,
            null,
            "Distributed Systems",
            new DateOnly(2026, 9, 15),
            new TimeOnly(11, 0),
            new TimeOnly(10, 0),
            "Lab 1",
            "Conference absence");

        var result = validator.Validate(invalid);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateFacultySubstitutionRequest.SubstituteFacultyId));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateFacultySubstitutionRequest.EndTime));
    }

    [Fact]
    public void CreateLeaveValidator_ShouldRejectEndDateBeforeStartDateAndEmptyReason()
    {
        var validator = new CreateFacultyLeaveRequestCommandValidator();
        var invalid = new CreateFacultyLeaveRequestCommand(
            null,
            FacultyLeaveType.Casual,
            new DateOnly(2026, 10, 10),
            new DateOnly(2026, 10, 8),
            "");

        var result = validator.Validate(invalid);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateFacultyLeaveRequestCommand.EndDate));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateFacultyLeaveRequestCommand.Reason));
    }
}
