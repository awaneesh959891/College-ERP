using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class AdmissionDocument : AuditableEntity<Guid>, ITenantEntity
{
    private AdmissionDocument() { }

    public Guid TenantId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public string DocumentTypeCode { get; private set; } = string.Empty;
    public string DocumentName { get; private set; } = string.Empty;
    public string FileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public string StorageKey { get; private set; } = string.Empty;
    public AdmissionDocumentStatus Status { get; private set; } = AdmissionDocumentStatus.Pending;
    public string? VerificationRemarks { get; private set; }
    public string? VerifiedBy { get; private set; }
    public DateTimeOffset? VerifiedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AdmissionDocument Create(
        Guid tenantId,
        Guid applicationId,
        string documentTypeCode,
        string documentName,
        string fileName,
        string contentType,
        long sizeBytes,
        string storageKey) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ApplicationId = applicationId,
        DocumentTypeCode = documentTypeCode.Trim().ToUpperInvariant(),
        DocumentName = documentName.Trim(),
        FileName = fileName.Trim(),
        ContentType = contentType.Trim(),
        SizeBytes = sizeBytes,
        StorageKey = storageKey,
        Status = AdmissionDocumentStatus.Pending
    };

    public void Verify(AdmissionDocumentStatus status, string? remarks, string verifiedBy, DateTimeOffset now)
    {
        Status = status;
        VerificationRemarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim();
        VerifiedBy = verifiedBy.Trim();
        VerifiedAtUtc = now;
    }
}
