using CollegeERP.Application;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Application.Tenancy.Validators;
using CollegeERP.Domain.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests;

public sealed class TenancyValidatorTests
{
    [Fact]
    public void RegisterCollegeValidator_ShouldRejectInvalidSlugAndCode()
    {
        var validator = new RegisterCollegeRequestValidator();
        var result = validator.Validate(new RegisterCollegeRequest(
            Code: "!",
            Slug: "Invalid Slug!",
            Name: "A",
            ShortName: null,
            PrimaryContactName: "",
            PrimaryEmail: "not-an-email",
            PhoneNumber: null,
            City: null,
            State: null,
            Country: null,
            SubscriptionPlanId: null));

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == "Code");
        result.Errors.ShouldContain(e => e.PropertyName == "Slug");
        result.Errors.ShouldContain(e => e.PropertyName == "PrimaryEmail");
    }

    [Fact]
    public void BrandingValidator_ShouldRequireValidHexColorsAndThemeMode()
    {
        var validator = new UpdateCollegeBrandingRequestValidator();
        var invalid = validator.Validate(new UpdateCollegeBrandingRequest(
            PrimaryColor: "blue",
            SecondaryColor: "#12345G",
            AccentColor: "#10b981",
            ThemeMode: "neon",
            CustomDomain: null,
            CustomCssNotes: null));

        invalid.IsValid.ShouldBeFalse();

        var valid = validator.Validate(new UpdateCollegeBrandingRequest(
            PrimaryColor: "#6366f1",
            SecondaryColor: "#0ea5e9",
            AccentColor: "#10b981",
            ThemeMode: "dark",
            CustomDomain: "erp.college.edu",
            CustomCssNotes: null));

        valid.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void SubscriptionPlanValidator_ShouldRejectUnknownFeatureKeys()
    {
        var validator = new CreateSubscriptionPlanRequestValidator();
        var result = validator.Validate(new CreateSubscriptionPlanRequest(
            Code: "CUSTOM",
            Name: "Custom",
            Description: "Custom tier",
            MonthlyPrice: 99m,
            AnnualPrice: 990m,
            CurrencyCode: "USD",
            TrialDays: 14,
            IsPublic: true,
            IsActive: true,
            SortOrder: 4,
            MaxCampuses: 2,
            MaxUsers: 100,
            MaxStudents: 1000,
            MaxFaculty: 50,
            MaxStorageMb: 1024,
            Features: [SaasFeatures.MultiCampus, "non_existent_feature"]));

        result.IsValid.ShouldBeFalse();
    }

    [Fact]
    public void AddApplication_ShouldRegisterTenancyModuleDescriptor()
    {
        var services = new ServiceCollection();
        services.AddApplication();

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IModuleRegistry>();

        registry.GetRegisteredModules().ShouldContain(m => m.Key == "tenancy" && m.SchemaName == "tenancy");
    }
}
