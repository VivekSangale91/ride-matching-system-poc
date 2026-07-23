using FluentAssertions;
using Moq;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Application.Features.Drivers;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Enums;
using RideMatching.Domain.ValueObjects;
using Xunit;

namespace RideMatching.UnitTests.ApplicationTests;

public class DriverCommandHandlerTests
{
    private readonly Mock<IDriverRepository> _driverRepoMock = new();
    private readonly Mock<IUnitOfWork> _uowMock = new();
    private readonly Mock<ISpatialIndexService> _spatialMock = new();
    private readonly DriverCommandHandler _handler;

    public DriverCommandHandlerTests()
    {
        _handler = new DriverCommandHandler(_driverRepoMock.Object, _uowMock.Object, _spatialMock.Object);
    }

    [Fact]
    public async Task RegisterDriver_ValidCommand_ShouldAddDriverAndSave()
    {
        var command = new RegisterDriverCommand("Alex Driver", "+1122334455", "Tesla Model 3");

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeNull();
        result.Name.Should().Be("Alex Driver");
        result.Status.Should().Be(DriverStatus.Offline);

        _driverRepoMock.Verify(r => r.AddDriverAsync(It.IsAny<Driver>(), It.IsAny<CancellationToken>()), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateDriverLocation_ExistingDriver_ShouldUpdateLocationAndSpatialIndexIfOnline()
    {
        var driverId = Guid.NewGuid();
        var driver = new Driver(driverId, "Alex Driver", "+1122334455", "Tesla Model 3");
        driver.UpdateLocation(new Location(37.77, -122.41));
        driver.SetStatus(DriverStatus.Online);

        _driverRepoMock.Setup(r => r.GetDriverByIdAsync(driverId, It.IsAny<CancellationToken>())).ReturnsAsync(driver);

        var command = new UpdateDriverLocationCommand(driverId, 37.78, -122.42);
        var result = await _handler.Handle(command, CancellationToken.None);

        result.CurrentLocation.Should().NotBeNull();
        result.CurrentLocation!.Latitude.Should().Be(37.78);

        _spatialMock.Verify(s => s.UpdateDriverLocation(driverId, 37.78, -122.42), Times.Once);
        _uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetNearbyDrivers_DriversFound_ShouldPerformBatchFetchAndReturnDtos()
    {
        var driverId = Guid.NewGuid();
        var driver = new Driver(driverId, "Alex Driver", "+1122334455", "Tesla Model 3");

        _spatialMock.Setup(s => s.FindNearbyDrivers(37.77, -122.41, 5.0))
            .Returns(new List<(Guid DriverId, double DistanceKm)> { (driverId, 1.2) }.AsReadOnly());

        _driverRepoMock.Setup(r => r.GetDriversByIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Driver> { driver }.AsReadOnly());

        var query = new GetNearbyDriversQuery(37.77, -122.41, 5.0);
        var result = await _handler.Handle(query, CancellationToken.None);

        result.Should().HaveCount(1);
        result[0].Id.Should().Be(driverId);
    }

    [Fact]
    public async Task GetDriverById_NotFound_ShouldThrowKeyNotFoundException()
    {
        var driverId = Guid.NewGuid();
        _driverRepoMock.Setup(r => r.GetDriverByIdAsync(driverId, It.IsAny<CancellationToken>())).ReturnsAsync((Driver?)null);

        var query = new GetDriverByIdQuery(driverId);
        Func<Task> act = async () => await _handler.Handle(query, CancellationToken.None);

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }
}
