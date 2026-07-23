namespace RideMatching.Domain.Services;

public interface IFareCalculator
{
    decimal CalculateFare(double distanceKm);
}

public class DefaultFareCalculator : IFareCalculator
{
    private const decimal BaseFare = 3.50m;
    private const decimal PerKmRate = 1.80m;

    public decimal CalculateFare(double distanceKm)
    {
        if (distanceKm < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(distanceKm), "Distance cannot be negative.");
        }

        decimal calculated = BaseFare + ((decimal)distanceKm * PerKmRate);
        return Math.Round(calculated, 2);
    }
}
