using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Building : AuditableEntity<Guid>, ITenantEntity
{
    private Building() { }

    public Guid TenantId { get; private set; }
    public Guid CampusId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int FloorsCount { get; private set; }
    public BuildingBlockType BlockType { get; private set; }
    public string? LocationNotes { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Building Create(
        Guid tenantId,
        Guid campusId,
        string code,
        string name,
        int floorsCount,
        BuildingBlockType blockType,
        string? locationNotes,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CampusId = campusId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        FloorsCount = Math.Max(1, floorsCount),
        BlockType = blockType,
        LocationNotes = string.IsNullOrWhiteSpace(locationNotes) ? null : locationNotes.Trim(),
        IsActive = isActive
    };

    public void Update(
        Guid campusId,
        string name,
        int floorsCount,
        BuildingBlockType blockType,
        string? locationNotes,
        bool isActive)
    {
        CampusId = campusId;
        Name = name.Trim();
        FloorsCount = Math.Max(1, floorsCount);
        BlockType = blockType;
        LocationNotes = string.IsNullOrWhiteSpace(locationNotes) ? null : locationNotes.Trim();
        IsActive = isActive;
    }
}
