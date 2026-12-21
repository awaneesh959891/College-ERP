using CollegeERP.Domain.Common;

namespace CollegeERP.Domain.Campus;

public sealed class HostelBuilding : AuditableEntity<Guid>, ITenantEntity
{
    private HostelBuilding() { }

    public Guid TenantId { get; private set; }
    public Guid? CampusId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public HostelGenderPolicy GenderPolicy { get; private set; } = HostelGenderPolicy.CoEd;
    public int TotalFloors { get; private set; } = 3;
    public string WardenName { get; private set; } = string.Empty;
    public string WardenPhone { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HostelBuilding Create(
        Guid tenantId,
        Guid? campusId,
        string code,
        string name,
        HostelGenderPolicy genderPolicy,
        int totalFloors,
        string wardenName,
        string wardenPhone) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        CampusId = campusId,
        Code = code.Trim().ToUpperInvariant(),
        Name = name.Trim(),
        GenderPolicy = genderPolicy,
        TotalFloors = Math.Clamp(totalFloors, 1, 50),
        WardenName = wardenName.Trim(),
        WardenPhone = wardenPhone.Trim(),
        IsActive = true
    };
}

public sealed class HostelRoom : AuditableEntity<Guid>, ITenantEntity
{
    private HostelRoom() { }

    public Guid TenantId { get; private set; }
    public Guid HostelBuildingId { get; private set; }
    public string RoomNumber { get; private set; } = string.Empty;
    public int FloorNumber { get; private set; }
    public HostelRoomType RoomType { get; private set; } = HostelRoomType.Double;
    public int Capacity { get; private set; } = 2;
    public decimal MonthlyFeeAmount { get; private set; }
    public bool HasAc { get; private set; }
    public bool IsActive { get; private set; } = true;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HostelRoom Create(
        Guid tenantId,
        Guid buildingId,
        string roomNumber,
        int floorNumber,
        HostelRoomType roomType,
        int capacity,
        decimal monthlyFeeAmount,
        bool hasAc) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        HostelBuildingId = buildingId,
        RoomNumber = roomNumber.Trim().ToUpperInvariant(),
        FloorNumber = Math.Clamp(floorNumber, 0, 50),
        RoomType = roomType,
        Capacity = Math.Clamp(capacity, 1, 20),
        MonthlyFeeAmount = Math.Max(0m, Math.Round(monthlyFeeAmount, 2, MidpointRounding.AwayFromZero)),
        HasAc = hasAc,
        IsActive = true
    };
}

public sealed class HostelBed : AuditableEntity<Guid>, ITenantEntity
{
    private HostelBed() { }

    public Guid TenantId { get; private set; }
    public Guid HostelBuildingId { get; private set; }
    public Guid HostelRoomId { get; private set; }
    public string BedCode { get; private set; } = string.Empty;
    public HostelBedStatus Status { get; private set; } = HostelBedStatus.Available;
    public Guid? CurrentStudentId { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HostelBed Create(Guid tenantId, Guid buildingId, Guid roomId, string bedCode) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        HostelBuildingId = buildingId,
        HostelRoomId = roomId,
        BedCode = bedCode.Trim().ToUpperInvariant(),
        Status = HostelBedStatus.Available
    };

    public void AssignStudent(Guid studentId)
    {
        if (Status != HostelBedStatus.Available)
        {
            throw new InvalidOperationException($"Hostel bed '{BedCode}' is currently '{Status}'.");
        }

        Status = HostelBedStatus.Occupied;
        CurrentStudentId = studentId;
    }

    public void Vacate()
    {
        Status = HostelBedStatus.Available;
        CurrentStudentId = null;
    }
}

public sealed class HostelAllocation : AuditableEntity<Guid>, ITenantEntity
{
    private HostelAllocation() { }

    public Guid TenantId { get; private set; }
    public Guid StudentId { get; private set; }
    public Guid HostelBuildingId { get; private set; }
    public Guid HostelRoomId { get; private set; }
    public Guid HostelBedId { get; private set; }
    public string AllocationNumber { get; private set; } = string.Empty;
    public DateOnly CheckInDate { get; private set; }
    public DateOnly? CheckOutDate { get; private set; }
    public decimal MonthlyFeeAmount { get; private set; }
    public string FeeStatus { get; private set; } = "Billed";
    public HostelAllocationStatus Status { get; private set; } = HostelAllocationStatus.Active;
    public Guid? SyncedStudentFeeItemId { get; private set; }
    public string? Remarks { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HostelAllocation Create(
        Guid tenantId,
        Guid studentId,
        Guid buildingId,
        Guid roomId,
        Guid bedId,
        string allocationNumber,
        DateOnly checkInDate,
        decimal monthlyFeeAmount,
        Guid? syncedStudentFeeItemId,
        string? remarks) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        StudentId = studentId,
        HostelBuildingId = buildingId,
        HostelRoomId = roomId,
        HostelBedId = bedId,
        AllocationNumber = allocationNumber.Trim().ToUpperInvariant(),
        CheckInDate = checkInDate,
        MonthlyFeeAmount = Math.Max(0m, Math.Round(monthlyFeeAmount, 2, MidpointRounding.AwayFromZero)),
        FeeStatus = "Pending",
        Status = HostelAllocationStatus.Active,
        SyncedStudentFeeItemId = syncedStudentFeeItemId,
        Remarks = string.IsNullOrWhiteSpace(remarks) ? null : remarks.Trim()
    };

