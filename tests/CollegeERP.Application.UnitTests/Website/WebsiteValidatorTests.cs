using CollegeERP.Application.Website.Dtos;
using CollegeERP.Application.Website.Validators;
using CollegeERP.Domain.Website;
using Xunit;

namespace CollegeERP.Application.UnitTests.Website;

public sealed class WebsiteValidatorTests
{
    [Fact]
    public void SiteConfigValidator_RejectsUnsafeUrlsAndInvalidHexColors()
    {
        var validator = new UpdateWebsiteSiteConfigRequestValidator();
        var bad = new UpdateWebsiteSiteConfigRequest(
            null,
            "Site Title",
            "Tagline",
            "Badge",
            "Headline",
            "Subheadline",
            "Apply",
            "javascript:alert(1)",
            "Explore",
            "#courses",
            null,
            "About summary",
            "Vision",
            "Mission",
            null,
            null,
            "blue",
            "#0ea5e9",
            "#10b981",
            "Inter",
            true,
            null,
            null,
            null,
            null,
            null,
            "[]",
            "{page} • {site}",
            "Description",
            "keywords",
            null,
            null,
            true);

        var res = validator.Validate(bad);
        Assert.False(res.IsValid);
        Assert.Contains(res.Errors, e => e.PropertyName == nameof(UpdateWebsiteSiteConfigRequest.HeroCtaUrl));
        Assert.Contains(res.Errors, e => e.PropertyName == nameof(UpdateWebsiteSiteConfigRequest.PrimaryColor));
    }

    [Fact]
    public void ContactAndWorkflowValidators_ValidateInputsAccurately()
    {
        var contactValidator = new SubmitContactFormRequestValidator();
        var validContact = new SubmitContactFormRequest(
            "Rohan Verma",
            "rohan@example.edu",
            null,
            "Campus Tour",
            "Mechanical Engineering",
            "We would like to book a weekend campus tour next month.");
        Assert.True(contactValidator.Validate(validContact).IsValid);

        var shortMessage = validContact with { Message = "Hi" };
        Assert.False(contactValidator.Validate(shortMessage).IsValid);

        var workflowValidator = new ContentWorkflowTransitionRequestValidator();
        Assert.True(workflowValidator.Validate(new ContentWorkflowTransitionRequest(null, "Publish", null)).IsValid);
        Assert.False(workflowValidator.Validate(new ContentWorkflowTransitionRequest(null, "ForceDelete", null)).IsValid);

        var navValidator = new UpsertWebsiteNavigationRequestValidator();
        Assert.True(navValidator.Validate(new UpsertWebsiteNavigationRequest(null, WebsiteNavLocation.Header, "Faculty", "#faculty", false, false, 1, true, null)).IsValid);
        Assert.False(navValidator.Validate(new UpsertWebsiteNavigationRequest(null, WebsiteNavLocation.Header, "XSS", "javascript:void(0)", true, false, 1, true, null)).IsValid);
    }
}
