using CollegeERP.Application.Students.Dtos;
using CollegeERP.Application.Students.Validators;
using CollegeERP.Domain.Students;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Students;

public sealed class StudentValidatorTests
{
    [Fact]
    public void CreateStudentValidator_ShouldRejectInvalidEmailAndEmptyFields()
    {
        var validator = new CreateStudentRequestValidator();
        var invalid = new CreateStudentRequest(
            null, null, null, "", null, "", "not-an-email", "",
            new DateOnly(2006, 1, 1), StudentGender.Unspecified, null, null, null,
            "", null, "", "", "", null, null, null, null,
            Guid.Empty, null, Guid.Empty, null, null, 0, "", new DateOnly(2026, 8, 1), null, null, null);

        var result = validator.Validate(invalid);
        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateStudentRequest.FirstName));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateStudentRequest.Email));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(CreateStudentRequest.CourseId));
    }

    [Fact]
    public void RecordFeePaymentValidator_ShouldAcceptValidPositivePayment()
    {
        var validator = new RecordFeePaymentRequestValidator();
        var valid = new RecordFeePaymentRequest(null, Guid.NewGuid(), 250m, "Card", "TXN-12345", "Paid online");

        validator.Validate(valid).IsValid.ShouldBeTrue();
    }
}
