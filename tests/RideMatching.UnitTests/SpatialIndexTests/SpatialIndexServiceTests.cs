using FluentAssertions;
using RideMatching.Infrastructure.Services;
using Xunit;

namespace RideMatching.UnitTests.SpatialIndexTests;

public class SpatialIndexServiceTests
{
    [Fact]
    public void UpdateAndFindNearestDrivers_ShouldReturnNearestDriversWithinRadius()
    {
        var spatialIndex = new InMemorySpatialIndexService();

        var driver1 = Guid.NewGuid(); // 1 km away
        var driver2 = Guid.NewGuid(); // 15 km away
        var driver3 = Guid.NewGuid(); // 2 km away

        spatialIndex.UpdateDriverLocation(driver1, 37.7750, -122.4195);
        spatialIndex.UpdateDriverLocation(driver2, 37.9000, -122.4195);
        spatialIndex.UpdateDriverLocation(driver3, 37.7800, -122.4195);

        // Search near SF center (37.7749, -122.4194) within 5 km
        var nearest = spatialIndex.FindNearestAvailableDrivers(37.7749, -122.4194, radiusKm: 5.0);

        nearest.Should().HaveCount(2);
        nearest[0].DriverId.Should().Be(driver1);
        nearest[1].DriverId.Should().Be(driver3);
    }

    [Fact]
    public void RemoveDriver_ShouldExcludeFromSearch()
    {
        var spatialIndex = new InMemorySpatialIndexService();
        var driverId = Guid.NewGuid();

        spatialIndex.UpdateDriverLocation(driverId, 37.7750, -122.4195);
        spatialIndex.RemoveDriver(driverId);

        var nearest = spatialIndex.FindNearestAvailableDrivers(37.7749, -122.4194, radiusKm: 5.0);
        nearest.Should().BeEmpty();
    }
}
