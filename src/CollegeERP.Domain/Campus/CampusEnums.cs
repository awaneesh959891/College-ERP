namespace CollegeERP.Domain.Campus;

public enum BookCopyStatus
{
    Available = 1,
    Issued = 2,
    Reserved = 3,
    Damaged = 4,
    Lost = 5
}

public enum BookCirculationStatus
{
    Issued = 1,
    Returned = 2,
    Overdue = 3,
    Lost = 4
}

public enum BookReservationStatus
{
    Active = 1,
    Fulfilled = 2,
    Cancelled = 3,
    Expired = 4
}

public enum HostelGenderPolicy
{
    CoEd = 1,
    Boys = 2,
    Girls = 3
}

public enum HostelRoomType
{
    Single = 1,
    Double = 2,
    Triple = 3,
    Dormitory = 4
}

public enum HostelBedStatus
{
    Available = 1,
    Occupied = 2,
    Maintenance = 3
}

public enum HostelAllocationStatus
{
    Active = 1,
    CheckedOut = 2,
    Cancelled = 3
}

public enum HostelComplaintStatus
{
    Open = 1,
    InProgress = 2,
    Resolved = 3,
    Dismissed = 4
}

public enum HostelCheckMovementType
{
    CheckIn = 1,
    CheckOut = 2,
    GateOut = 3,
    GateReturn = 4
}

public enum VehicleStatus
{
    Active = 1,
    InMaintenance = 2,
    Retired = 3
}

public enum MaintenanceStatus
{
    Scheduled = 1,
    InProgress = 2,
    Completed = 3,
    Cancelled = 4
}

public enum TripDirection
{
    InboundToCampus = 1,
    OutboundFromCampus = 2
}

public enum TransportAssignmentStatus
{
    Active = 1,
    Ended = 2,
    Suspended = 3
}
