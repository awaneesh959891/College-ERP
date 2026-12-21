using CollegeERP.Application.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CollegeERP.Api.Authorization;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequiresFeatureAttribute(string featureKey) : Attribute, IAsyncActionFilter
{
    public string FeatureKey { get; } = featureKey;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var currentTenant = context.HttpContext.RequestServices.GetRequiredService<ICurrentTenantService>();
        if (!currentTenant.IsPlatformScope && currentTenant.TenantId is { } tenantId)
        {
            var featureService = context.HttpContext.RequestServices.GetRequiredService<ITenantFeatureService>();
            await featureService.EnsureFeatureEnabledAsync(tenantId, FeatureKey, context.HttpContext.RequestAborted);
        }

        await next();
    }
}
