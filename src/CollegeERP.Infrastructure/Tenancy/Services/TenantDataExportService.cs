using System.IO.Compression;
using System.Text;
using System.Text.Json;
using CollegeERP.Application.Abstractions;
using CollegeERP.Application.Common.Exceptions;
using CollegeERP.Application.Identity.Abstractions;
using CollegeERP.Application.Tenancy.Abstractions;
using CollegeERP.Application.Tenancy.Dtos;
using CollegeERP.Domain.Platform;
using CollegeERP.Domain.Tenancy;
using CollegeERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollegeERP.Infrastructure.Tenancy.Services;

public sealed class TenantDataExportService(
    CollegeErpDbContext dbContext,
    ITenantAccessGuard tenantAccessGuard,
    ITenantExecutionScope tenantExecutionScope,
    ITenantFileStorageService fileStorageService,
    ITenantFeatureService featureService,
    ICurrentUserService currentUserService,
    IDateTimeProvider dateTimeProvider,
    ISecurityAuditLogger auditLogger) : ITenantDataExportService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public async Task<IReadOnlyList<TenantDataExportDto>> GetExportsAsync(
        Guid collegeId,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        var rows = await dbContext.TenantDataExportRequests
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(e => !e.IsDeleted && e.TenantId == collegeId)
            .OrderByDescending(e => e.CreatedAtUtc)
            .Take(25)
            .ToListAsync(cancellationToken);

        return rows.Select(MapDto).ToList();
    }

    public async Task<TenantDataExportDto> RequestExportAsync(
        Guid collegeId,
        CreateTenantDataExportRequest request,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);
        await featureService.EnsureFeatureEnabledAsync(collegeId, SaasFeatures.DataExport, cancellationToken);

        var college = await dbContext.Colleges
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => !c.IsDeleted && c.Id == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(College), collegeId);

        var now = dateTimeProvider.UtcNow;
        var requesterId = Guid.TryParse(currentUserService.UserId, out var parsed) ? parsed : Guid.Empty;
        var requesterEmail = currentUserService.Email ?? "system@collegeerp.local";

        using var _ = tenantExecutionScope.BeginTenantScope(college.Id, college.Slug);

        var export = TenantDataExportRequest.Create(
            college.Id,
            requesterId,
            requesterEmail,
            request.IncludeSectionsCsv ?? "all");

        export.MarkProcessing();
        dbContext.TenantDataExportRequests.Add(export);
        await dbContext.SaveChangesAsync(cancellationToken);

        try
        {
            var campuses = await dbContext.Campuses
                .AsNoTracking()
                .Where(c => c.TenantId == college.Id)
                .ToListAsync(cancellationToken);

            var subscription = await dbContext.CollegeSubscriptions
                .AsNoTracking()
                .Where(s => s.TenantId == college.Id)
                .ToListAsync(cancellationToken);

            var settings = await dbContext.CollegeSettings
                .AsNoTracking()
                .Where(s => s.TenantId == college.Id)
                .Select(s => new
                {
                    s.Category,
                    s.Key,
                    Value = s.IsSecret ? "[REDACTED]" : s.Value,
                    s.ValueType,
                    s.IsSecret
                })
                .ToListAsync(cancellationToken);

            var users = await dbContext.Users
                .AsNoTracking()
                .Where(u => u.TenantId == college.Id && !u.IsDeleted)
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.FirstName,
                    u.LastName,
                    u.JobTitle,
                    u.IsActive,
                    u.EmailConfirmed,
                    u.TwoFactorEnabled,
                    u.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);

            var roles = await dbContext.Roles
                .AsNoTracking()
                .Where(r => r.TenantId == college.Id)
                .Select(r => new { r.Id, r.Name, r.Description, r.Scope, r.IsSystemRole })
                .ToListAsync(cancellationToken);

            var audits = await dbContext.AuditLogs
                .AsNoTracking()
                .Where(a => a.TenantId == college.Id)
                .OrderByDescending(a => a.OccurredAtUtc)
                .Take(500)
                .Select(a => new { a.Id, a.ActorId, a.Action, a.EntityName, a.EntityId, a.OccurredAtUtc })
                .ToListAsync(cancellationToken);

            await using var memoryStream = new MemoryStream();
            using (var zip = new ZipArchive(memoryStream, ZipArchiveMode.Create, leaveOpen: true))
            {
                await WriteJsonEntryAsync(zip, "manifest.json", new
                {
                    ExportId = export.Id,
                    TenantId = college.Id,
                    CollegeCode = college.Code,
                    CollegeSlug = college.Slug,
                    GeneratedAtUtc = now,
                    GeneratedBy = requesterEmail
                }, cancellationToken);

                await WriteJsonEntryAsync(zip, "college-profile.json", college, cancellationToken);
                await WriteJsonEntryAsync(zip, "campuses.json", campuses, cancellationToken);
                await WriteJsonEntryAsync(zip, "subscriptions.json", subscription, cancellationToken);
                await WriteJsonEntryAsync(zip, "settings.json", settings, cancellationToken);
                await WriteJsonEntryAsync(zip, "users.json", users, cancellationToken);
                await WriteJsonEntryAsync(zip, "roles.json", roles, cancellationToken);
                await WriteJsonEntryAsync(zip, "audit-logs.json", audits, cancellationToken);
            }

            memoryStream.Position = 0;
            var fileName = $"{college.Slug}-export-{now:yyyyMMddHHmmss}.zip";
            var stored = await fileStorageService.SaveAsync(
                college.Id,
                "exports",
                fileName,
                "application/zip",
                memoryStream,
                cancellationToken);

            export.MarkCompleted(
                stored.StorageKey,
                fileName,
                stored.SizeBytes,
                now,
                now.AddDays(7));

            dbContext.OutboxMessages.Add(OutboxMessage.Create(
                college.Id,
                "TenantDataExportCompleted",
                JsonSerializer.Serialize(new { ExportId = export.Id, CollegeId = college.Id, fileName, stored.SizeBytes }),
                now));

            await dbContext.SaveChangesAsync(cancellationToken);

            await auditLogger.LogAsync(
                "TENANT_DATA_EXPORTED",
                nameof(TenantDataExportRequest),
                export.Id.ToString(),
                new { fileName, stored.SizeBytes },
                college.Id,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            export.MarkFailed(ex.Message);
            await dbContext.SaveChangesAsync(cancellationToken);
            throw;
        }

        return MapDto(export);
    }

    public async Task<TenantFileStreamResult> DownloadExportAsync(
        Guid collegeId,
        Guid exportId,
        CancellationToken cancellationToken = default)
    {
        tenantAccessGuard.EnsureTenantAccess(collegeId);

        var export = await dbContext.TenantDataExportRequests
            .IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(e => !e.IsDeleted && e.Id == exportId && e.TenantId == collegeId, cancellationToken)
            ?? throw new NotFoundException(nameof(TenantDataExportRequest), exportId);

        if (export.Status != DataExportStatus.Completed || string.IsNullOrWhiteSpace(export.StorageKey))
        {
            throw new ConflictException("Data export archive is not ready for download.");
        }

        var streamResult = await fileStorageService.OpenReadAsync(collegeId, export.StorageKey, cancellationToken);
        return streamResult with
        {
            FileName = export.FileName ?? streamResult.FileName,
            ContentType = "application/zip"
        };
    }

    private static async Task WriteJsonEntryAsync<T>(
        ZipArchive zip,
        string entryName,
        T payload,
        CancellationToken cancellationToken)
    {
        var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
        await using var entryStream = entry.Open();
        var json = JsonSerializer.Serialize(payload, JsonOptions);
        var bytes = Encoding.UTF8.GetBytes(json);
        await entryStream.WriteAsync(bytes, cancellationToken);
    }

    private static TenantDataExportDto MapDto(TenantDataExportRequest e) => new(
        e.Id,
        e.TenantId,
        e.RequestedByEmail,
        e.Status,
        e.Format,
        e.IncludeSectionsCsv,
        e.FileName,
        e.FileSizeBytes,
        e.CreatedAtUtc,
        e.CompletedAtUtc,
        e.ExpiresAtUtc,
        e.FailureReason);
}
