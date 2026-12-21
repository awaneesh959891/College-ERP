using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.SaasPlatform.Abstractions;
using CollegeERP.Application.SaasPlatform.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/saas/commercial")]
[Produces("application/json", "application/problem+json")]
public sealed class SaasTenantCommercialController(ISaasCommercialService commercialService) : ControllerBase
{
    [HttpPost("subscription/change-plan")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<SubscriptionPlanChangeResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SubscriptionPlanChangeResultDto>> ChangePlan(
        [FromBody] ChangeSubscriptionPlanRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.UpgradeOrDowngradePlanAsync(request, cancellationToken));

    [HttpPost("subscription/renew")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<SubscriptionInvoiceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SubscriptionInvoiceDto>> Renew(
        [FromBody] RenewSubscriptionRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.RenewSubscriptionAsync(request, cancellationToken));

    [HttpGet("invoices")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<IReadOnlyList<SubscriptionInvoiceDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubscriptionInvoiceDto>>> GetInvoices(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetInvoicesAsync(collegeId, cancellationToken));

    [HttpPost("invoices")]
    [HasPermission(Permissions.SaasPlatform.PlatformManage)]
    [ProducesResponseType<SubscriptionInvoiceDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SubscriptionInvoiceDto>> CreateManualInvoice(
        [FromBody] CreateManualInvoiceRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await commercialService.CreateManualInvoiceAsync(request, cancellationToken));

    [HttpPost("invoices/{invoiceId:guid}/pay")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<SubscriptionInvoiceDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SubscriptionInvoiceDto>> MarkInvoicePaid(
        Guid invoiceId,
        [FromBody] PayInvoiceRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.MarkInvoicePaidAsync(invoiceId, request, cancellationToken));

    [HttpGet("metering")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<TenantMeteringSummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantMeteringSummaryDto>> GetMetering(
        [FromQuery] Guid? collegeId,
        [FromQuery] string? periodKey,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetMeteringSummaryAsync(collegeId, periodKey, cancellationToken));

    [HttpPost("metering/record")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<UsageMetricPointDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<UsageMetricPointDto>> RecordMetering(
        [FromBody] RecordUsageMetricRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await commercialService.RecordUsageMetricAsync(request, cancellationToken));

    [HttpGet("onboarding/tasks")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<IReadOnlyList<TenantOnboardingTaskDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantOnboardingTaskDto>>> GetOnboardingTasks(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetOnboardingTasksAsync(collegeId, cancellationToken));

    [HttpPost("onboarding/automate")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<OnboardingAutomationResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<OnboardingAutomationResultDto>> AutomateOnboarding(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.RunOnboardingAutomationAsync(collegeId, cancellationToken));

    [HttpGet("domains")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<IReadOnlyList<TenantCustomDomainDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantCustomDomainDto>>> GetDomains(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetCustomDomainsAsync(collegeId, cancellationToken));

    [HttpPost("domains")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<TenantCustomDomainDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TenantCustomDomainDto>> AddDomain(
        [FromBody] AddCustomDomainRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await commercialService.AddCustomDomainAsync(request, cancellationToken));

    [HttpPost("domains/{domainId:guid}/verify")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<TenantCustomDomainDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantCustomDomainDto>> VerifyDomain(
        Guid domainId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.VerifyCustomDomainAsync(domainId, collegeId, cancellationToken));

    [HttpDelete("domains/{domainId:guid}")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteDomain(
        Guid domainId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
    {
        await commercialService.DeleteCustomDomainAsync(domainId, collegeId, cancellationToken);
        return NoContent();
    }

    [HttpGet("white-label")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<TenantWhiteLabelProfileDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantWhiteLabelProfileDto>> GetWhiteLabel(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetWhiteLabelProfileAsync(collegeId, cancellationToken));

    [HttpPut("white-label")]
    [HasPermission(Permissions.SaasPlatform.BillingManage)]
    [ProducesResponseType<TenantWhiteLabelProfileDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantWhiteLabelProfileDto>> UpdateWhiteLabel(
        [FromBody] UpdateWhiteLabelRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.UpdateWhiteLabelProfileAsync(request, cancellationToken));

    [HttpGet("integrations")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<IReadOnlyList<TenantIntegrationDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantIntegrationDto>>> GetIntegrations(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetIntegrationsAsync(collegeId, cancellationToken));

    [HttpPut("integrations")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<TenantIntegrationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantIntegrationDto>> UpsertIntegration(
        [FromBody] UpsertTenantIntegrationRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.UpsertIntegrationAsync(request, cancellationToken));

    [HttpPost("integrations/{integrationId:guid}/verify")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<TenantIntegrationDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantIntegrationDto>> VerifyIntegration(
        Guid integrationId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.VerifyIntegrationAsync(integrationId, collegeId, cancellationToken));

    [HttpGet("webhooks")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<IReadOnlyList<TenantWebhookDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantWebhookDto>>> GetWebhooks(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetWebhooksAsync(collegeId, cancellationToken));

    [HttpPost("webhooks")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<CreatedWebhookResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CreatedWebhookResponse>> CreateWebhook(
        [FromBody] UpsertWebhookRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await commercialService.CreateWebhookAsync(request, cancellationToken));

    [HttpPost("webhooks/{webhookId:guid}/test")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<TenantWebhookDeliveryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantWebhookDeliveryDto>> DispatchWebhookTest(
        Guid webhookId,
        [FromBody] DispatchWebhookTestRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.DispatchWebhookTestAsync(webhookId, request, cancellationToken));

    [HttpGet("webhooks/{webhookId:guid}/deliveries")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<IReadOnlyList<TenantWebhookDeliveryDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantWebhookDeliveryDto>>> GetWebhookDeliveries(
        Guid webhookId,
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetWebhookDeliveriesAsync(webhookId, collegeId, cancellationToken));

    [HttpGet("api-keys")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<IReadOnlyList<TenantApiKeyDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TenantApiKeyDto>>> GetApiKeys(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.GetApiKeysAsync(collegeId, cancellationToken));

    [HttpPost("api-keys")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<CreatedApiKeyResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CreatedApiKeyResponse>> CreateApiKey(
        [FromBody] CreateApiKeyRequest request,
        CancellationToken cancellationToken = default)
        => Created(string.Empty, await commercialService.CreateApiKeyAsync(request, cancellationToken));

    [HttpPost("api-keys/{apiKeyId:guid}/revoke")]
    [HasPermission(Permissions.SaasPlatform.DeveloperManage)]
    [ProducesResponseType<TenantApiKeyDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantApiKeyDto>> RevokeApiKey(
        Guid apiKeyId,
        [FromBody] RevokeApiKeyRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await commercialService.RevokeApiKeyAsync(apiKeyId, request, cancellationToken));

    [HttpPost("api-keys/verify")]
    [AllowAnonymous]
    [ProducesResponseType<ApiKeyVerificationResultDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiKeyVerificationResultDto>> VerifyApiKey(
        [FromBody] VerifyApiKeyRequest request,
        CancellationToken cancellationToken = default)
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        return Ok(await commercialService.VerifyApiKeyAsync(request, ip, cancellationToken));
    }
}
