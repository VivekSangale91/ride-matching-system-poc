using FluentAssertions;
using RideMatching.Domain.Exceptions;
using RideMatching.Domain.ValueObjects;
using Xunit;

namespace RideMatching.UnitTests.DomainTests;

public class LocationTests
{
    [Theory]
    [InlineData(37.7749, -122.4194)]
    [InlineData(0, 0)]
    [InlineData(90, 180)]
    [InlineData(-90, -180)]
    public void Constructor_ValidCoordinates_ShouldCreateLocation(double lat, double lon)
    {
        var location = new Location(lat, lon);
        location.Latitude.Should().Be(lat);
        location.Longitude.Should().Be(lon);
    }

    [Theory]
    [InlineData(91.0, 0.0)]
    [InlineData(-91.0, 0.0)]
    [InlineData(0.0, 181.0)]
    [InlineData(0.0, -181.0)]
    public void Constructor_InvalidCoordinates_ShouldThrowInvalidLocationException(double lat, double lon)
    {
        Action action = () => _ = new Location(lat, lon);
        action.Should().Throw<InvalidLocationException>();
    }

    [Fact]
    public void DistanceToInKm_KnownPoints_ShouldCalculateAccurateHaversineDistance()
    {
        var sf = new Location(37.7749, -122.4194);
        var la = new Location(34.0522, -118.2437);

        double distance = sf.DistanceToInKm(la);

        distance.Should().BeInRange(550.0, 570.0);
    }

    [Fact]
    public void DistanceToInKm_SamePoint_ShouldReturnZero()
    {
        var point = new Location(37.7749, -122.4194);
        double distance = point.DistanceToInKm(point);
        distance.Should().Be(0.0);
    }

    [Fact]
    public void DistanceToInKm_NullTarget_ShouldThrowArgumentNullException()
    {
        var point = new Location(37.7749, -122.4194);
        Action act = () => point.DistanceToInKm(null!);
        act.Should().Throw<ArgumentNullException>();
    }
}
