using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Enums;
using RideMatching.Domain.ValueObjects;
using RideMatching.Infrastructure.Services;
using Xunit;

namespace RideMatching.UnitTests.EngineTests;

public class RideMatchingEngineTests
{
    private readonly Mock<IRideRequestRepository> _rideRepoMock = new();
    private readonly Mock<IDriverRepository> _driverRepoMock = new();
    private readonly Mock<ISpatialIndexService> _spatialMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<ILogger<RideMatchingEngine>> _loggerMock = new();

    [Fact]
    public async Task TryMatchRideAsync_AvailableOnlineDriver_ShouldMatchAndAssignDriver()
    {
        var riderId = Guid.NewGuid();
        var driverId = Guid.NewGuid();

        var pickup = new Location(37.7749, -122.4194);
        var dropoff = new Location(37.7849, -122.4094);
        var ride = new RideRequest(riderId, pickup, dropoff);

        var driver = new Driver(driverId, "John Driver", "+1234567890", "Toyota Prius");
        driver.UpdateLocation(new Location(37.7750, -122.4195));
        driver.SetStatus(DriverStatus.Online);

        _rideRepoMock.Setup(r => r.GetRideByIdAsync(ride.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ride);
        _driverRepoMock.Setup(r => r.GetDriverByIdAsync(driverId, It.IsAny<CancellationToken>())).ReturnsAsync(driver);

        _spatialMock.Setup(s => s.FindNearestAvailableDrivers(It.IsAny<double>(), It.IsAny<double>(), It.IsAny<double>(), It.IsAny<int>()))
            .Returns(new List<(Guid DriverId, double DistanceKm)> { (driverId, 0.5) }.AsReadOnly());

        var engine = new RideMatchingEngine(_rideRepoMock.Object, _driverRepoMock.Object, _spatialMock.Object, _uowMock.Object, _loggerMock.Object);

        bool matched = await engine.TryMatchRideAsync(ride.Id);

        matched.Should().BeTrue();
        ride.Status.Should().Be(RideStatus.DriverAssigned);
        ride.DriverId.Should().Be(driverId);
        driver.Status.Should().Be(DriverStatus.OnTrip);

        _rideRepoMock.Verify(r => r.UpdateRideAsync(ride, It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _spatialMock.Verify(s => s.RemoveDriver(driverId), Times.Once);
    }

    [Fact]
    public async Task TryMatchRideAsync_NoAvailableDriver_ShouldReturnFalse()
    {
        var ride = new RideRequest(Guid.NewGuid(), new Location(37.7749, -122.4194), new Location(37.7849, -122.4094));
        _rideRepoMock.Setup(r => r.GetRideByIdAsync(ride.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ride);

        _spatialMock.Setup(s => s.FindNearestAvailableDrivers(It.IsAny<double>(), It.IsAny<double>(), It.IsAny<double>(), It.IsAny<int>()))
            .Returns(new List<(Guid DriverId, double DistanceKm)>().AsReadOnly());

        var engine = new RideMatchingEngine(_rideRepoMock.Object, _driverRepoMock.Object, _spatialMock.Object, _uowMock.Object, _loggerMock.Object);

        bool matched = await engine.TryMatchRideAsync(ride.Id);

        matched.Should().BeFalse();
        ride.Status.Should().Be(RideStatus.Requested);
    }

    [Fact]
    public async Task TryMatchRideAsync_RideNotFound_ShouldReturnFalse()
    {
        var rideId = Guid.NewGuid();
        _rideRepoMock.Setup(r => r.GetRideByIdAsync(rideId, It.IsAny<CancellationToken>())).ReturnsAsync((RideRequest?)null);

        var engine = new RideMatchingEngine(_rideRepoMock.Object, _driverRepoMock.Object, _spatialMock.Object, _uowMock.Object, _loggerMock.Object);

        bool matched = await engine.TryMatchRideAsync(rideId);

        matched.Should().BeFalse();
    }

    [Fact]
    public async Task TryMatchRideAsync_RideNotRequestedStatus_ShouldReturnFalse()
    {
        var ride = new RideRequest(Guid.NewGuid(), new Location(37.7749, -122.4194), new Location(37.7849, -122.4094));
        ride.AssignDriver(Guid.NewGuid(), 1.2);

        _rideRepoMock.Setup(r => r.GetRideByIdAsync(ride.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ride);

        var engine = new RideMatchingEngine(_rideRepoMock.Object, _driverRepoMock.Object, _spatialMock.Object, _uowMock.Object, _loggerMock.Object);

        bool matched = await engine.TryMatchRideAsync(ride.Id);

        matched.Should().BeFalse();
    }

    [Fact]
    public async Task TryMatchRideAsync_CandidateDriverOffline_ShouldSkipAndReturnFalse()
    {
        var ride = new RideRequest(Guid.NewGuid(), new Location(37.7749, -122.4194), new Location(37.7849, -122.4094));
        var driverId = Guid.NewGuid();
        var driver = new Driver(driverId, "John Driver", "+1234567890", "Toyota Prius");

        _rideRepoMock.Setup(r => r.GetRideByIdAsync(ride.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ride);
        _driverRepoMock.Setup(r => r.GetDriverByIdAsync(driverId, It.IsAny<CancellationToken>())).ReturnsAsync(driver);

        _spatialMock.Setup(s => s.FindNearestAvailableDrivers(It.IsAny<double>(), It.IsAny<double>(), It.IsAny<double>(), It.IsAny<int>()))
            .Returns(new List<(Guid DriverId, double DistanceKm)> { (driverId, 0.5) }.AsReadOnly());

        var engine = new RideMatchingEngine(_rideRepoMock.Object, _driverRepoMock.Object, _spatialMock.Object, _uowMock.Object, _loggerMock.Object);

        bool matched = await engine.TryMatchRideAsync(ride.Id);

        matched.Should().BeFalse();
    }

    [Fact]
    public async Task TryMatchRideAsync_DbUpdateConcurrencyException_ShouldSkipToNextCandidate()
    {
        var riderId = Guid.NewGuid();
        var pickup = new Location(37.7749, -122.4194);
        var dropoff = new Location(37.7849, -122.4094);
        var rideId = Guid.NewGuid();

        var driverId1 = Guid.NewGuid();
        var driverId2 = Guid.NewGuid();

        var driver1 = new Driver(driverId1, "Driver One", "+111", "Car 1");
        driver1.UpdateLocation(new Location(37.7750, -122.4195));
        driver1.SetStatus(DriverStatus.Online);

        var driver2 = new Driver(driverId2, "Driver Two", "+222", "Car 2");
        driver2.UpdateLocation(new Location(37.7751, -122.4196));
        driver2.SetStatus(DriverStatus.Online);

        _rideRepoMock.SetupSequence(r => r.GetRideByIdAsync(rideId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RideRequest(riderId, pickup, dropoff))
            .ReturnsAsync(new RideRequest(riderId, pickup, dropoff));

        _driverRepoMock.Setup(r => r.GetDriverByIdAsync(driverId1, It.IsAny<CancellationToken>())).ReturnsAsync(driver1);
        _driverRepoMock.Setup(r => r.GetDriverByIdAsync(driverId2, It.IsAny<CancellationToken>())).ReturnsAsync(driver2);

        _spatialMock.Setup(s => s.FindNearestAvailableDrivers(It.IsAny<double>(), It.IsAny<double>(), It.IsAny<double>(), It.IsAny<int>()))
            .Returns(new List<(Guid DriverId, double DistanceKm)> { (driverId1, 0.5), (driverId2, 1.0) }.AsReadOnly());

        _uowMock.SetupSequence(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException("Collision"))
            .ReturnsAsync(1);

        var engine = new RideMatchingEngine(_rideRepoMock.Object, _driverRepoMock.Object, _spatialMock.Object, _uowMock.Object, _loggerMock.Object);

        bool matched = await engine.TryMatchRideAsync(rideId);

        matched.Should().BeTrue();
    }
}
