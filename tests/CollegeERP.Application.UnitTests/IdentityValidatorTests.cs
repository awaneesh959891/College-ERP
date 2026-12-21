using CollegeERP.Application;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.Identity.Validators;
using CollegeERP.Domain.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests;

public sealed class IdentityValidatorTests
{
    [Fact]
    public void BootstrapAdminValidator_ShouldEnforceStrongPasswordPolicy()
    {
        var validator = new BootstrapAdminRequestValidator();
        var weak = new BootstrapAdminRequest("admin@college.edu", "Jane", "Doe", "weakpass");
        var strong = new BootstrapAdminRequest("admin@college.edu", "Jane", "Doe", "StrongPass!2026");

        validator.Validate(weak).IsValid.ShouldBeFalse();
        validator.Validate(strong).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ChangePasswordValidator_ShouldRejectSamePasswordAsCurrent()
    {
        var validator = new ChangePasswordRequestValidator();
        var req = new ChangePasswordRequest("SamePass!2026", "SamePass!2026");

        validator.Validate(req).IsValid.ShouldBeFalse();
    }

    [Fact]
    public void CreateRoleValidator_ShouldRejectInvalidCharacters()
    {
        var validator = new CreateRoleRequestValidator();
        var invalid = new CreateRoleRequest("Bad/Role*", "desc", RoleScope.Tenant);
        var valid = new CreateRoleRequest("Exam Coordinator", "Manages exams", RoleScope.Tenant);

        validator.Validate(invalid).IsValid.ShouldBeFalse();
        validator.Validate(valid).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void AssignUserRolesValidator_ShouldRequireAtLeastOneRole()
    {
        var validator = new AssignUserRolesRequestValidator();

        validator.Validate(new AssignUserRolesRequest([])).IsValid.ShouldBeFalse();
        validator.Validate(new AssignUserRolesRequest([Guid.NewGuid()])).IsValid.ShouldBeTrue();
    }

    [Fact]
    public void AddApplication_ShouldRegisterIdentityModuleDescriptor()
    {
        var services = new ServiceCollection();
        services.AddApplication();

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IModuleRegistry>();

        registry.GetRegisteredModules().ShouldContain(m => m.Key == "identity" && m.SchemaName == "identity");
    }
}
