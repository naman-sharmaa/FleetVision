namespace FleetVision.Core.Enums;

public enum VehicleType
{
    DeliveryVan = 1,
    HeavyTruck = 2,
    Sedan = 3,
    SUV = 4,
    Bus = 5,
    PickupTruck = 6
}

public enum VehicleStatus
{
    Offline = 0,
    Moving = 1,
    Idle = 2,
    InMaintenance = 3
}

public enum FuelType
{
    Diesel = 1,
    Petrol = 2,
    Electric = 3,
    CNG = 4
}

public enum EmploymentStatus
{
    Active = 1,
    OnLeave = 2,
    Terminated = 3
}

public enum GeofenceShapeType
{
    Circle = 1,
    Polygon = 2
}

public enum GeofenceType
{
    PermittedZone = 1,
    RestrictedZone = 2
}

public enum AlertType
{
    Overspeeding = 1,
    GeofenceEntry = 2,
    GeofenceExit = 3,
    SosEmergency = 4,
    RouteDeviation = 5,
    LongIdle = 6,
    VehicleOffline = 7,
    MaintenanceDue = 8,
    LowFuel = 9
}

public enum AlertSeverity
{
    Low = 1,
    Medium = 2,
    High = 3,
    Critical = 4
}

public enum TripStatus
{
    InProgress = 1,
    Completed = 2,
    Cancelled = 3
}

public enum MaintenanceStatus
{
    Scheduled = 1,
    InProgress = 2,
    Completed = 3,
    Overdue = 4
}
