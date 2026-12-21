using CollegeERP.Application.Services.Dtos;
using CollegeERP.Application.Services.Validators;
using CollegeERP.Domain.Services;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests.Services;

public sealed class ServicesValidatorTests
{
    [Fact]
    public void ServiceValidators_ValidateParentPortalRequestsAndSequentialApprovalChains()
    {
        var linkValidator = new LinkParentStudentValidator();
        linkValidator.Validate(new LinkParentStudentRequest(
            null, null, "bad-email", "Parent", Guid.NewGuid(), "Mother")).IsValid.ShouldBeFalse();
        linkValidator.Validate(new LinkParentStudentRequest(
            null, null, "parent@family.com", "Elena Vance", Guid.NewGuid(), "Mother")).IsValid.ShouldBeTrue();

        var payValidator = new ParentFeePaymentValidator();
        // Neither FeeInvoiceId nor StudentFeeItemId supplied
        payValidator.Validate(new ParentFeePaymentRequest(
            null, Guid.NewGuid(), null, null, 500m, "Online", null, null)).IsValid.ShouldBeFalse();
        payValidator.Validate(new ParentFeePaymentRequest(
            null, Guid.NewGuid(), Guid.NewGuid(), null, 500m, "Hosted Checkout", "IDEM-1", null)).IsValid.ShouldBeTrue();

        var chainValidator = new CreateApprovalChainValidator();
        // Non-sequential step orders (1 and 3 skipping 2) must fail
        chainValidator.Validate(new UpsertServiceApprovalChainRequest(
            null, "CUSTOM_TC", "Custom TC", StudentServiceType.TransferCertificate, null, true, true,
            [
                new ServiceApprovalChainStepInput(1, "Library", "Librarian", "Library", 24),
                new ServiceApprovalChainStepInput(3, "Principal", "Principal", "Admin", 24)
            ])).IsValid.ShouldBeFalse();

        chainValidator.Validate(new UpsertServiceApprovalChainRequest(
            null, "CUSTOM_TC", "Custom TC", StudentServiceType.TransferCertificate, null, true, true,
            [
                new ServiceApprovalChainStepInput(1, "Library", "Librarian", "Library", 24),
                new ServiceApprovalChainStepInput(2, "Principal", "Principal", "Admin", 24)
            ])).IsValid.ShouldBeTrue();

        var reqValidator = new CreateServiceRequestValidator();
        reqValidator.Validate(new CreateStudentServiceRequest(
            null, null, StudentServiceType.BonafideCertificate, null, "", null, null, null, null)).IsValid.ShouldBeFalse();
        reqValidator.Validate(new CreateStudentServiceRequest(
            null, null, StudentServiceType.BonafideCertificate, null, "Passport renewal", null, null, null, null)).IsValid.ShouldBeTrue();
    }
}
