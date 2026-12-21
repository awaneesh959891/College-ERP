using CollegeERP.Application.Administration.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Administration.Validators;

internal static class AdminValidationRules
{
    public const string CodeRegex = "^[A-Za-z0-9_-]{2,24}$";
    public const string CodeMessage = "Code must be 2-24 characters using only letters, numbers, hyphens (-), or underscores (_) with no spaces (e.g., CSE).";
    public const string TimeRegex = "^([01]?[0-9]|2[0-3]):[0-5][0-9]$";
}

public sealed class UpsertDepartmentRequestValidator : AbstractValidator<UpsertDepartmentRequest>
{
    public UpsertDepartmentRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.ShortName).MaximumLength(32);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class UpsertAcademicProgramRequestValidator : AbstractValidator<UpsertAcademicProgramRequest>
{
    public UpsertAcademicProgramRequestValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.DurationYears).InclusiveBetween(1, 10);
        RuleFor(x => x.TotalSemesters).InclusiveBetween(1, 20);
        RuleFor(x => x.TotalCredits).InclusiveBetween(0, 600);
    }
}

public sealed class UpsertCourseRequestValidator : AbstractValidator<UpsertCourseRequest>
{
    public UpsertCourseRequestValidator()
    {
        RuleFor(x => x.ProgramId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.IntakeCapacity).InclusiveBetween(1, 10000);
    }
}

public sealed class UpsertBranchRequestValidator : AbstractValidator<UpsertBranchRequest>
{
    public UpsertBranchRequestValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.IntakeCapacity).InclusiveBetween(1, 5000);
    }
}

public sealed class UpsertSubjectRequestValidator : AbstractValidator<UpsertSubjectRequest>
{
    public UpsertSubjectRequestValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 16);
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Credits).InclusiveBetween(0m, 40m);
        RuleFor(x => x.MaxMarks).InclusiveBetween(1, 1000);
        RuleFor(x => x.PassingMarks)
            .GreaterThanOrEqualTo(0)
            .LessThanOrEqualTo(x => x.MaxMarks)
            .WithMessage("PassingMarks cannot exceed MaxMarks.");
        RuleFor(x => x.WeeklyHours).InclusiveBetween(1, 40);
    }
}

public sealed class UpsertSectionRequestValidator : AbstractValidator<UpsertSectionRequest>
{
    public UpsertSectionRequestValidator()
    {
        RuleFor(x => x.BranchId).NotEmpty();
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.MaxStrength).InclusiveBetween(1, 500);
    }
}

public sealed class UpsertBuildingRequestValidator : AbstractValidator<UpsertBuildingRequest>
{
    public UpsertBuildingRequestValidator()
    {
        RuleFor(x => x.CampusId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.FloorsCount).InclusiveBetween(1, 80);
    }
}

public sealed class UpsertClassroomRequestValidator : AbstractValidator<UpsertClassroomRequest>
{
    public UpsertClassroomRequestValidator()
    {
        RuleFor(x => x.BuildingId).NotEmpty();
        RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(24);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.FloorNumber).InclusiveBetween(0, 80);
        RuleFor(x => x.SeatingCapacity).InclusiveBetween(1, 2000);
    }
}

public sealed class UpsertAcademicYearRequestValidator : AbstractValidator<UpsertAcademicYearRequest>
{
    public UpsertAcademicYearRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
    }
}

public sealed class UpsertSemesterRequestValidator : AbstractValidator<UpsertSemesterRequest>
{
    public UpsertSemesterRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(80);
        RuleFor(x => x.SequenceNumber).InclusiveBetween(1, 16);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
    }
}

public sealed class UpsertHolidayRequestValidator : AbstractValidator<UpsertHolidayRequest>
{
    public UpsertHolidayRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.Date)
            .When(x => x.EndDate.HasValue);
    }
}

public sealed class BulkUpsertWorkingDaysRequestValidator : AbstractValidator<BulkUpsertWorkingDaysRequest>
{
    public BulkUpsertWorkingDaysRequestValidator()
    {
        RuleFor(x => x.Days).NotEmpty();
        RuleForEach(x => x.Days).ChildRules(d =>
        {
            d.RuleFor(x => x.DayOfWeek).InclusiveBetween(0, 6);
            d.RuleFor(x => x.StartTime).NotEmpty().Matches(AdminValidationRules.TimeRegex);
            d.RuleFor(x => x.EndTime).NotEmpty().Matches(AdminValidationRules.TimeRegex);
        });
    }
}

public sealed class UpsertAcademicCalendarEventRequestValidator : AbstractValidator<UpsertAcademicCalendarEventRequest>
{
    public UpsertAcademicCalendarEventRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.EndDate.HasValue);
    }
}

public sealed class UpsertCollegeNoticeRequestValidator : AbstractValidator<UpsertCollegeNoticeRequest>
{
    public UpsertCollegeNoticeRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(8000);
    }
}

public sealed class UpsertDocumentTemplateRequestValidator : AbstractValidator<UpsertDocumentTemplateRequest>
{
    public UpsertDocumentTemplateRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.SubjectLine).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BodyTemplate).NotEmpty().MaximumLength(16000);
    }
}

public sealed class UpsertApprovalWorkflowRequestValidator : AbstractValidator<UpsertApprovalWorkflowRequest>
{
    public UpsertApprovalWorkflowRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Matches(AdminValidationRules.CodeRegex).WithMessage(AdminValidationRules.CodeMessage);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(140);
        RuleFor(x => x.Steps).NotEmpty();
        RuleForEach(x => x.Steps).ChildRules(s =>
        {
            s.RuleFor(x => x.StepOrder).GreaterThan(0);
            s.RuleFor(x => x.StepName).NotEmpty().MaximumLength(100);
            s.RuleFor(x => x.ApproverRole).NotEmpty().MaximumLength(80);
            s.RuleFor(x => x.SlaHours).InclusiveBetween(1, 720);
        });
    }
}
