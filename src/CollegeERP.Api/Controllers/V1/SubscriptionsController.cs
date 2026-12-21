using Asp.Versioning;
using CollegeERP.Api.Authorization;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CollegeERP.Api.Controllers.V1;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/subscriptions")]
[Produces("application/json", "application/problem+json")]
public sealed class SubscriptionsController(
    ISubscriptionManagementService subscriptionService) : ControllerBase
{
    [HttpGet("plans/public")]
    [AllowAnonymous]
    [ProducesResponseType<IReadOnlyList<SubscriptionPlanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubscriptionPlanDto>>> GetPublicPlans(CancellationToken cancellationToken)
        => Ok(await subscriptionService.GetPlansAsync(publicOnly: true, cancellationToken));

    [HttpGet("plans")]
    [Authorize]
    [HasPermission(Permissions.Subscriptions.Read)]
    [ProducesResponseType<IReadOnlyList<SubscriptionPlanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SubscriptionPlanDto>>> GetPlans(CancellationToken cancellationToken)
        => Ok(await subscriptionService.GetPlansAsync(publicOnly: false, cancellationToken));

    [HttpPost("plans")]
    [Authorize]
    [HasPermission(Permissions.Subscriptions.Manage)]
    [ProducesResponseType<SubscriptionPlanDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SubscriptionPlanDto>> CreatePlan(
        [FromBody] CreateSubscriptionPlanRequest request,
        CancellationToken cancellationToken)
    {
        var created = await subscriptionService.CreatePlanAsync(request, cancellationToken);
        return Created(string.Empty, created);
    }

    [HttpPut("plans/{planId:guid}")]
    [Authorize]
    [HasPermission(Permissions.Subscriptions.Manage)]
    [ProducesResponseType<SubscriptionPlanDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SubscriptionPlanDto>> UpdatePlan(
        Guid planId,
        [FromBody] UpdateSubscriptionPlanRequest request,
        CancellationToken cancellationToken)
        => Ok(await subscriptionService.UpdatePlanAsync(planId, request, cancellationToken));

    [HttpGet("features")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<SaasFeatureDefinitionDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<SaasFeatureDefinitionDto>>> GetFeatureCatalog(CancellationToken cancellationToken)
        => Ok(await subscriptionService.GetFeatureCatalogAsync(cancellationToken));

    [HttpGet("entitlements")]
    [Authorize]
    [ProducesResponseType<TenantEntitlementsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<TenantEntitlementsDto>> GetEffectiveEntitlements(
        [FromQuery] Guid? collegeId,
        CancellationToken cancellationToken)
        => Ok(await subscriptionService.GetEffectiveEntitlementsAsync(collegeId, cancellationToken));

    [HttpGet("colleges/{collegeId:guid}")]
    [Authorize]
    [ProducesResponseType<CollegeSubscriptionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeSubscriptionDto>> GetCollegeSubscription(
        Guid collegeId,
        CancellationToken cancellationToken)
    {
        var userPerms = User.FindAll("perm").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!userPerms.Contains(Permissions.Subscriptions.Read) && !userPerms.Contains(Permissions.Tenant.ProfileRead))
        {
            throw new CollegeERP.Application.Common.Exceptions.ForbiddenAccessException();
        }

        return Ok(await subscriptionService.GetCollegeSubscriptionAsync(collegeId, cancellationToken));
    }

    [HttpPut("colleges/{collegeId:guid}/plan")]
    [Authorize]
    [HasPermission(Permissions.Subscriptions.Manage)]
    [ProducesResponseType<CollegeSubscriptionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeSubscriptionDto>> AssignOrChangePlan(
        Guid collegeId,
        [FromBody] AssignSubscriptionRequest request,
        CancellationToken cancellationToken)
        => Ok(await subscriptionService.AssignOrChangePlanAsync(collegeId, request, cancellationToken));

    [HttpPost("colleges/{collegeId:guid}/lifecycle")]
    [Authorize]
    [HasPermission(Permissions.Subscriptions.Manage)]
    [ProducesResponseType<CollegeSubscriptionDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollegeSubscriptionDto>> TransitionLifecycle(
        Guid collegeId,
        [FromBody] SubscriptionLifecycleRequest request,
        CancellationToken cancellationToken)
        => Ok(await subscriptionService.TransitionLifecycleAsync(collegeId, request, cancellationToken));

    [HttpGet("colleges/{collegeId:guid}/features")]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<CollegeFeatureOverrideDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CollegeFeatureOverrideDto>>> GetFeatureOverrides(
        Guid collegeId,
        CancellationToken cancellationToken)
    {
        var userPerms = User.FindAll("perm").Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!userPerms.Contains(Permissions.Subscriptions.Read) && !userPerms.Contains(Permissions.Tenant.ProfileRead))
        {
            throw new CollegeERP.Application.Common.Exceptions.ForbiddenAccessException();
        }

        return Ok(await subscriptionService.GetFeatureOverridesAsync(collegeId, cancellationToken));
    }

    [HttpPut("colleges/{collegeId:guid}/features")]
    [Authorize]
    [HasPermission(Permissions.Subscriptions.Manage)]
    [ProducesResponseType<IReadOnlyList<CollegeFeatureOverrideDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CollegeFeatureOverrideDto>>> SetFeatureOverrides(
        Guid collegeId,
        [FromBody] SetFeatureOverridesRequest request,
        CancellationToken cancellationToken)
        => Ok(await subscriptionService.SetFeatureOverridesAsync(collegeId, request, cancellationToken));
}
