using CollegeERP.Application.Common.Models;
using CollegeERP.Application.System.Dtos;

namespace CollegeERP.Application.Abstractions;

public interface ISystemStatusService
{
    Task<SystemStatusDto> GetStatusAsync(CancellationToken cancellationToken = default);
    Task<SystemHealthDto> GetHealthAsync(CancellationToken cancellationToken = default);
    Task<PagedResponse<AuditLogDto>> GetAuditLogsAsync(PagedRequest request, CancellationToken cancellationToken = default);
}
