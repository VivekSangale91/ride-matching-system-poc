namespace RideMatching.Domain.Enums;

public enum RideStatus
{
    None = 0,
    Requested = 1,
    DriverAssigned = 2,
    DriverAccepted = 3,
    InProgress = 4,
    Completed = 5,
    Cancelled = 6
}
