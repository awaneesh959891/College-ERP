using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Tenancy;

public sealed class TenantDataExportRequest : AuditableEntity<Guid>, ITenantEntity
{
    private TenantDataExportRequest()
    {
    }

    public Guid TenantId { get; private set; }
    public Guid RequestedByUserId { get; private set; }
    public string RequestedByEmail { get; private set; } = string.Empty;
    public DataExportStatus Status { get; private set; } = DataExportStatus.Pending;
    public string Format { get; private set; } = "zip-json";
    public string IncludeSectionsCsv { get; private set; } = "all";
    public string? StorageKey { get; private set; }
    public string? FileName { get; private set; }
    public long? FileSizeBytes { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public DateTimeOffset? ExpiresAtUtc { get; private set; }
    public string? FailureReason { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static TenantDataExportRequest Create(
        Guid tenantId,
        Guid requestedByUserId,
        string requestedByEmail,
        string includeSectionsCsv)
    {
        return new TenantDataExportRequest
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RequestedByUserId = requestedByUserId,
            RequestedByEmail = requestedByEmail.Trim().ToLowerInvariant(),
            Status = DataExportStatus.Pending,
            Format = "zip-json",
            IncludeSectionsCsv = string.IsNullOrWhiteSpace(includeSectionsCsv) ? "all" : includeSectionsCsv.Trim()
        };
    }

    public void MarkProcessing()
    {
        Status = DataExportStatus.Processing;
    }

    public void MarkCompleted(
        string storageKey,
        string fileName,
        long fileSizeBytes,
        DateTimeOffset completedAtUtc,
        DateTimeOffset expiresAtUtc)
    {
        Status = DataExportStatus.Completed;
        StorageKey = storageKey;
        FileName = fileName;
        FileSizeBytes = fileSizeBytes;
        CompletedAtUtc = completedAtUtc;
        ExpiresAtUtc = expiresAtUtc;
        FailureReason = null;
    }

    public void MarkFailed(string reason)
    {
        Status = DataExportStatus.Failed;
        FailureReason = reason.Trim();
    }
}
