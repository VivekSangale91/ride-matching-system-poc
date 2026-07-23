using RideMatching.Domain.Exceptions;

namespace RideMatching.Domain.ValueObjects;

public sealed record Location
{
    public double Latitude { get; init; }
    public double Longitude { get; init; }

    public Location(double latitude, double longitude)
    {
        if (latitude < -90.0 || latitude > 90.0 || longitude < -180.0 || longitude > 180.0)
        {
            throw new InvalidLocationException(latitude, longitude);
        }

        Latitude = latitude;
        Longitude = longitude;
    }

    /// <summary>
    /// Calculates the distance in kilometers between two geographic coordinates using the Haversine formula.
    /// </summary>
    public double DistanceToInKm(Location target)
    {
        ArgumentNullException.ThrowIfNull(target);

        const double earthRadiusKm = 6371.0;

        double dLat = ToRadians(target.Latitude - Latitude);
        double dLon = ToRadians(target.Longitude - Longitude);

        double a = Math.Sin(dLat / 2.0) * Math.Sin(dLat / 2.0) +
                   Math.Cos(ToRadians(Latitude)) * Math.Cos(ToRadians(target.Latitude)) *
                   Math.Sin(dLon / 2.0) * Math.Sin(dLon / 2.0);

        double c = 2.0 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1.0 - a));
        return earthRadiusKm * c;
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;
}
