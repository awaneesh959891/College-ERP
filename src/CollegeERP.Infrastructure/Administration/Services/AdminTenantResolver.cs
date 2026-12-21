using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using CollegeERP.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Administration.Services;

public sealed class AdminTenantResolver(
    CollegeErpDbContext dbContext,
    ICurrentTenantService currentTenantService,
    ITenantAccessGuard tenantAccessGuard,
    ITenantExecutionScope tenantExecutionScope,
    IHttpContextAccessor? httpContextAccessor = null)
{
    public const string TargetCollegeHeaderName = CurrentTenantService.TargetCollegeHeaderName;

    public async Task<Guid> ResolveTargetTenantIdAsync(
        Guid? requestedCollegeId,
        bool allowFirstActiveFallbackForPlatformRead = false,
        CancellationToken cancellationToken = default) =>
        await ResolveInternalAsync(requestedCollegeId, allowFirstActiveFallbackForPlatformRead, throwWhenNoCollegesExist: true, cancellationToken)
        ?? throw new ValidationException(new Dictionary<string, string[]>
        {
            ["collegeId"] = ["Select or specify a target CollegeId for platform administration."]
        });

    public Task<Guid?> TryResolveTargetTenantIdAsync(
        Guid? requestedCollegeId,
        bool allowFirstActiveFallbackForPlatformRead = false,
        CancellationToken cancellationToken = default) =>
        ResolveInternalAsync(requestedCollegeId, allowFirstActiveFallbackForPlatformRead, throwWhenNoCollegesExist: false, cancellationToken);

    private async Task<Guid?> ResolveInternalAsync(
        Guid? requestedCollegeId,
        bool allowFirstActiveFallbackForPlatformRead,
        bool throwWhenNoCollegesExist,
        CancellationToken cancellationToken)
    {
        Guid? headerCollegeId = (currentTenantService as CurrentTenantService)?.RequestedTargetCollegeIdHeader;
        if (!headerCollegeId.HasValue &&
            httpContextAccessor?.HttpContext?.Request.Headers.TryGetValue(TargetCollegeHeaderName, out var rawHeader) == true &&
            Guid.TryParse(rawHeader.ToString().Trim(), out var parsedHeader) &&
            parsedHeader != Guid.Empty)
        {
            headerCollegeId = parsedHeader;
        }

        if (currentTenantService.TenantId is { } activeTenantId)
        {
            if (headerCollegeId.HasValue && headerCollegeId.Value != activeTenantId)
            {
                tenantAccessGuard.EnsureTenantAccess(headerCollegeId.Value);
            }

            if (requestedCollegeId.HasValue && requestedCollegeId.Value != activeTenantId)
            {
                throw new TenantIsolationException(
                    $"Tenant '{activeTenantId}' cannot specify or access college '{requestedCollegeId.Value}'.");
            }

            return activeTenantId;
        }

        if (!currentTenantService.IsPlatformScope)
        {
            throw new TenantIsolationException("Authenticated tenant or platform administrator context is required.");
        }

        var effectiveCollegeId = requestedCollegeId is { } explicitId && explicitId != Guid.Empty
            ? explicitId
            : headerCollegeId;

        if (effectiveCollegeId is { } resolvedId)
        {
            tenantAccessGuard.EnsureTenantAccess(resolvedId);
            var exists = await dbContext.Colleges
                .IgnoreQueryFilters()
                .AnyAsync(c => !c.IsDeleted && c.Id == resolvedId, cancellationToken);
            if (!exists)
            {
                throw new NotFoundException(nameof(College), resolvedId);
            }

            return resolvedId;
        }

        if (allowFirstActiveFallbackForPlatformRead)
        {
            var firstCollegeId = await dbContext.Colleges
                .IgnoreQueryFilters()
                .Where(c => !c.IsDeleted)
                .OrderByDescending(c => c.Status == CollegeStatus.Active)
                .ThenByDescending(c => dbContext.Students.IgnoreQueryFilters().Count(s => s.TenantId == c.Id && !s.IsDeleted))
                .ThenBy(c => c.CreatedAtUtc)
                .Select(c => c.Id)
                .FirstOrDefaultAsync(cancellationToken);

            if (firstCollegeId != Guid.Empty)
            {
                return firstCollegeId;
            }
        }

        if (!throwWhenNoCollegesExist)
        {
            return null;
        }

        throw new ValidationException(new Dictionary<string, string[]>
        {
            ["collegeId"] = ["Select or specify a target CollegeId for platform administration."]
        });
    }

    public IDisposable BeginScopeIfPlatform(Guid targetTenantId) =>
        tenantExecutionScope.BeginTenantScope(targetTenantId);
}
