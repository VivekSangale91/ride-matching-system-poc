using FluentAssertions;
using RideMatching.Domain.Services;
using Xunit;

namespace RideMatching.UnitTests.DomainTests;

public class FareCalculatorTests
{
    [Theory]
    [InlineData(0.0, 3.50)]
    [InlineData(1.0, 5.30)]
    [InlineData(10.0, 21.50)]
    [InlineData(5.5, 13.40)]
    public void CalculateFare_ValidDistances_ShouldCalculateCorrectFare(double distanceKm, decimal expectedFare)
    {
        var calculator = new DefaultFareCalculator();
        decimal fare = calculator.CalculateFare(distanceKm);
        fare.Should().Be(expectedFare);
    }

    [Fact]
    public void CalculateFare_NegativeDistance_ShouldThrowArgumentOutOfRangeException()
    {
        var calculator = new DefaultFareCalculator();
        Action act = () => calculator.CalculateFare(-1.0);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }
}
