using CollegeERP.Application.SaasPlatform.Dtos;
using CollegeERP.Application.SaasPlatform.Validators;
using Xunit;

namespace CollegeERP.Application.UnitTests.SaasPlatform;

public sealed class SaasPlatformValidatorTests
{
    [Fact]
    public void DomainAndWebhookValidators_RejectInvalidHostsAndNonHttpsTargets()
    {
        var domainValidator = new AddCustomDomainRequestValidator();
        Assert.True(domainValidator.Validate(new AddCustomDomainRequest(null, "erp.northstar.edu", "DNS_TXT", true)).IsValid);
        Assert.False(domainValidator.Validate(new AddCustomDomainRequest(null, "not a valid domain!", "DNS_TXT", true)).IsValid);

        var webhookValidator = new UpsertWebhookRequestValidator();
        Assert.True(webhookValidator.Validate(new UpsertWebhookRequest(null, "Billing Hook", "https://hooks.college.edu/ingest", "invoice.paid", true, 3)).IsValid);
        Assert.False(webhookValidator.Validate(new UpsertWebhookRequest(null, "Insecure", "http://external-site.com/hook", "invoice.paid", true, 3)).IsValid);
    }

    [Fact]
    public void ApiKeyAndFeatureFlagValidators_CheckRangesAndRequiredFields()
    {
        var keyValidator = new CreateApiKeyRequestValidator();
        Assert.True(keyValidator.Validate(new CreateApiKeyRequest(null, "ETL Sync", "students.read", 120, 90)).IsValid);
        Assert.False(keyValidator.Validate(new CreateApiKeyRequest(null, "TooFast", "students.read", 2, 90)).IsValid);

        var flagValidator = new UpsertPlatformFeatureFlagRequestValidator();
        Assert.True(flagValidator.Validate(new UpsertPlatformFeatureFlagRequest("new_ui", "New UI", "Refreshed workspace", "UX", true, 25, null, null, null)).IsValid);
        Assert.False(flagValidator.Validate(new UpsertPlatformFeatureFlagRequest("bad", "Bad Rollout", "Invalid %", "UX", true, 150, null, null, null)).IsValid);
    }
}
