using CollegeERP.Application.Students.Dtos;
using FluentValidation;

namespace CollegeERP.Application.Students.Validators;

public sealed class CreateStudentRequestValidator : AbstractValidator<CreateStudentRequest>
{
    public CreateStudentRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(300);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.State).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(80);
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.BatchLabel).NotEmpty().MaximumLength(40);
        RuleFor(x => x.CurrentYearOfStudy).InclusiveBetween(1, 10);
    }
}

public sealed class UpdateStudentPersonalRequestValidator : AbstractValidator<UpdateStudentPersonalRequest>
{
    public UpdateStudentPersonalRequestValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Nationality).NotEmpty().MaximumLength(80);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(300);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.State).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(80);
    }
}

public sealed class UpdateStudentEnrollmentRequestValidator : AbstractValidator<UpdateStudentEnrollmentRequest>
{
    public UpdateStudentEnrollmentRequestValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.CurrentYearOfStudy).InclusiveBetween(1, 10);
        RuleFor(x => x.BatchLabel).NotEmpty().MaximumLength(40);
        RuleFor(x => x.EnrollmentType).NotEmpty().MaximumLength(40);
    }
}

public sealed class UpsertStudentGuardianRequestValidator : AbstractValidator<UpsertStudentGuardianRequest>
{
    public UpsertStudentGuardianRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Email).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.Email));
    }
}

public sealed class UpsertStudentEmergencyContactRequestValidator : AbstractValidator<UpsertStudentEmergencyContactRequest>
{
    public UpsertStudentEmergencyContactRequestValidator()
    {
        RuleFor(x => x.ContactName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Relationship).NotEmpty().MaximumLength(60);
        RuleFor(x => x.PrimaryPhone).NotEmpty().MaximumLength(32);
        RuleFor(x => x.PriorityOrder).InclusiveBetween(1, 10);
    }
}

public sealed class UpsertStudentAcademicHistoryRequestValidator : AbstractValidator<UpsertStudentAcademicHistoryRequest>
{
    public UpsertStudentAcademicHistoryRequestValidator()
    {
        RuleFor(x => x.QualificationLevel).NotEmpty().MaximumLength(120);
        RuleFor(x => x.InstitutionName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PassingYear).InclusiveBetween(1970, 2100);
        RuleFor(x => x.PercentageOrGpa).InclusiveBetween(0m, 100m).When(x => x.PercentageOrGpa.HasValue);
    }
}

public sealed class CreateSemesterRegistrationRequestValidator : AbstractValidator<CreateSemesterRegistrationRequest>
{
    public CreateSemesterRegistrationRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.SemesterId).NotEmpty();
        RuleFor(x => x.YearOfStudy).InclusiveBetween(1, 10);
    }
}

public sealed class CreateCourseRegistrationRequestValidator : AbstractValidator<CreateCourseRegistrationRequest>
{
    public CreateCourseRegistrationRequestValidator()
    {
        RuleFor(x => x.AcademicYearId).NotEmpty();
        RuleFor(x => x.SemesterId).NotEmpty();
        RuleFor(x => x.SubjectId).NotEmpty();
    }
}

public sealed class PromoteStudentRequestValidator : AbstractValidator<PromoteStudentRequest>
{
    public PromoteStudentRequestValidator()
    {
        RuleFor(x => x.TargetAcademicYearId).NotEmpty();
        RuleFor(x => x.TargetYearOfStudy).InclusiveBetween(1, 10);
    }
}

public sealed class BatchPromoteStudentsRequestValidator : AbstractValidator<BatchPromoteStudentsRequest>
{
    public BatchPromoteStudentsRequestValidator()
    {
        RuleFor(x => x.StudentIds).NotEmpty();
        RuleFor(x => x.TargetAcademicYearId).NotEmpty();
        RuleFor(x => x.TargetYearOfStudy).InclusiveBetween(1, 10);
    }
}

