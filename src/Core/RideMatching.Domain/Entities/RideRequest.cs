using RideMatching.Domain.Enums;
using RideMatching.Domain.Events;
using RideMatching.Domain.Exceptions;
using RideMatching.Domain.Services;
using RideMatching.Domain.ValueObjects;

namespace RideMatching.Domain.Entities;

public class RideRequest
{
    public Guid Id { get; private set; }
    public Guid RiderId { get; private set; }
    public Guid? DriverId { get; private set; }
    public Location PickupLocation { get; private set; } = null!;
    public Location DropoffLocation { get; private set; } = null!;
    public RideStatus Status { get; private set; } = RideStatus.Requested;
    public decimal EstimatedFare { get; private set; }
    public decimal? ActualFare { get; private set; }
    public string? CancellationReason { get; private set; }

    public DateTime RequestedAtUtc { get; private set; } = DateTime.UtcNow;
    public DateTime? MatchedAtUtc { get; private set; }
    public DateTime? AcceptedAtUtc { get; private set; }
    public DateTime? StartedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }

    public uint Version { get; private set; }

    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private RideRequest() { } // EF Core

    public RideRequest(Guid riderId, Location pickupLocation, Location dropoffLocation, IFareCalculator? fareCalculator = null)
    {
        Id = Guid.NewGuid();
        RiderId = riderId == Guid.Empty ? throw new ArgumentException("Rider ID is required.", nameof(riderId)) : riderId;
        PickupLocation = pickupLocation ?? throw new ArgumentNullException(nameof(pickupLocation));
        DropoffLocation = dropoffLocation ?? throw new ArgumentNullException(nameof(dropoffLocation));

        double distanceKm = pickupLocation.DistanceToInKm(dropoffLocation);
        if (distanceKm < 0.01)
        {
            throw new DomainException("Pickup and dropoff locations cannot be identical or zero distance apart.");
        }

        var calculator = fareCalculator ?? new DefaultFareCalculator();
        EstimatedFare = calculator.CalculateFare(distanceKm);
        Status = RideStatus.Requested;
        RequestedAtUtc = DateTime.UtcNow;

        _domainEvents.Add(new RideRequestedEvent(Id, RiderId, PickupLocation, DropoffLocation));
    }

    public void AssignDriver(Guid driverId, double distanceKm)
    {
        if (Status != RideStatus.Requested)
        {
            throw new InvalidRideStateTransitionException(Status.ToString(), RideStatus.DriverAssigned.ToString());
        }

        if (driverId == Guid.Empty)
        {
            throw new ArgumentException("Driver ID is required.", nameof(driverId));
        }

        DriverId = driverId;
        Status = RideStatus.DriverAssigned;
        MatchedAtUtc = DateTime.UtcNow;

        _domainEvents.Add(new DriverMatchedEvent(Id, driverId, distanceKm));
    }

    public void AcceptByDriver(Guid driverId)
    {
        if (Status != RideStatus.DriverAssigned || DriverId != driverId)
        {
            throw new InvalidRideStateTransitionException(Status.ToString(), RideStatus.DriverAccepted.ToString());
        }

        Status = RideStatus.DriverAccepted;
        AcceptedAtUtc = DateTime.UtcNow;

        _domainEvents.Add(new RideAcceptedEvent(Id, driverId));
    }

    public void StartRide()
    {
        if (Status != RideStatus.DriverAccepted)
        {
            throw new InvalidRideStateTransitionException(Status.ToString(), RideStatus.InProgress.ToString());
        }

        Status = RideStatus.InProgress;
        StartedAtUtc = DateTime.UtcNow;
    }

    public void CompleteRide(decimal? finalFare = null)
    {
        if (Status != RideStatus.InProgress && Status != RideStatus.DriverAccepted)
        {
            throw new InvalidRideStateTransitionException(Status.ToString(), RideStatus.Completed.ToString());
        }

        if (Status == RideStatus.DriverAccepted)
        {
            StartedAtUtc ??= DateTime.UtcNow;
        }

        Status = RideStatus.Completed;
        CompletedAtUtc = DateTime.UtcNow;
        ActualFare = finalFare.HasValue && finalFare.Value > 0 ? finalFare.Value : EstimatedFare;

        if (DriverId.HasValue)
        {
            _domainEvents.Add(new RideCompletedEvent(Id, DriverId.Value, RiderId, ActualFare.Value));
        }
    }

    public void Cancel(string reason)
    {
        if (Status == RideStatus.Completed || Status == RideStatus.Cancelled)
        {
            throw new InvalidRideStateTransitionException(Status.ToString(), RideStatus.Cancelled.ToString());
        }

        Status = RideStatus.Cancelled;
        CancellationReason = string.IsNullOrWhiteSpace(reason)
            ? "Cancelled by user"
            : (reason.Length > 250 ? reason.Substring(0, 250) : reason.Trim());

        _domainEvents.Add(new RideCancelledEvent(Id, CancellationReason));
    }

    public void ClearDomainEvents() => _domainEvents.Clear();
}
