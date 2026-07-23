using FluentAssertions;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Enums;
using RideMatching.Domain.Exceptions;
using RideMatching.Domain.ValueObjects;
using Xunit;

namespace RideMatching.UnitTests.DomainTests;

public class RideRequestStateTests
{
    [Fact]
    public void CreateRideRequest_ValidParameters_ShouldInitializeRequestedStatusAndEvents()
    {
        var riderId = Guid.NewGuid();
        var pickup = new Location(37.7749, -122.4194);
        var dropoff = new Location(37.7849, -122.4094);

        var ride = new RideRequest(riderId, pickup, dropoff);

        ride.Id.Should().NotBeEmpty();
        ride.RiderId.Should().Be(riderId);
        ride.Status.Should().Be(RideStatus.Requested);
        ride.EstimatedFare.Should().BeGreaterThan(0m);
        ride.DomainEvents.Should().HaveCount(1);
    }

    [Fact]
    public void CreateRideRequest_IdenticalPickupAndDropoff_ShouldThrowDomainException()
    {
        var riderId = Guid.NewGuid();
        var pickup = new Location(37.7749, -122.4194);

        Action act = () => _ = new RideRequest(riderId, pickup, pickup);
        act.Should().Throw<DomainException>().WithMessage("*pickup and dropoff locations cannot be identical*");
    }

    [Fact]
    public void FullRideLifecycle_Transitions_ShouldUpdateStatusesAndTimestamps()
    {
        var riderId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        var pickup = new Location(37.7749, -122.4194);
        var dropoff = new Location(37.7849, -122.4094);

        var ride = new RideRequest(riderId, pickup, dropoff);
        ride.AssignDriver(driverId, 1.5);
        ride.Status.Should().Be(RideStatus.DriverAssigned);

        ride.AcceptByDriver(driverId);
        ride.Status.Should().Be(RideStatus.DriverAccepted);

        ride.StartRide();
        ride.Status.Should().Be(RideStatus.InProgress);

        ride.CompleteRide(20.00m);
        ride.Status.Should().Be(RideStatus.Completed);
        ride.ActualFare.Should().Be(20.00m);
    }

    [Fact]
    public void AcceptByDriver_WrongDriverId_ShouldThrowInvalidRideStateTransitionException()
    {
        var ride = new RideRequest(Guid.NewGuid(), new Location(37.7749, -122.4194), new Location(37.7849, -122.4094));
        ride.AssignDriver(Guid.NewGuid(), 1.5);

        Action act = () => ride.AcceptByDriver(Guid.NewGuid());
        act.Should().Throw<InvalidRideStateTransitionException>();
    }

    [Fact]
    public void CancelRide_FromRequested_ShouldUpdateStatusAndReason()
    {
        var ride = new RideRequest(Guid.NewGuid(), new Location(37.7749, -122.4194), new Location(37.7849, -122.4094));
        ride.Cancel("Rider changed mind");

        ride.Status.Should().Be(RideStatus.Cancelled);
        ride.CancellationReason.Should().Be("Rider changed mind");
    }

    [Fact]
    public void CancelRide_AlreadyCompleted_ShouldThrowInvalidRideStateTransitionException()
    {
        var driverId = Guid.NewGuid();
        var ride = new RideRequest(Guid.NewGuid(), new Location(37.7749, -122.4194), new Location(37.7849, -122.4094));
        ride.AssignDriver(driverId, 1.0);
        ride.AcceptByDriver(driverId);
        ride.StartRide();
        ride.CompleteRide();

        Action act = () => ride.Cancel("Too late");
        act.Should().Throw<InvalidRideStateTransitionException>();
    }

    [Fact]
    public void ClearDomainEvents_ShouldEmptyEventsList()
    {
        var ride = new RideRequest(Guid.NewGuid(), new Location(37.7749, -122.4194), new Location(37.7849, -122.4094));
        ride.DomainEvents.Should().NotBeEmpty();

        ride.ClearDomainEvents();
        ride.DomainEvents.Should().BeEmpty();
    }
}
