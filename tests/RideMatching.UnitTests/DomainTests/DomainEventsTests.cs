using FluentAssertions;
using RideMatching.Domain.Events;
using RideMatching.Domain.ValueObjects;
using Xunit;

namespace RideMatching.UnitTests.DomainTests;

public class DomainEventsTests
{
    [Fact]
    public void DomainEvents_Initialization_ShouldPopulateEventIdAndOccurredOnUtc()
    {
        var rideId = Guid.NewGuid();
        var riderId = Guid.NewGuid();
        var driverId = Guid.NewGuid();
        var pickup = new Location(37.7749, -122.4194);
        var dropoff = new Location(37.7849, -122.4094);

        var requestedEvent = new RideRequestedEvent(rideId, riderId, pickup, dropoff);
        var matchedEvent = new DriverMatchedEvent(rideId, driverId, 2.5);
        var acceptedEvent = new RideAcceptedEvent(rideId, driverId);
        var completedEvent = new RideCompletedEvent(rideId, driverId, riderId, 15.50m);
        var cancelledEvent = new RideCancelledEvent(rideId, "User cancelled");

        requestedEvent.EventId.Should().NotBeEmpty();
        requestedEvent.OccurredOnUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

        matchedEvent.EventId.Should().NotBeEmpty();
        matchedEvent.DistanceKm.Should().Be(2.5);

        acceptedEvent.EventId.Should().NotBeEmpty();
        completedEvent.Fare.Should().Be(15.50m);
        cancelledEvent.Reason.Should().Be("User cancelled");
    }
}
