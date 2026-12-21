using CollegeERP.Application;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Common.Validation;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Application.System.Validators;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Xunit;

namespace CollegeERP.Application.UnitTests;

public sealed class ValidatorAndPaginationTests
{
    [Fact]
    public void PagedRequestValidator_ShouldRejectOutOfRangeValues()
    {
        var validator = new PagedRequestValidator();
        var request = new PagedRequest
        {
            PageNumber = 0,
            PageSize = 500,
            SortDirection = "invalid"
        };

        var result = validator.Validate(request);

        result.IsValid.ShouldBeFalse();
        result.Errors.Count.ShouldBe(3);
    }

    [Fact]
    public void ValidationProbeRequestValidator_ShouldAcceptValidPayload()
    {
        var validator = new ValidationProbeRequestValidator();
        var request = new ValidationProbeRequest("smoke-probe_01", "architect@collegeerp.edu", 2);

        var result = validator.Validate(request);

        result.IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ValidationProbeRequestValidator_ShouldRejectInvalidPayload()
    {
        var validator = new ValidationProbeRequestValidator();
        var request = new ValidationProbeRequest("x!", "not-an-email", 99);

        var result = validator.Validate(request);

        result.IsValid.ShouldBeFalse();
        result.Errors.ShouldContain(e => e.PropertyName == nameof(ValidationProbeRequest.CorrelationTag));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(ValidationProbeRequest.SampleEmail));
        result.Errors.ShouldContain(e => e.PropertyName == nameof(ValidationProbeRequest.Priority));
    }

    [Fact]
    public void PagedResponse_ShouldCalculateTotalPagesAndNavigationFlags()
    {
        var response = new PagedResponse<string>(["a", "b"], pageNumber: 2, pageSize: 2, totalCount: 5);

        response.TotalPages.ShouldBe(3);
        response.HasPreviousPage.ShouldBeTrue();
        response.HasNextPage.ShouldBeTrue();
    }

    [Fact]
    public void AddApplication_ShouldRegisterPlatformModuleDescriptor()
    {
        var services = new ServiceCollection();
        services.AddApplication();

        using var provider = services.BuildServiceProvider();
        var registry = provider.GetRequiredService<IModuleRegistry>();

        registry.GetRegisteredModules().ShouldContain(m => m.Key == "platform" && m.IsEnabled);
    }
}
