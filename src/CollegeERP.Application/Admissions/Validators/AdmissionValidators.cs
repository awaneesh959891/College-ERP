using CollegeERP.Application.Admissions.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Admissions.Validators;

public sealed class UpsertAdmissionCycleRequestValidator : AbstractValidator<UpsertAdmissionCycleRequest>
{
    public UpsertAdmissionCycleRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.AnnouncementSummary).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
        RuleFor(x => x.ApplicationFeeAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.AdmissionFeeAmount).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3, 8);
        RuleFor(x => x.DefaultMinimumPercentage).InclusiveBetween(0m, 100m);
        RuleFor(x => x.StudentIdPrefix).NotEmpty().MaximumLength(16).Matches("^[A-Za-z0-9-]+$");
    }
}

public sealed class UpsertAdmissionFormConfigRequestValidator : AbstractValidator<UpsertAdmissionFormConfigRequest>
{
    public UpsertAdmissionFormConfigRequestValidator()
    {
        RuleFor(x => x.AdmissionCycleId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleForEach(x => x.Fields).ChildRules(f =>
        {
            f.RuleFor(x => x.Key).NotEmpty().MaximumLength(64);
            f.RuleFor(x => x.Label).NotEmpty().MaximumLength(120);
            f.RuleFor(x => x.FieldType).NotEmpty().MaximumLength(32);
        });
        RuleForEach(x => x.RequiredDocuments).ChildRules(d =>
        {
            d.RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
            d.RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
            d.RuleFor(x => x.MaxSizeMb).InclusiveBetween(1, 20);
        });
    }
}

public sealed class UpsertAdmissionQuotaRuleRequestValidator : AbstractValidator<UpsertAdmissionQuotaRuleRequest>
{
    public UpsertAdmissionQuotaRuleRequestValidator()
    {
        RuleFor(x => x.AdmissionCycleId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.TotalSeats).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ReservedPercentage).InclusiveBetween(0m, 100m);
        RuleFor(x => x.MinimumQualificationPercentage).InclusiveBetween(0m, 100m);
        RuleFor(x => x.MinimumEntranceScore).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.MaxAgeYears).InclusiveBetween(14, 80).When(x => x.MaxAgeYears.HasValue);
    }
}

public sealed class UpsertEntranceExamRequestValidator : AbstractValidator<UpsertEntranceExamRequest>
{
    public UpsertEntranceExamRequestValidator()
    {
        RuleFor(x => x.AdmissionCycleId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32).Matches("^[A-Za-z0-9_-]+$");
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.StartTime).NotEmpty().Matches("^([01]\\d|2[0-3]):[0-5]\\d$");
        RuleFor(x => x.DurationMinutes).InclusiveBetween(15, 480);
        RuleFor(x => x.Venue).NotEmpty().MaximumLength(200);
        RuleFor(x => x.MaxMarks).GreaterThan(0m);
        RuleFor(x => x.PassingMarks).GreaterThanOrEqualTo(0m).LessThanOrEqualTo(x => x.MaxMarks);
        RuleFor(x => x.WeightagePercentage).InclusiveBetween(0m, 100m);
    }
}

public sealed class RecordEntranceExamScoreRequestValidator : AbstractValidator<RecordEntranceExamScoreRequest>
{
    public RecordEntranceExamScoreRequestValidator()
    {
        RuleFor(x => x.ApplicationId).NotEmpty();
        RuleFor(x => x.HallTicketNumber).NotEmpty().MaximumLength(40);
        RuleFor(x => x.MarksObtained).GreaterThanOrEqualTo(0m);
    }
}

public sealed class UpsertCounselingSessionRequestValidator : AbstractValidator<UpsertCounselingSessionRequest>
{
    public UpsertCounselingSessionRequestValidator()
    {
        RuleFor(x => x.AdmissionCycleId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.StartTime).NotEmpty().Matches("^([01]\\d|2[0-3]):[0-5]\\d$");
        RuleFor(x => x.EndTime).NotEmpty().Matches("^([01]\\d|2[0-3]):[0-5]\\d$");
        RuleFor(x => x.VenueOrMeetingLink).NotEmpty().MaximumLength(300);
        RuleFor(x => x.CounselorName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.MaxSlots).InclusiveBetween(1, 500);
    }
}

public sealed class SubmitPublicApplicationRequestValidator : AbstractValidator<SubmitPublicApplicationRequest>
{
    public SubmitPublicApplicationRequestValidator()
    {
        RuleFor(x => x.AdmissionCycleId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.DateOfBirth).LessThan(DateOnly.FromDateTime(DateTime.UtcNow.AddYears(-14)));
        RuleFor(x => x.Gender).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Address).NotEmpty().MaximumLength(300);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.State).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(80);
        RuleFor(x => x.PreviousQualification).NotEmpty().MaximumLength(120);
        RuleFor(x => x.PreviousInstitution).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PreviousPercentage).InclusiveBetween(0m, 100m);
        RuleFor(x => x.PassingYear).InclusiveBetween(1980, DateTime.UtcNow.Year + 1);
        RuleFor(x => x.PreferredCourseId).NotEmpty();
    }
}

public sealed class TrackPublicApplicationRequestValidator : AbstractValidator<TrackPublicApplicationRequest>
{
    public TrackPublicApplicationRequestValidator()
    {
        RuleFor(x => x.ApplicationNumber).NotEmpty().MaximumLength(40);
        RuleFor(x => x.TrackingAccessCode).NotEmpty().MaximumLength(32);
    }
}

public sealed class PublicAdmissionPaymentRequestValidator : AbstractValidator<PublicAdmissionPaymentRequest>
{
    public PublicAdmissionPaymentRequestValidator()
    {
        RuleFor(x => x.ApplicationNumber).NotEmpty().MaximumLength(40);
        RuleFor(x => x.TrackingAccessCode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.PaymentMethod).NotEmpty().MaximumLength(40);
        RuleFor(x => x.TransactionReference).NotEmpty().MaximumLength(80);
    }
}

public sealed class RecordAdmissionPaymentRequestValidator : AbstractValidator<RecordAdmissionPaymentRequest>
{
    public RecordAdmissionPaymentRequestValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.PaymentMethod).NotEmpty().MaximumLength(40);
        RuleFor(x => x.TransactionReference).NotEmpty().MaximumLength(80);
    }
}

public sealed class GenerateMeritListRequestValidator : AbstractValidator<GenerateMeritListRequest>
{
    public GenerateMeritListRequestValidator()
    {
        RuleFor(x => x.AdmissionCycleId).NotEmpty();
        RuleFor(x => x.QualificationWeightPercent).InclusiveBetween(0m, 100m);
        RuleFor(x => x.EntranceWeightPercent).InclusiveBetween(0m, 100m);
    }
}
