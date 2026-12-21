using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Tenancy;
using FluentValidation;

namespace CollegeERP.Application.Tenancy.Validators;

internal static class TenancyValidationRules
{
    public const string SlugRegex = "^[a-z0-9]+(?:-[a-z0-9]+)*$";
    public const string CodeRegex = "^[A-Za-z0-9_-]{2,24}$";
    public const string HexColorRegex = "^#[0-9A-Fa-f]{6}$";
    public static readonly string[] AllowedThemeModes = ["light", "dark", "system"];
    public static readonly string[] AllowedLifecycleActions = ["Activate", "Renew", "MarkPastDue", "Suspend", "Cancel", "ExtendTrial"];
}

public sealed class RegisterCollegeRequestValidator : AbstractValidator<RegisterCollegeRequest>
{
    public RegisterCollegeRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(24).Matches(TenancyValidationRules.CodeRegex);
        RuleFor(x => x.Slug).NotEmpty().MinimumLength(3).MaximumLength(64).Matches(TenancyValidationRules.SlugRegex);
        RuleFor(x => x.Name).NotEmpty().MinimumLength(3).MaximumLength(160);
        RuleFor(x => x.ShortName).MaximumLength(40);
        RuleFor(x => x.PrimaryContactName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.PrimaryEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
    }
}

public sealed class CreateCollegeRequestValidator : AbstractValidator<CreateCollegeRequest>
{
    public CreateCollegeRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(24).Matches(TenancyValidationRules.CodeRegex);
        RuleFor(x => x.Slug).NotEmpty().MinimumLength(3).MaximumLength(64).Matches(TenancyValidationRules.SlugRegex);
        RuleFor(x => x.Name).NotEmpty().MinimumLength(3).MaximumLength(160);
        RuleFor(x => x.ShortName).MaximumLength(40);
        RuleFor(x => x.PrimaryContactName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.PrimaryEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.SubscriptionPlanId).NotEmpty();

        When(x => !string.IsNullOrWhiteSpace(x.AssignOwnerEmail), () =>
        {
            RuleFor(x => x.AssignOwnerEmail).EmailAddress().MaximumLength(256);
            RuleFor(x => x.AssignOwnerFirstName).NotEmpty().MaximumLength(80);
            RuleFor(x => x.AssignOwnerLastName).NotEmpty().MaximumLength(80);
        });
    }
}

public sealed class UpdateCollegeProfileRequestValidator : AbstractValidator<UpdateCollegeProfileRequest>
{
    public UpdateCollegeProfileRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(3).MaximumLength(160);
        RuleFor(x => x.ShortName).MaximumLength(40);
        RuleFor(x => x.AffiliationNumber).MaximumLength(80);
        RuleFor(x => x.AccreditationGrade).MaximumLength(40);
        RuleFor(x => x.EstablishedYear).InclusiveBetween(1700, 2100).When(x => x.EstablishedYear.HasValue);
        RuleFor(x => x.WebsiteUrl).MaximumLength(256);
    }
}

public sealed class UpdateCollegeContactRequestValidator : AbstractValidator<UpdateCollegeContactRequest>
{
    public UpdateCollegeContactRequestValidator()
    {
        RuleFor(x => x.PrimaryContactName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.PrimaryEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.SupportEmail).EmailAddress().MaximumLength(256).When(x => !string.IsNullOrWhiteSpace(x.SupportEmail));
        RuleFor(x => x.PhoneNumber).MaximumLength(32);
        RuleFor(x => x.AddressLine1).MaximumLength(200);
        RuleFor(x => x.AddressLine2).MaximumLength(200);
        RuleFor(x => x.City).MaximumLength(80);
        RuleFor(x => x.State).MaximumLength(80);
        RuleFor(x => x.Country).MaximumLength(80);
        RuleFor(x => x.PostalCode).MaximumLength(24);
    }
}

public sealed class UpdateCollegeBrandingRequestValidator : AbstractValidator<UpdateCollegeBrandingRequest>
{
    public UpdateCollegeBrandingRequestValidator()
    {
        RuleFor(x => x.PrimaryColor).NotEmpty().Matches(TenancyValidationRules.HexColorRegex);
        RuleFor(x => x.SecondaryColor).NotEmpty().Matches(TenancyValidationRules.HexColorRegex);
        RuleFor(x => x.AccentColor).NotEmpty().Matches(TenancyValidationRules.HexColorRegex);
        RuleFor(x => x.ThemeMode)
            .NotEmpty()
            .Must(m => TenancyValidationRules.AllowedThemeModes.Contains(m.Trim().ToLowerInvariant()))
            .WithMessage("ThemeMode must be light, dark, or system.");
        RuleFor(x => x.CustomDomain).MaximumLength(128);
        RuleFor(x => x.CustomCssNotes).MaximumLength(500);
    }
}

public sealed class UpdateAcademicConfigRequestValidator : AbstractValidator<UpdateAcademicConfigRequest>
{
    public UpdateAcademicConfigRequestValidator()
    {
        RuleFor(x => x.AcademicYearStartMonth).NotEmpty().MaximumLength(24);
        RuleFor(x => x.CurrentAcademicYear).NotEmpty().MaximumLength(24);
        RuleFor(x => x.MinimumAttendancePercentage).InclusiveBetween(0m, 100m);
        RuleFor(x => x.TimeZone).NotEmpty().MaximumLength(64);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.Locale).NotEmpty().MaximumLength(16);
    }
}

public sealed class UpdateOnboardingStepRequestValidator : AbstractValidator<UpdateOnboardingStepRequest>
{
    public UpdateOnboardingStepRequestValidator()
    {
        RuleFor(x => x.Step).InclusiveBetween(1, 5);
    }
}

