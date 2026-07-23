using FluentAssertions;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Enums;
using RideMatching.Domain.Exceptions;
using RideMatching.Domain.ValueObjects;
using Xunit;

namespace RideMatching.UnitTests.DomainTests;

public class DriverTests
{
    [Fact]
    public void Constructor_ValidParameters_ShouldInitializeDriver()
    {
        var id = Guid.NewGuid();
        var driver = new Driver(id, "  Jane Doe  ", " +1987654321 ", " Honda Civic ");

        driver.Id.Should().Be(id);
        driver.Name.Should().Be("Jane Doe");
        driver.Phone.Should().Be("+1987654321");
        driver.VehicleDetails.Should().Be("Honda Civic");
        driver.Status.Should().Be(DriverStatus.Offline);
        driver.Rating.Should().Be(5.0);
        driver.CurrentLocation.Should().BeNull();
        driver.IsAvailable().Should().BeFalse();
    }

    [Theory]
    [InlineData("", "+123", "Vehicle")]
    [InlineData("Name", "", "Vehicle")]
    public void Constructor_InvalidParameters_ShouldThrowArgumentException(string name, string phone, string vehicle)
    {
        Action act = () => _ = new Driver(Guid.NewGuid(), name, phone, vehicle);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void UpdateLocation_ValidLocation_ShouldUpdateCurrentLocationAndTimestamp()
    {
        var driver = new Driver(Guid.NewGuid(), "Jane Doe", "+1987654321", "Honda Civic");
        var location = new Location(37.7749, -122.4194);

        driver.UpdateLocation(location);

        driver.CurrentLocation.Should().Be(location);
        driver.LastLocationUpdateUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void SetStatus_OnlineWithoutLocation_ShouldThrowDomainException()
    {
        var driver = new Driver(Guid.NewGuid(), "Jane Doe", "+1987654321", "Honda Civic");

        Action act = () => driver.SetStatus(DriverStatus.Online);
        act.Should().Throw<DomainException>().WithMessage("*Online without setting a current location*");
    }

    [Fact]
    public void SetStatus_OnlineWithLocation_ShouldBeAvailable()
    {
        var driver = new Driver(Guid.NewGuid(), "Jane Doe", "+1987654321", "Honda Civic");
        driver.UpdateLocation(new Location(37.7749, -122.4194));

        driver.SetStatus(DriverStatus.Online);

        driver.Status.Should().Be(DriverStatus.Online);
        driver.IsAvailable().Should().BeTrue();
    }

    [Fact]
    public void SetStatus_OfflineDirectToOnTrip_ShouldThrowDomainException()
    {
        var driver = new Driver(Guid.NewGuid(), "Jane Doe", "+1987654321", "Honda Civic");

        Action act = () => driver.SetStatus(DriverStatus.OnTrip);
        act.Should().Throw<DomainException>().WithMessage("*cannot transition directly from Offline to OnTrip*");
    }

    [Fact]
    public void SetStatus_InvalidEnumValue_ShouldThrowArgumentOutOfRangeException()
    {
        var driver = new Driver(Guid.NewGuid(), "Jane Doe", "+1987654321", "Honda Civic");

        Action act = () => driver.SetStatus((DriverStatus)99);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void UpdateRating_ValidRating_ShouldUpdateRating()
    {
        var driver = new Driver(Guid.NewGuid(), "Jane Doe", "+1987654321", "Honda Civic");
        driver.UpdateRating(4.85);

        driver.Rating.Should().Be(4.85);
    }

    [Theory]
    [InlineData(0.9)]
    [InlineData(5.1)]
    public void UpdateRating_InvalidRating_ShouldThrowArgumentOutOfRangeException(double invalidRating)
    {
        var driver = new Driver(Guid.NewGuid(), "Jane Doe", "+1987654321", "Honda Civic");

        Action act = () => driver.UpdateRating(invalidRating);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
