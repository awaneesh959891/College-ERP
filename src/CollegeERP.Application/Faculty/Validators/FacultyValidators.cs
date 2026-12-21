using CollegeERP.Application.Faculty.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Faculty.Validators;

public sealed class CreateFacultyRequestValidator : AbstractValidator<CreateFacultyRequest>
{
    public CreateFacultyRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(300);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.State).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(80);
        RuleFor(x => x.MaxWeeklyHours).InclusiveBetween(1m, 60m);
    }
}

public sealed class UpdateFacultyProfileRequestValidator : AbstractValidator<UpdateFacultyProfileRequest>
{
    public UpdateFacultyProfileRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(300);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.State).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(80);
    }
}

public sealed class UpsertFacultyQualificationRequestValidator : AbstractValidator<UpsertFacultyQualificationRequest>
{
    public UpsertFacultyQualificationRequestValidator()
    {
        RuleFor(x => x.DegreeName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.FieldOfStudy).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Institution).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CompletionYear).InclusiveBetween(1950, 2100);
    }
}

public sealed class UpsertFacultyEmploymentHistoryRequestValidator : AbstractValidator<UpsertFacultyEmploymentHistoryRequest>
{
    public UpsertFacultyEmploymentHistoryRequestValidator()
    {
        RuleFor(x => x.OrganizationName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RoleTitle).NotEmpty().MaximumLength(120);
    }
}

public sealed class CreateFacultyDepartmentAssignmentRequestValidator : AbstractValidator<CreateFacultyDepartmentAssignmentRequest>
{
    public CreateFacultyDepartmentAssignmentRequestValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.RoleTitle).NotEmpty().MaximumLength(80);
    }
}

public sealed class CreateFacultySubjectAllocationRequestValidator : AbstractValidator<CreateFacultySubjectAllocationRequest>
{
    public CreateFacultySubjectAllocationRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.WeeklyHours).InclusiveBetween(0.5m, 40m);
    }
}

public sealed class CreateFacultyClassAllocationRequestValidator : AbstractValidator<CreateFacultyClassAllocationRequest>
{
    public CreateFacultyClassAllocationRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.SectionId).NotEmpty();
        RuleFor(x => x.RoleLabel).NotEmpty().MaximumLength(80);
    }
}

public sealed class CreateFacultyTimetableSlotRequestValidator : AbstractValidator<CreateFacultyTimetableSlotRequest>
{
    public CreateFacultyTimetableSlotRequestValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.SessionType).NotEmpty().MaximumLength(40);
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}

public sealed class UpsertFacultyAttendanceRequestValidator : AbstractValidator<UpsertFacultyAttendanceRequest>
{
    public UpsertFacultyAttendanceRequestValidator()
    {
        RuleFor(x => x.FacultyMemberId).NotEmpty();
        RuleFor(x => x.HoursWorked).InclusiveBetween(0m, 24m);
    }
}

public sealed class CreateFacultyLeaveRequestCommandValidator : AbstractValidator<CreateFacultyLeaveRequestCommand>
{
    public CreateFacultyLeaveRequestCommandValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(1000);
        RuleFor(x => x.EndDate).GreaterThanOrEqualTo(x => x.StartDate);
    }
}

public sealed class CreateFacultySubstitutionRequestValidator : AbstractValidator<CreateFacultySubstitutionRequest>
{
    public CreateFacultySubstitutionRequestValidator()
    {
        RuleFor(x => x.OriginalFacultyId).NotEmpty();
        RuleFor(x => x.SubstituteFacultyId).NotEmpty().NotEqual(x => x.OriginalFacultyId);
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}

public sealed class CreateFacultyExamResponsibilityRequestValidator : AbstractValidator<CreateFacultyExamResponsibilityRequest>
{
    public CreateFacultyExamResponsibilityRequestValidator()
    {
        RuleFor(x => x.ExamName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}

public sealed class CreateFacultyAnnouncementRequestValidator : AbstractValidator<CreateFacultyAnnouncementRequest>
{
    public CreateFacultyAnnouncementRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.MessageBody).NotEmpty().MaximumLength(4000);
    }
}

public sealed class CreateFacultyPerformanceRecordRequestValidator : AbstractValidator<CreateFacultyPerformanceRecordRequest>
{
    public CreateFacultyPerformanceRecordRequestValidator()
    {
        RuleFor(x => x.ReviewPeriodLabel).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Summary).NotEmpty().MaximumLength(2000);
    }
}

public sealed class SubmitClassAttendanceRequestValidator : AbstractValidator<SubmitClassAttendanceRequest>
{
    public SubmitClassAttendanceRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.SemesterId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.TopicCovered).NotEmpty().MaximumLength(240);
        RuleFor(x => x.Entries).NotEmpty();
    }
}

public sealed class CreateClassAssignmentRequestValidator : AbstractValidator<CreateClassAssignmentRequest>
{
    public CreateClassAssignmentRequestValidator()
    {
        RuleFor(x => x.SemesterId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.MaxScore).GreaterThan(0m);
    }
}

public sealed class BatchMarksEntryRequestValidator : AbstractValidator<BatchMarksEntryRequest>
{
    public BatchMarksEntryRequestValidator()
    {
        RuleFor(x => x.Items).NotEmpty();
    }
}

public sealed class FacultySelfProfileUpdateRequestValidator : AbstractValidator<FacultySelfProfileUpdateRequest>
{
    public FacultySelfProfileUpdateRequestValidator()
    {
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(300);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.State).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(80);
    }
}