public sealed class TransferBranchRequestValidator : AbstractValidator<TransferBranchRequest>
{
    public TransferBranchRequestValidator()
    {
        RuleFor(x => x.NewDepartmentId).NotEmpty();
        RuleFor(x => x.NewCourseId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class TransferCollegeRequestValidator : AbstractValidator<TransferCollegeRequest>
{
    public TransferCollegeRequestValidator()
    {
        RuleFor(x => x.DestinationCollegeName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class SuspendStudentRequestValidator : AbstractValidator<SuspendStudentRequest>
{
    public SuspendStudentRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class ReinstateStudentRequestValidator : AbstractValidator<ReinstateStudentRequest>
{
    public ReinstateStudentRequestValidator()
    {
        RuleFor(x => x.Remarks).NotEmpty().MaximumLength(500);
    }
}

public sealed class WithdrawStudentRequestValidator : AbstractValidator<WithdrawStudentRequest>
{
    public WithdrawStudentRequestValidator()
    {
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500);
    }
}

public sealed class ConvertToAlumniRequestValidator : AbstractValidator<ConvertToAlumniRequest>
{
    public ConvertToAlumniRequestValidator()
    {
        RuleFor(x => x.AlumniEmail).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.AlumniEmail));
        RuleFor(x => x.Remarks).NotEmpty().MaximumLength(500);
    }
}

public sealed class CreateDisciplinaryRecordRequestValidator : AbstractValidator<CreateDisciplinaryRecordRequest>
{
    public CreateDisciplinaryRecordRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateStudentRequestCommandValidator : AbstractValidator<CreateStudentRequestCommand>
{
    public CreateStudentRequestCommandValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
    }
}

public sealed class IssueStudentCertificateRequestValidator : AbstractValidator<IssueStudentCertificateRequest>
{
    public IssueStudentCertificateRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Purpose).NotEmpty().MaximumLength(400);
    }
}

public sealed class SendStudentCommunicationRequestValidator : AbstractValidator<SendStudentCommunicationRequest>
{
    public SendStudentCommunicationRequestValidator()
    {
        RuleFor(x => x.Subject).NotEmpty().MaximumLength(160);
        RuleFor(x => x.MessageBody).NotEmpty().MaximumLength(4000);
    }
}

public sealed class CreateTimetableEntryRequestValidator : AbstractValidator<CreateTimetableEntryRequest>
{
    public CreateTimetableEntryRequestValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.FacultyName).NotEmpty().MaximumLength(120);
        RuleFor(x => x.SessionType).NotEmpty().MaximumLength(40);
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}

public sealed class CreateExamScheduleRequestValidator : AbstractValidator<CreateExamScheduleRequest>
{
    public CreateExamScheduleRequestValidator()
    {
        RuleFor(x => x.CourseId).NotEmpty();
        RuleFor(x => x.ExamName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.MaxMarks).GreaterThan(0m);
        RuleFor(x => x.EndTime).GreaterThan(x => x.StartTime);
    }
}

public sealed class CreateAssignmentRequestValidator : AbstractValidator<CreateAssignmentRequest>
{
    public CreateAssignmentRequestValidator()
    {
        RuleFor(x => x.SubjectName).NotEmpty().MaximumLength(140);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.MaxScore).GreaterThan(0m);
    }
}

public sealed class SubmitAssignmentRequestValidator : AbstractValidator<SubmitAssignmentRequest>
{
    public SubmitAssignmentRequestValidator()
    {
        RuleFor(x => x.SubmissionNotes).NotEmpty().MaximumLength(4000);
    }
}

public sealed class GradeAssignmentRequestValidator : AbstractValidator<GradeAssignmentRequest>
{
    public GradeAssignmentRequestValidator()
    {
        RuleFor(x => x.Score).GreaterThanOrEqualTo(0m);
    }
}

public sealed class CreateFeeItemRequestValidator : AbstractValidator<CreateFeeItemRequest>
{
    public CreateFeeItemRequestValidator()
    {
        RuleFor(x => x.FeeCode).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(160);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Amount).GreaterThan(0m);
    }
}

public sealed class RecordFeePaymentRequestValidator : AbstractValidator<RecordFeePaymentRequest>
{
    public RecordFeePaymentRequestValidator()
    {
        RuleFor(x => x.FeeItemId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0m);
        RuleFor(x => x.PaymentMethod).NotEmpty().MaximumLength(48);
        RuleFor(x => x.TransactionReference).NotEmpty().MaximumLength(80);
    }
}

public sealed class CreateLibraryLoanRequestValidator : AbstractValidator<CreateLibraryLoanRequest>
{
    public CreateLibraryLoanRequestValidator()
    {
        RuleFor(x => x.BookCode).NotEmpty().MaximumLength(40);
        RuleFor(x => x.BookTitle).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Author).NotEmpty().MaximumLength(140);
    }
}

public sealed class UpdateSelfProfileRequestValidator : AbstractValidator<UpdateSelfProfileRequest>
{
    public UpdateSelfProfileRequestValidator()
    {
        RuleFor(x => x.PhoneNumber).NotEmpty().MaximumLength(32);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(300);
        RuleFor(x => x.City).NotEmpty().MaximumLength(80);
        RuleFor(x => x.State).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Country).NotEmpty().MaximumLength(80);
    }
}
