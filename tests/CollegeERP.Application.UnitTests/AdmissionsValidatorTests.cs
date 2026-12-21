using CollegeERP.Application;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Admissions.Dtos;
using CollegeERP.Application.Admissions.Validators;
using CollegeERP.Domain.Admissions;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests;

public sealed class AdmissionsValidatorTests
{
    [Fact]
    public void AdmissionCycleValidator_ShouldRejectEndDateBeforeStartDate()
    {
        var validator = new UpsertAdmissionCycleRequestValidator();
        var result = validator.Validate(new UpsertAdmissionCycleRequest(
            null,
            Guid.NewGuid(),
            "ADM26",
            "Fall 2026",
            "Open",
            new DateOnly(2026, 9, 1),
            new DateOnly(2026, 8, 1),
            50m,
            500m,
            "USD",
            60m,
            true,
            true,
            null,
            "STU",
            true));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "EndDate");
    }

    [Fact]
    public void EntranceExamValidator_ShouldRejectPassingMarksAboveMaxMarks()
    {
        var validator = new UpsertEntranceExamRequestValidator();
        var result = validator.Validate(new UpsertEntranceExamRequest(
            null,
            Guid.NewGuid(),
            null,
            "EX26",
            "Aptitude Test",
            new DateOnly(2026, 6, 10),
            "10:00",
            120,
            "Hall A",
            100m,
            120m,
            40m,
            EntranceExamStatus.Scheduled,
            null));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "PassingMarks");
    }

    [Fact]
    public void SubmitPublicApplicationValidator_ShouldRejectInvalidEmailAndPercentage()
    {
        var validator = new SubmitPublicApplicationRequestValidator();
        var result = validator.Validate(new SubmitPublicApplicationRequest(
            Guid.NewGuid(),
            "",
            "Doe",
            "bad-email",
            "+1-555-0100",
            new DateOnly(2006, 1, 1),
            "Male",
            "123 St",
            "Austin",
            "TX",
            "USA",
            null,
            null,
            ReservationCategory.General,
            "High School",
            "Oak High",
            null,
            105m,
            2026,
            Guid.NewGuid(),
            null,
            null,
            null,
            null));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "FirstName");
        result.Errors.ShouldContain(e => e.PropertyName == "Email");
        result.Errors.ShouldContain(e => e.PropertyName == "PreviousPercentage");
    }

    [Fact]
    public void AddApplication_ShouldRegisterAdmissionsModuleDescriptor()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        using var provider = services.BuildServiceProvider();

        var registry = provider.GetRequiredService<IModuleRegistry>();
        registry.GetRegisteredModules().ShouldContain(m => m.Key == "admissions" && m.SchemaName == "admissions");
    }
}
