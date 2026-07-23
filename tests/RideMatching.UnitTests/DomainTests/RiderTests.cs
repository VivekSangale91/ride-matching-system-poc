using FluentAssertions;
using RideMatching.Domain.Entities;
using RideMatching.Domain.Exceptions;
using Xunit;

namespace RideMatching.UnitTests.DomainTests;

public class RiderTests
{
    [Fact]
    public void Constructor_ValidParameters_ShouldInitializeRider()
    {
        var id = Guid.NewGuid();
        var rider = new Rider(id, " John Smith ", " +15551234567 ", " rider@example.com ");

        rider.Id.Should().Be(id);
        rider.Name.Should().Be("John Smith");
        rider.Phone.Should().Be("+15551234567");
        rider.Email.Should().Be("rider@example.com");
        rider.Rating.Should().Be(5.0);
    }

    [Theory]
    [InlineData("", "+15551234567", "rider@example.com")]
    [InlineData("John Smith", "", "rider@example.com")]
    public void Constructor_InvalidParameters_ShouldThrowArgumentException(string name, string phone, string email)
    {
        Action act = () => _ = new Rider(Guid.NewGuid(), name, phone, email);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Constructor_InvalidEmailFormat_ShouldThrowDomainException()
    {
        Action act = () => _ = new Rider(Guid.NewGuid(), "John Smith", "+15551234567", "invalid-email");
        act.Should().Throw<DomainException>().WithMessage("*Invalid email format*");
    }

    [Fact]
    public void UpdateProfile_ValidParameters_ShouldUpdateProfile()
    {
        var rider = new Rider(Guid.NewGuid(), "John Smith", "+15551234567", "rider@example.com");
        rider.UpdateProfile("Johnathan Smith", "+15559876543", "newemail@example.com");

        rider.Name.Should().Be("Johnathan Smith");
        rider.Phone.Should().Be("+15559876543");
        rider.Email.Should().Be("newemail@example.com");
    }

    [Fact]
    public void UpdateRating_ValidRating_ShouldUpdateRating()
    {
        var rider = new Rider(Guid.NewGuid(), "John Smith", "+15551234567", "rider@example.com");
        rider.UpdateRating(4.92);

        rider.Rating.Should().Be(4.92);
    }
}
