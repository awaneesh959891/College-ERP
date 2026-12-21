using CollegeERP.Application.Timetable.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Timetable.Validators;

public sealed class CreateTimetableScheduleRequestValidator : AbstractValidator<CreateTimetableScheduleRequest>
{
    public CreateTimetableScheduleRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.SemesterId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.EffectiveTo)
            .GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.EffectiveTo.HasValue);
    }
}

public sealed class UpdateTimetableScheduleRequestValidator : AbstractValidator<UpdateTimetableScheduleRequest>
{
    public UpdateTimetableScheduleRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.EffectiveTo)
            .GreaterThanOrEqualTo(x => x.EffectiveFrom)
            .When(x => x.EffectiveTo.HasValue);
    }
}

public sealed class UpsertTimetableEntryRequestValidator : AbstractValidator<UpsertTimetableEntryRequest>
{
    public UpsertTimetableEntryRequestValidator()
    {
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}

public sealed class CheckTimetableConflictsRequestValidator : AbstractValidator<CheckTimetableConflictsRequest>
{
    public CheckTimetableConflictsRequestValidator()
    {
        RuleFor(x => x.TimetableScheduleId).NotEmpty();
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}

public sealed class UpsertFacultyAvailabilityRequestValidator : AbstractValidator<UpsertFacultyAvailabilityRequest>
{
    public UpsertFacultyAvailabilityRequestValidator()
    {
        RuleFor(x => x.FacultyMemberId).NotEmpty();
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}

public sealed class CreateTimetableSubstitutionRequestValidator : AbstractValidator<CreateTimetableSubstitutionRequest>
{
    public CreateTimetableSubstitutionRequestValidator()
    {
        RuleFor(x => x.TimetableScheduleId).NotEmpty();
        RuleFor(x => x.TimetableEntryId).NotEmpty();
        RuleFor(x => x.SubstituteFacultyId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class UpsertAttendanceRuleRequestValidator : AbstractValidator<UpsertAttendanceRuleRequest>
{
    public UpsertAttendanceRuleRequestValidator()
    {
        RuleFor(x => x.RuleName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.MinimumAttendancePercentage).InclusiveBetween(1m, 100m);
        RuleFor(x => x.WarningThresholdPercentage).InclusiveBetween(1m, 100m);
        RuleFor(x => x.CriticalThresholdPercentage).InclusiveBetween(0m, 100m);
        RuleFor(x => x.LateGraceMinutes).InclusiveBetween(0, 120);
        RuleFor(x => x.LateCountWeight).InclusiveBetween(0m, 1m);
        RuleFor(x => x.LateToAbsentConversionCount).InclusiveBetween(0, 20);
        RuleFor(x => x.QrTokenExpiryMinutes).InclusiveBetween(1, 180);
        RuleFor(x => x.CorrectionWindowDays).InclusiveBetween(1, 90);
    }
}

public sealed class CreateManualAttendanceSessionRequestValidator : AbstractValidator<CreateManualAttendanceSessionRequest>
{
    public CreateManualAttendanceSessionRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.SemesterId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.FacultyMemberId).NotEmpty();
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
        RuleFor(x => x.TopicCovered).NotEmpty().MaximumLength(240);
        RuleFor(x => x.Entries).NotEmpty();
        RuleFor(x => x.Entries)
            .Must(entries => entries.Select(e => e.StudentId).Distinct().Count() == entries.Count)
            .WithMessage("Duplicate student attendance entries are not allowed within the same session.");
    }
}

public sealed class BulkAttendanceSessionRequestValidator : AbstractValidator<BulkAttendanceSessionRequest>
{
    public BulkAttendanceSessionRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.SemesterId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.FacultyMemberId).NotEmpty();
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
        RuleFor(x => x.TopicCovered).NotEmpty().MaximumLength(240);
    }
}

public sealed class QrCheckInRequestValidator : AbstractValidator<QrCheckInRequest>
{
    public QrCheckInRequestValidator()
    {
        RuleFor(x => x.QrCodeToken).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateBiometricDeviceRequestValidator : AbstractValidator<CreateBiometricDeviceRequest>
{
    public CreateBiometricDeviceRequestValidator()
    {
        RuleFor(x => x.DeviceCode).NotEmpty().MaximumLength(40);
        RuleFor(x => x.DeviceName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.LocationLabel).NotEmpty().MaximumLength(120);
    }
}

public sealed class IngestBiometricPunchesRequestValidator : AbstractValidator<IngestBiometricPunchesRequest>
{
    public IngestBiometricPunchesRequestValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.Punches).NotEmpty();
        RuleForEach(x => x.Punches).ChildRules(p =>
        {
            p.RuleFor(i => i.ExternalPunchId).NotEmpty().MaximumLength(80);
            p.RuleFor(i => i.PersonIdentifier).NotEmpty().MaximumLength(80);
        });
    }
}

public sealed class SubmitAttendanceCorrectionRequestValidator : AbstractValidator<SubmitAttendanceCorrectionRequest>
{
    public SubmitAttendanceCorrectionRequestValidator()
    {
        RuleFor(x => x.AttendanceRecordId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
    }
}
