namespace RideMatching.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }

    public DomainException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

public class InvalidLocationException : DomainException
{
    public InvalidLocationException(double latitude, double longitude)
        : base($"Invalid coordinates: Latitude {latitude} (must be between -90 and 90), Longitude {longitude} (must be between -180 and 180).")
    {
    }
}

public class InvalidRideStateTransitionException : DomainException
{
    public InvalidRideStateTransitionException(string currentStatus, string targetStatus)
        : base($"Cannot transition ride status from '{currentStatus}' to '{targetStatus}'.")
    {
    }
}

public class DriverUnavailableException : DomainException
{
    public DriverUnavailableException(Guid driverId)
        : base($"Driver '{driverId}' is not available or is currently offline/on another trip.")
    {
    }
}
