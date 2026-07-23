using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RideMatching.Application.Common.Interfaces;
using RideMatching.Domain.Enums;

namespace RideMatching.Infrastructure.Services;

public class RideMatchingEngine : IRideMatchingEngine
{
    private readonly IRideRequestRepository _rideRepository;
    private readonly IDriverRepository _driverRepository;
    private readonly ISpatialIndexService _spatialIndex;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<RideMatchingEngine> _logger;

    private static readonly ConcurrentDictionary<Guid, SemaphoreSlim> DriverLocks = new();

    public RideMatchingEngine(
        IRideRequestRepository rideRepository,
        IDriverRepository driverRepository,
        ISpatialIndexService spatialIndex,
        IUnitOfWork unitOfWork,
        ILogger<RideMatchingEngine> logger)
    {
        _rideRepository = rideRepository;
        _driverRepository = driverRepository;
        _spatialIndex = spatialIndex;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<bool> TryMatchRideAsync(Guid rideId, CancellationToken cancellationToken = default)
    {
        var ride = await _rideRepository.GetRideByIdAsync(rideId, cancellationToken);
        if (ride == null || ride.Status != RideStatus.Requested)
        {
            return false;
        }

        var candidateDrivers = _spatialIndex.FindNearestAvailableDrivers(
            ride.PickupLocation.Latitude,
            ride.PickupLocation.Longitude,
            radiusKm: 10.0,
            maxCount: 15
        );

        foreach (var (driverId, distanceKm) in candidateDrivers)
        {
            var driverLock = DriverLocks.GetOrAdd(driverId, _ => new SemaphoreSlim(1, 1));
            bool acquired = await driverLock.WaitAsync(TimeSpan.FromMilliseconds(500), cancellationToken);
            if (!acquired)
            {
                continue;
            }

            try
            {
                var driver = await _driverRepository.GetDriverByIdAsync(driverId, cancellationToken);
                if (driver != null && driver.Status == DriverStatus.Online)
                {
                    ride.AssignDriver(driver.Id, distanceKm);
                    driver.SetStatus(DriverStatus.OnTrip);

                    await _rideRepository.UpdateRideAsync(ride, cancellationToken);
                    await _driverRepository.UpdateDriverAsync(driver, cancellationToken);

                    // Commit DB transaction first
                    await _unitOfWork.SaveChangesAsync(cancellationToken);

                    // Update spatial index only AFTER successful DB commit
                    _spatialIndex.RemoveDriver(driver.Id);

                    _logger.LogInformation("Successfully matched Ride {RideId} with Driver {DriverId} (Distance: {DistanceKm:F2} km)",
                        ride.Id, driver.Id, distanceKm);

                    return true;
                }
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency collision when matching Ride {RideId} with Driver {DriverId}. Trying next candidate.", rideId, driverId);
                var reloadedRide = await _rideRepository.GetRideByIdAsync(rideId, cancellationToken);
                if (reloadedRide != null)
                {
                    ride = reloadedRide;
                }
            }
            finally
            {
                driverLock.Release();

                if (driverLock.CurrentCount == 1)
                {
                    DriverLocks.TryRemove(driverId, out _);
                }
            }
        }

        _logger.LogInformation("No available online driver found for Ride {RideId} within radius", rideId);
        return false;
    }
}