public sealed class RejectCollegeRequestValidator : AbstractValidator<RejectCollegeRequest>
{
    public RejectCollegeRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(5).MaximumLength(500);
    }
}

public sealed class SuspendCollegeRequestValidator : AbstractValidator<SuspendCollegeRequest>
{
    public SuspendCollegeRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MinimumLength(5).MaximumLength(500);
    }
}

public sealed class AssignCollegeAdminRequestValidator : AbstractValidator<AssignCollegeAdminRequest>
{
    public AssignCollegeAdminRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(80);
    }
}

public sealed class CreateCampusRequestValidator : AbstractValidator<CreateCampusRequest>
{
    public CreateCampusRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(24).Matches(TenancyValidationRules.CodeRegex);
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(140);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(256).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.StudentCapacity).GreaterThan(0).When(x => x.StudentCapacity.HasValue);
    }
}

public sealed class UpdateCampusRequestValidator : AbstractValidator<UpdateCampusRequest>
{
    public UpdateCampusRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MinimumLength(2).MaximumLength(140);
        RuleFor(x => x.Email).EmailAddress().MaximumLength(256).When(x => !string.IsNullOrWhiteSpace(x.Email));
        RuleFor(x => x.StudentCapacity).GreaterThan(0).When(x => x.StudentCapacity.HasValue);
    }
}

public sealed class UpsertCollegeSettingRequestValidator : AbstractValidator<UpsertCollegeSettingRequest>
{
    public UpsertCollegeSettingRequestValidator()
    {
        RuleFor(x => x.Category).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Key).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Value).NotNull().MaximumLength(2000);
        RuleFor(x => x.ValueType).NotEmpty().MaximumLength(24);
        RuleFor(x => x.Description).MaximumLength(400);
    }
}

public sealed class CreateSubscriptionPlanRequestValidator : AbstractValidator<CreateSubscriptionPlanRequest>
{
    public CreateSubscriptionPlanRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(24).Matches(TenancyValidationRules.CodeRegex);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(400);
        RuleFor(x => x.MonthlyPrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.AnnualPrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.TrialDays).InclusiveBetween(0, 365);
        RuleFor(x => x.MaxCampuses).GreaterThan(0);
        RuleFor(x => x.MaxUsers).GreaterThan(0);
        RuleFor(x => x.MaxStudents).GreaterThan(0);
        RuleFor(x => x.MaxFaculty).GreaterThan(0);
        RuleFor(x => x.MaxStorageMb).GreaterThanOrEqualTo(100);
        RuleForEach(x => x.Features)
            .Must(f => SaasFeatures.ValidKeys.Contains(f))
            .WithMessage("Unknown SaaS feature key.");
    }
}

public sealed class UpdateSubscriptionPlanRequestValidator : AbstractValidator<UpdateSubscriptionPlanRequest>
{
    public UpdateSubscriptionPlanRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(400);
        RuleFor(x => x.MonthlyPrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.AnnualPrice).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().Length(3);
        RuleFor(x => x.TrialDays).InclusiveBetween(0, 365);
        RuleFor(x => x.MaxCampuses).GreaterThan(0);
        RuleFor(x => x.MaxUsers).GreaterThan(0);
        RuleFor(x => x.MaxStudents).GreaterThan(0);
        RuleFor(x => x.MaxFaculty).GreaterThan(0);
        RuleFor(x => x.MaxStorageMb).GreaterThanOrEqualTo(100);
        RuleForEach(x => x.Features)
            .Must(f => SaasFeatures.ValidKeys.Contains(f))
            .WithMessage("Unknown SaaS feature key.");
    }
}

public sealed class AssignSubscriptionRequestValidator : AbstractValidator<AssignSubscriptionRequest>
{
    public AssignSubscriptionRequestValidator()
    {
        RuleFor(x => x.SubscriptionPlanId).NotEmpty();
        RuleFor(x => x.CustomMaxCampuses).GreaterThan(0).When(x => x.CustomMaxCampuses.HasValue);
        RuleFor(x => x.CustomMaxUsers).GreaterThan(0).When(x => x.CustomMaxUsers.HasValue);
        RuleFor(x => x.CustomMaxStudents).GreaterThan(0).When(x => x.CustomMaxStudents.HasValue);
        RuleFor(x => x.CustomMaxFaculty).GreaterThan(0).When(x => x.CustomMaxFaculty.HasValue);
        RuleFor(x => x.CustomMaxStorageMb).GreaterThanOrEqualTo(100).When(x => x.CustomMaxStorageMb.HasValue);
    }
}

public sealed class SubscriptionLifecycleRequestValidator : AbstractValidator<SubscriptionLifecycleRequest>
{
    public SubscriptionLifecycleRequestValidator()
    {
        RuleFor(x => x.Action)
            .NotEmpty()
            .Must(a => TenancyValidationRules.AllowedLifecycleActions.Contains(a, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Action must be Activate, Renew, MarkPastDue, Suspend, Cancel, or ExtendTrial.");
        RuleFor(x => x.ExtraTrialDays)
            .InclusiveBetween(1, 180)
            .When(x => string.Equals(x.Action, "ExtendTrial", StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class SetFeatureOverridesRequestValidator : AbstractValidator<SetFeatureOverridesRequest>
{
    public SetFeatureOverridesRequestValidator()
    {
        RuleFor(x => x.Overrides).NotNull();
        RuleForEach(x => x.Overrides).ChildRules(item =>
        {
            item.RuleFor(o => o.FeatureKey)
                .NotEmpty()
                .Must(k => SaasFeatures.ValidKeys.Contains(k))
                .WithMessage("Unknown SaaS feature key.");
            item.RuleFor(o => o.Reason).MaximumLength(300);
        });
    }
}
