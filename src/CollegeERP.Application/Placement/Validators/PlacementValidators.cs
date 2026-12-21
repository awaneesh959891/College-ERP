using CollegeERP.Application.Placement.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Placement.Validators;

public sealed class CreatePlacementCompanyValidator : AbstractValidator<CreatePlacementCompanyRequest>
{
    public CreatePlacementCompanyValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(180);
        RuleFor(x => x.Industry).NotEmpty().MaximumLength(100);
    }
}

public sealed class CreatePlacementRecruiterValidator : AbstractValidator<CreatePlacementRecruiterRequest>
{
    public CreatePlacementRecruiterValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
    }
}

public sealed class CreatePlacementDriveValidator : AbstractValidator<CreatePlacementDriveRequest>
{
    public CreatePlacementDriveValidator()
    {
        RuleFor(x => x.DriveCode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.CompanyId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.JobRole).NotEmpty().MaximumLength(140);
        RuleFor(x => x.PackageCtcMin).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.PackageCtcMax).GreaterThanOrEqualTo(x => x.PackageCtcMin);
        RuleFor(x => x.MinimumCgpa).InclusiveBetween(0m, 10m);
        RuleFor(x => x.MaxActiveBacklogs).InclusiveBetween(0, 20);
        RuleFor(x => x.CurrencyCode).NotEmpty().MaximumLength(8);
    }
}

public sealed class ScheduleInterviewValidator : AbstractValidator<ScheduleInterviewRequest>
{
    public ScheduleInterviewValidator()
    {
        RuleFor(x => x.PlacementDriveId).NotEmpty();
        RuleFor(x => x.PlacementApplicationId).NotEmpty();
        RuleFor(x => x.RoundName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.RoundNumber).InclusiveBetween(1, 15);
        RuleFor(x => x.LocationOrMeetingLink).NotEmpty().MaximumLength(300);
        RuleFor(x => x.PanelMembers).NotEmpty().MaximumLength(300);
    }
}

public sealed class IssueOfferLetterValidator : AbstractValidator<IssueOfferLetterRequest>
{
    public IssueOfferLetterValidator()
    {
        RuleFor(x => x.PlacementApplicationId).NotEmpty();
        RuleFor(x => x.JobTitle).NotEmpty().MaximumLength(140);
        RuleFor(x => x.AnnualPackageCtc).GreaterThanOrEqualTo(0m);
        RuleFor(x => x.CurrencyCode).NotEmpty().MaximumLength(8);
    }
}

public sealed class CreateStudentInternshipValidator : AbstractValidator<CreateStudentInternshipRequest>
{
    public CreateStudentInternshipValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(180);
        RuleFor(x => x.RoleTitle).NotEmpty().MaximumLength(140);
        RuleFor(x => x.MonthlyStipend).GreaterThanOrEqualTo(0m);
    }
}

public sealed class CreateAlumniPlacementValidator : AbstractValidator<CreateAlumniPlacementRequest>
{
    public CreateAlumniPlacementValidator()
    {
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.GraduationYear).InclusiveBetween(1950, 2100);
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(180);
        RuleFor(x => x.JobTitle).NotEmpty().MaximumLength(140);
    }
}
