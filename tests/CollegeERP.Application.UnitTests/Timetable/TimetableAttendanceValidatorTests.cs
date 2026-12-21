using CollegeERP.Application.Timetable.Dtos;
using CollegeERP.Application.Timetable.Validators;
using CollegeERP.Domain.Faculty;
using CollegeERP.Domain.Timetable;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Timetable;

public sealed class TimetableAttendanceValidatorTests
{
    [Fact]
    public void UpsertTimetableEntryValidator_ShouldRejectInvalidTimeRangeAndEmptySubject()
    {
        var validator = new UpsertTimetableEntryRequestValidator();
        var invalid = new UpsertTimetableEntryRequest(
            null,
            DayOfWeek.Monday,
            new TimeOnly(11, 0),
            new TimeOnly(10, 0),
            TimetableSlotKind.Lecture,
            null,
            "",
            null,
            null,
            null,
            false,
            null,
            null);

        var result = validator.Validate(invalid);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(UpsertTimetableEntryRequest.SubjectName));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(UpsertTimetableEntryRequest.EndTime));
    }

    [Fact]
    public void CreateManualAttendanceValidator_ShouldRejectDuplicateStudentsInSameSession()
    {
        var validator = new CreateManualAttendanceSessionRequestValidator();
        var duplicateStudentId = Guid.NewGuid();

        var invalid = new CreateManualAttendanceSessionRequest(
            null,
            null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            null,
            new DateOnly(2026, 9, 10),
            new TimeOnly(9, 0),
            new TimeOnly(10, 0),
            "Dynamic Programming",
            [
                new AttendanceStudentEntryCommand(duplicateStudentId, StudentSessionAttendanceStatus.Present, null, null),
                new AttendanceStudentEntryCommand(duplicateStudentId, StudentSessionAttendanceStatus.Absent, null, null)
            ]);

        var result = validator.Validate(invalid);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateManualAttendanceSessionRequest.Entries));
    }

    [Fact]
    public void UpsertAttendanceRuleAndBiometricValidators_ShouldValidateBoundsAndRequiredFields()
    {
        var ruleValidator = new UpsertAttendanceRuleRequestValidator();
        var invalidRule = new UpsertAttendanceRuleRequest(
            null, null, null, "", 120m, 80m, 65m, 150, 1.5m, 0,
            false, true, 0, true, true, 0, true, true);

        var ruleResult = ruleValidator.Validate(invalidRule);
        ruleResult.IsValid.ShouldBeFalse();
        ruleResult.Errors.ShouldContain(e => e.PropertyName == nameof(UpsertAttendanceRuleRequest.RuleName));
        ruleResult.Errors.ShouldContain(e => e.PropertyName == nameof(UpsertAttendanceRuleRequest.MinimumAttendancePercentage));
        ruleResult.Errors.ShouldContain(e => e.PropertyName == nameof(UpsertAttendanceRuleRequest.LateGraceMinutes));

        var bioValidator = new IngestBiometricPunchesRequestValidator();
        var invalidBio = new IngestBiometricPunchesRequest(null, Guid.Empty, []);
        bioValidator.Validate(invalidBio).IsValid.ShouldBeFalse();
    }
}
