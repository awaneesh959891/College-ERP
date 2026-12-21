using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Models;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Identity.Dtos;
using CollegeERP.Application.System.Dtos;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Identity.Services;

public sealed class SecurityAuditService(
    CollegeErpDbContext dbContext,
    ICurrentTenantService currentTenantService) : ISecurityAuditService
{
    public async Task<PagedResponse<LoginHistoryDto>> GetLoginHistoryAsync(
        LoginHistoryFilterRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.LoginHistory.AsNoTracking();

        if (!currentTenantService.IsPlatformScope)
        {
            query = query.Where(h => h.TenantId == currentTenantService.TenantId);
        }

        if (request.Succeeded.HasValue)
        {
            query = query.Where(h => h.Succeeded == request.Succeeded.Value);
        }

        if (request.SuspiciousOnly == true)
        {
            query = query.Where(h => h.IsSuspicious);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(h =>
                h.Email.Contains(term) ||
                h.IpAddress.Contains(term) ||
                (h.FailureReason != null && h.FailureReason.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var descending = !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() switch
        {
            "email" => descending ? query.OrderByDescending(h => h.Email) : query.OrderBy(h => h.Email),
            "succeeded" => descending ? query.OrderByDescending(h => h.Succeeded) : query.OrderBy(h => h.Succeeded),
            _ => descending ? query.OrderByDescending(h => h.OccurredAtUtc) : query.OrderBy(h => h.OccurredAtUtc)
        };

        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(h => new LoginHistoryDto(
                h.Id,
                h.UserId,
                h.TenantId,
                h.Email,
                h.Succeeded,
                h.FailureReason,
                h.IpAddress,
                h.UserAgent,
                h.IsSuspicious,
                h.SuspiciousReason,
                h.CorrelationId,
                h.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResponse<LoginHistoryDto>(items, request.PageNumber, request.PageSize, total);
    }

    public async Task<PagedResponse<AuditLogDto>> GetSecurityAuditLogsAsync(
        PagedRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.AuditLogs.AsNoTracking();

        if (!currentTenantService.IsPlatformScope)
        {
            query = query.Where(a => a.TenantId == currentTenantService.TenantId);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim();
            query = query.Where(a =>
                a.ActorId.Contains(term) ||
                a.Action.Contains(term) ||
                a.EntityName.Contains(term) ||
                (a.CorrelationId != null && a.CorrelationId.Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);

        var descending = !string.Equals(request.SortDirection, "asc", StringComparison.OrdinalIgnoreCase);
        query = request.SortBy?.ToLowerInvariant() switch
        {
            "action" => descending ? query.OrderByDescending(a => a.Action) : query.OrderBy(a => a.Action),
            "actorid" => descending ? query.OrderByDescending(a => a.ActorId) : query.OrderBy(a => a.ActorId),
            _ => descending ? query.OrderByDescending(a => a.OccurredAtUtc) : query.OrderBy(a => a.OccurredAtUtc)
        };

        var items = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(a => new AuditLogDto(
                a.Id,
                a.TenantId,
                a.ActorId,
                a.Action,
                a.EntityName,
                a.EntityId,
                a.CorrelationId,
                a.OccurredAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResponse<AuditLogDto>(items, request.PageNumber, request.PageSize, total);
    }
}
