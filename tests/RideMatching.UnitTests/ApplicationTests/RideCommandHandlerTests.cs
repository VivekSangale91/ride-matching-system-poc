using FluentAssertions;
using Moq;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Application.Features.Rides;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Enums;
using RideMatching.Domain.Exceptions;
using RideMatching.Domain.ValueObjects;
using Xunit;

namespace RideMatching.UnitTests.ApplicationTests;

public class RideCommandHandlerTests
{
    private readonly Mock<IRideRequestRepository> _rideRepoMock = new();
    private readonly Mock<IDriverRepository> _driverRepoMock = new();
    private readonly Mock<IRiderRepository> _riderRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<IMatchingChannel> _matchingChannelMock = new();
    private readonly Mock<IRideMatchingEngine> _matchingEngineMock = new();
    private readonly Mock<ISpatialIndexService> _spatialMock = new();
    private readonly RideCommandHandler _handler;

    public RideCommandHandlerTests()
    {
        _handler = new RideCommandHandler(
            _rideRepoMock.Object,
            _driverRepoMock.Object,
            _riderRepoMock.Object,
            _uowMock.Object,
            _matchingChannelMock.Object,
            _matchingEngineMock.Object,
            _spatialMock.Object);
    }

    [Fact]
    public async Task CreateRideRequest_InlineMatchSuccess_ShouldReturnMatchedRide()
    {
        var riderId = Guid.NewGuid();
        var rider = new Rider(riderId, "Bob Rider", "+19998887777", "bob@example.com");

        _riderRepoMock.Setup(r => r.GetRiderByIdAsync(riderId, It.IsAny<CancellationToken>())).ReturnsAsync(rider);
        _matchingEngineMock.Setup(m => m.TryMatchRideAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var command = new CreateRideRequestCommand(riderId, 37.7749, -122.4194, 37.7849, -122.4094);
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.RiderId.Should().Be(riderId);

        _rideRepoMock.Verify(r => r.AddRideAsync(It.IsAny<RideRequest>(), It.IsAny<CancellationToken>()), Times.Once);
        _matchingChannelMock.Verify(m => m.QueueRideForMatchingAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateRideRequest_InlineMatchFail_ShouldQueueForBackgroundRetry()
    {
        var riderId = Guid.NewGuid();
        var rider = new Rider(riderId, "Bob Rider", "+19998887777", "bob@example.com");

        _riderRepoMock.Setup(r => r.GetRiderByIdAsync(riderId, It.IsAny<CancellationToken>())).ReturnsAsync(rider);
        _matchingEngineMock.Setup(m => m.TryMatchRideAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var command = new CreateRideRequestCommand(riderId, 37.7749, -122.4194, 37.7849, -122.4094);
        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        _matchingChannelMock.Verify(m => m.QueueRideForMatchingAsync(It.IsAny<Guid>(), 1, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CompleteRide_UnauthorizedDriver_ShouldThrowDomainException()
    {
        var rideId = Guid.NewGuid();
        var assignedDriverId = Guid.NewGuid();
        var unauthorizedDriverId = Guid.NewGuid();

        var ride = new RideRequest(Guid.NewGuid(), new Location(37.7749, -122.4194), new Location(37.7849, -122.4094));
        ride.AssignDriver(assignedDriverId, 1.0);

        var unauthorizedDriver = new Driver(unauthorizedDriverId, "Other Driver", "+111", "Car");

        _rideRepoMock.Setup(r => r.GetRideByIdAsync(rideId, It.IsAny<CancellationToken>())).ReturnsAsync(ride);
        _driverRepoMock.Setup(r => r.GetDriverByIdAsync(unauthorizedDriverId, It.IsAny<CancellationToken>())).ReturnsAsync(unauthorizedDriver);

        var command = new CompleteRideCommand(rideId, unauthorizedDriverId, 25.00m);
        Func<Task> act = async () => await _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*is not authorized to complete ride*");
    }
}
