using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Admissions;

public sealed class AdmissionApplicationHistory : AuditableEntity<Guid>, ITenantEntity
{
    private AdmissionApplicationHistory() { }

    public Guid TenantId { get; private set; }
    public Guid ApplicationId { get; private set; }
    public AdmissionStage FromStage { get; private set; }
    public AdmissionStage ToStage { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string? Remarks { get; private set; }
    public string ActorName { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static AdmissionApplicationHistory Create(
        Guid tenantId,
        Guid applicationId,
        AdmissionStage fromStage,
        AdmissionStage toStage,
        string action,
        string? remarks,
        string actorName,
        DateTimeOffset now) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        ApplicationId = applicationId,
        FromStage = fromStage,
        ToStage = toStage,
        Action = action.Trim(),
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim(),
        ActorName = string.IsNullOrWhiteSpace(actorName) ? "System" : actorName.Trim(),
        OccurredAtUtc = now
    };
}
