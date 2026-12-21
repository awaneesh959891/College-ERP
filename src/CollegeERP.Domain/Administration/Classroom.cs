using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Administration;

public sealed class Classroom : AuditableEntity<Guid>, ITenantEntity
{
    private Classroom() { }

    public Guid TenantId { get; private set; }
    public Guid BuildingId { get; private set; }
    public string RoomNumber { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public int FloorNumber { get; private set; }
    public ClassroomType RoomType { get; private set; }
    public int SeatingCapacity { get; private set; }
    public bool HasProjector { get; private set; }
    public bool HasSmartBoard { get; private set; }
    public bool HasAirConditioning { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static Classroom Create(
        Guid tenantId,
        Guid buildingId,
        string roomNumber,
        string name,
        int floorNumber,
        ClassroomType roomType,
        int seatingCapacity,
        bool hasProjector,
        bool hasSmartBoard,
        bool hasAirConditioning,
        bool isActive = true) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        BuildingId = buildingId,
        RoomNumber = roomNumber.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        FloorNumber = Math.Max(0, floorNumber),
        RoomType = roomType,
        SeatingCapacity = Math.Max(1, seatingCapacity),
        HasProjector = hasProjector,
        HasSmartBoard = hasSmartBoard,
        HasAirConditioning = hasAirConditioning,
        IsActive = isActive
    };

    public void Update(
        Guid buildingId,
        string name,
        int floorNumber,
        ClassroomType roomType,
        int seatingCapacity,
        bool hasProjector,
        bool hasSmartBoard,
        bool hasAirConditioning,
        bool isActive)
    {
        BuildingId = buildingId;
        Name = name.Trim();
        FloorNumber = Math.Max(0, floorNumber);
        RoomType = roomType;
        SeatingCapacity = Math.Max(1, seatingCapacity);
        HasProjector = hasProjector;
        HasSmartBoard = hasSmartBoard;
        HasAirConditioning = hasAirConditioning;
        IsActive = isActive;
    }
}
