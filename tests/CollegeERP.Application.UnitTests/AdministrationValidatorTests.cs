using CollegeERP.Application;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Administration.Dtos;
using CollegeERP.Application.Administration.Validators;
using CollegeERP.Domain.Administration;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests;

public sealed class AdministrationValidatorTests
{
    [Fact]
    public void SubjectValidator_ShouldRejectPassingMarksGreaterThanMaxMarks()
    {
        var validator = new UpsertSubjectRequestValidator();
        var invalid = validator.Validate(new UpsertSubjectRequest(
            null,
            Guid.NewGuid(),
            null,
            3,
            "CS301",
            "Algorithms",
            SubjectType.Theory,
            4m,
            100,
            120,
            4,
            false));

        invalid.IsValid.ShouldBeFalse();
        invalid.Errors.ShouldContain(e => e.PropertyName == "PassingMarks");
    }

    [Fact]
    public void AcademicYearValidator_ShouldRequireEndDateAfterStartDate()
    {
        var validator = new UpsertAcademicYearRequestValidator();
        var invalid = validator.Validate(new UpsertAcademicYearRequest(
            null,
            "2026-27",
            "AY 2026-27",
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 7, 1),
            true,
            AcademicPeriodStatus.Active));

        invalid.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void WorkingDaysValidator_AndWorkflowValidator_ShouldEnforceScheduleAndSteps()
    {
        var wdValidator = new BulkUpsertWorkingDaysRequestValidator();
        var invalidWd = wdValidator.Validate(new BulkUpsertWorkingDaysRequest(
            null,
            null,
            [new WorkingDayItemRequest(1, true, false, "9am", "17:00", null)]));
        invalidWd.IsValid.ShouldBeFalse();

        var wfValidator = new UpsertApprovalWorkflowRequestValidator();
        var invalidWf = wfValidator.Validate(new UpsertApprovalWorkflowRequest(
            null,
            "WF-1",
            "Leave Flow",
            WorkflowModule.Leave,
            null,
            [
                new ApprovalWorkflowStepDto(0, "Step 1", "", 0, true)
            ]));
        invalidWf.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void AddApplication_ShouldRegisterAdministrationModuleDescriptor()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        using var provider = services.BuildServiceProvider();

        var registry = provider.GetRequiredService<IModuleRegistry>();
        registry.GetRegisteredModules().ShouldContain(m => m.Key == "administration" && m.SchemaName == "admin");
    }
}
