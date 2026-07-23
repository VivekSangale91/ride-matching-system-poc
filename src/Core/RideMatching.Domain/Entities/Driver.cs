using RideMatching.Domain.Enums;
using RideMatching.Domain.Exceptions;
using RideMatching.Domain.ValueObjects;

namespace RideMatching.Domain.Entities;

public class Driver
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Phone { get; private set; } = string.Empty;
    public string VehicleDetails { get; private set; } = string.Empty;
    public Location? CurrentLocation { get; private set; }
    public DriverStatus Status { get; private set; } = DriverStatus.Offline;
    public double Rating { get; private set; } = 5.0;
    public DateTime LastLocationUpdateUtc { get; private set; } = DateTime.UtcNow;
    public uint Version { get; private set; }

    private Driver() { } // EF Core

    public Driver(Guid id, string name, string phone, string vehicleDetails)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Driver name is required.", nameof(name)) : name.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? throw new ArgumentException("Driver phone is required.", nameof(phone)) : phone.Trim();
        VehicleDetails = vehicleDetails?.Trim() ?? string.Empty;
        Status = DriverStatus.Offline;
        Rating = 5.0;
        LastLocationUpdateUtc = DateTime.UtcNow;
    }

    public void UpdateLocation(Location newLocation)
    {
        CurrentLocation = newLocation ?? throw new ArgumentNullException(nameof(newLocation));
        LastLocationUpdateUtc = DateTime.UtcNow;
    }

    public void SetStatus(DriverStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(newStatus), "Invalid driver status specified.");
        }

        if (newStatus == DriverStatus.Online && CurrentLocation == null)
        {
            throw new DomainException("Cannot set driver status to Online without setting a current location first.");
        }

        if (newStatus == DriverStatus.OnTrip && Status == DriverStatus.Offline)
        {
            throw new DomainException("Driver cannot transition directly from Offline to OnTrip.");
        }

        Status = newStatus;
    }

    public void UpdateRating(double newRating)
    {
        if (newRating < 1.0 || newRating > 5.0)
        {
            throw new ArgumentOutOfRangeException(nameof(newRating), "Rating must be between 1.0 and 5.0.");
        }

        Rating = Math.Round(newRating, 2);
    }

    public bool IsAvailable() => Status == DriverStatus.Online && CurrentLocation != null;
}
