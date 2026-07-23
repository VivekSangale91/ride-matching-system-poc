using System.Collections.Concurrent;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Domain.ValueObjects;

namespace RideMatching.Infrastructure.Services;

public class InMemorySpatialIndexService : ISpatialIndexService
{
    private readonly ConcurrentDictionary<Guid, Location> _driverLocations = new();

    public void UpdateDriverLocation(Guid driverId, double latitude, double longitude)
    {
        var location = new Location(latitude, longitude);
        _driverLocations[driverId] = location;
    }

    public void RemoveDriver(Guid driverId)
    {
        _driverLocations.TryRemove(driverId, out _);
    }

    public IReadOnlyList<(Guid DriverId, double DistanceKm)> FindNearestAvailableDrivers(double latitude, double longitude, double radiusKm, int maxCount = 10)
    {
        var targetLocation = new Location(latitude, longitude);

        return _driverLocations
            .Select(kvp => (DriverId: kvp.Key, DistanceKm: targetLocation.DistanceToInKm(kvp.Value)))
            .Where(x => x.DistanceKm <= radiusKm)
            .OrderBy(x => x.DistanceKm)
            .Take(maxCount)
            .ToList()
            .AsReadOnly();
    }

    public IReadOnlyList<(Guid DriverId, double DistanceKm)> FindNearbyDrivers(double latitude, double longitude, double radiusKm)
    {
        return FindNearestAvailableDrivers(latitude, longitude, radiusKm, maxCount: 100);
    }
}
