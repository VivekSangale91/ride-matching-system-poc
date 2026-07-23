using MediatR;
using RideMatching.Domain.ValueObjects;

namespace RideMatching.Domain.Events;

public interface IDomainEvent : INotification
{
    Guid EventId { get; }
    DateTime OccurredOnUtc { get; }
}

public sealed record RideRequestedEvent(
    Guid RideId,
    Guid RiderId,
    Location PickupLocation,
    Location DropoffLocation,
    Guid EventId = default,
    DateTime OccurredOnUtc = default) : IDomainEvent
{
    public Guid EventId { get; init; } = EventId == default ? Guid.NewGuid() : EventId;
    public DateTime OccurredOnUtc { get; init; } = OccurredOnUtc == default ? DateTime.UtcNow : OccurredOnUtc;
}

public sealed record DriverMatchedEvent(
    Guid RideId,
    Guid DriverId,
    double DistanceKm,
    Guid EventId = default,
    DateTime OccurredOnUtc = default) : IDomainEvent
{
    public Guid EventId { get; init; } = EventId == default ? Guid.NewGuid() : EventId;
    public DateTime OccurredOnUtc { get; init; } = OccurredOnUtc == default ? DateTime.UtcNow : OccurredOnUtc;
}

public sealed record RideAcceptedEvent(
    Guid RideId,
    Guid DriverId,
    Guid EventId = default,
    DateTime OccurredOnUtc = default) : IDomainEvent
{
    public Guid EventId { get; init; } = EventId == default ? Guid.NewGuid() : EventId;
    public DateTime OccurredOnUtc { get; init; } = OccurredOnUtc == default ? DateTime.UtcNow : OccurredOnUtc;
}

public sealed record RideCompletedEvent(
    Guid RideId,
    Guid DriverId,
    Guid RiderId,
    decimal Fare,
    Guid EventId = default,
    DateTime OccurredOnUtc = default) : IDomainEvent
{
    public Guid EventId { get; init; } = EventId == default ? Guid.NewGuid() : EventId;
    public DateTime OccurredOnUtc { get; init; } = OccurredOnUtc == default ? DateTime.UtcNow : OccurredOnUtc;
}

public sealed record RideCancelledEvent(
    Guid RideId,
    string Reason,
    Guid EventId = default,
    DateTime OccurredOnUtc = default) : IDomainEvent
{
    public Guid EventId { get; init; } = EventId == default ? Guid.NewGuid() : EventId;
    public DateTime OccurredOnUtc { get; init; } = OccurredOnUtc == default ? DateTime.UtcNow : OccurredOnUtc;
}