    public void CheckOut(DateOnly checkOutDate, string? remarks)
    {
        if (Status != HostelAllocationStatus.Active)
        {
            throw new InvalidOperationException("Only active hostel allocations can be checked out.");
        }

        CheckOutDate = checkOutDate;
        Status = HostelAllocationStatus.CheckedOut;
        if (!string.IsNullOrWhiteSpace(remarks))
        {
            Remarks = remarks.Trim();
        }
    }
}

public sealed class HostelVisitorLog : AuditableEntity<Guid>, ITenantEntity
{
    private HostelVisitorLog() { }

    public Guid TenantId { get; private set; }
    public Guid HostelBuildingId { get; private set; }
    public Guid StudentId { get; private set; }
    public string VisitorName { get; private set; } = string.Empty;
    public string Relationship { get; private set; } = string.Empty;
    public string VisitorPhone { get; private set; } = string.Empty;
    public string Purpose { get; private set; } = string.Empty;
    public DateTimeOffset CheckedInAtUtc { get; private set; }
    public DateTimeOffset? CheckedOutAtUtc { get; private set; }
    public string RecordedBy { get; private set; } = string.Empty;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HostelVisitorLog Create(
        Guid tenantId,
        Guid buildingId,
        Guid studentId,
        string visitorName,
        string relationship,
        string visitorPhone,
        string purpose,
        DateTimeOffset checkedInAtUtc,
        string recordedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        HostelBuildingId = buildingId,
        StudentId = studentId,
        VisitorName = visitorName.Trim(),
        Relationship = relationship.Trim(),
        VisitorPhone = visitorPhone.Trim(),
        Purpose = purpose.Trim(),
        CheckedInAtUtc = checkedInAtUtc,
        RecordedBy = recordedBy.Trim()
    };

    public void MarkCheckedOut(DateTimeOffset checkedOutAtUtc) => CheckedOutAtUtc = checkedOutAtUtc;
}

public sealed class HostelComplaint : AuditableEntity<Guid>, ITenantEntity
{
    private HostelComplaint() { }

    public Guid TenantId { get; private set; }
    public Guid HostelBuildingId { get; private set; }
    public Guid? HostelRoomId { get; private set; }
    public Guid StudentId { get; private set; }
    public string ComplaintNumber { get; private set; } = string.Empty;
    public string Category { get; private set; } = "Maintenance";
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public HostelComplaintStatus Status { get; private set; } = HostelComplaintStatus.Open;
    public string? ResolutionNotes { get; private set; }
    public string? ResolvedBy { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HostelComplaint Create(
        Guid tenantId,
        Guid buildingId,
        Guid? roomId,
        Guid studentId,
        string complaintNumber,
        string category,
        string title,
        string description) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        HostelBuildingId = buildingId,
        HostelRoomId = roomId,
        StudentId = studentId,
        ComplaintNumber = complaintNumber.Trim().ToUpperInvariant(),
        Category = string.IsNullOrWhiteSpace(category) ? "Maintenance" : category.Trim(),
        Title = title.Trim(),
        Description = description.Trim(),
        Status = HostelComplaintStatus.Open
    };

    public void UpdateStatus(HostelComplaintStatus status, string? resolutionNotes, string actor, DateTimeOffset now)
    {
        Status = status;
        if (!string.IsNullOrWhiteSpace(resolutionNotes))
        {
            ResolutionNotes = resolutionNotes.Trim();
        }
        if (status is HostelComplaintStatus.Resolved or HostelComplaintStatus.Dismissed)
        {
            ResolvedBy = actor;
            ResolvedAtUtc = now;
        }
    }
}

public sealed class HostelMovementLog : AuditableEntity<Guid>, ITenantEntity
{
    private HostelMovementLog() { }

    public Guid TenantId { get; private set; }
    public Guid HostelBuildingId { get; private set; }
    public Guid StudentId { get; private set; }
    public HostelCheckMovementType MovementType { get; private set; }
    public DateTimeOffset RecordedAtUtc { get; private set; }
    public string? Notes { get; private set; }
    public string RecordedBy { get; private set; } = string.Empty;

    public void SetTenantId(Guid tenantId) => TenantId = tenantId;

    public static HostelMovementLog Create(
        Guid tenantId,
        Guid buildingId,
        Guid studentId,
        HostelCheckMovementType movementType,
        DateTimeOffset now,
        string? notes,
        string recordedBy) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        HostelBuildingId = buildingId,
        StudentId = studentId,
        MovementType = movementType,
        RecordedAtUtc = now,
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
        RecordedBy = recordedBy.Trim()
    };
}
