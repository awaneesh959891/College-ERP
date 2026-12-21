using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class DocumentTemplate : AuditableEntity<Guid>, ITenantEntity
{
    private DocumentTemplate() { }

    public Guid TenantId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public DocumentTemplateCategory Category { get; private set; }
    public string SubjectLine { get; private set; } = string.Empty;
    public string BodyTemplate { get; private set; } = string.Empty;
    public string PlaceholdersCsv { get; private set; } = string.Empty;
    public int Version { get; private set; } = 1;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static DocumentTemplate Create(
        Guid tenantId,
        string code,
        string name,
        DocumentTemplateCategory category,
        string subjectLine,
        string bodyTemplate,
        string placeholdersCsv,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        Category = category,
        SubjectLine = subjectLine.Trim(),
        BodyTemplate = bodyTemplate.Trim(),
        PlaceholdersCsv = placeholdersCsv.Trim(),
        Version = 1,
        IsActive = isActive
    };

    public void Update(
        string name,
        DocumentTemplateCategory category,
        string subjectLine,
        string bodyTemplate,
        string placeholdersCsv,
        bool isActive)
    {
        Name = name.Trim();
        Category = category;
        SubjectLine = subjectLine.Trim();
        BodyTemplate = bodyTemplate.Trim();
        PlaceholdersCsv = placeholdersCsv.Trim();
        IsActive = isActive;
        Version++;
    }
}
