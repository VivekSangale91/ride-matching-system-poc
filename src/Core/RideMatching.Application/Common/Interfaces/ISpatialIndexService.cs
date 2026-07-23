namespace RideMatching.Application.Common.Interfaces;

public interface ISpatialIndexService
{
    void UpdateDriverLocation(Guid driverId, double latitude, double longitude);
    void RemoveDriver(Guid driverId);
    IReadOnlyList<(Guid DriverId, double DistanceKm)> FindNearestAvailableDrivers(double latitude, double longitude, double radiusKm, int maxCount = 10);
    IReadOnlyList<(Guid DriverId, double DistanceKm)> FindNearbyDrivers(double latitude, double longitude, double radiusKm);
}
