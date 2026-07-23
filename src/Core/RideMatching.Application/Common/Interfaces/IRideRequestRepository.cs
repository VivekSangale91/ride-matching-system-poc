using RideMatching.Domain.Entities;

namespace RideMatching.Application.Common.Interfaces;

public interface IRideRequestRepository
{
    Task<RideRequest?> GetRideByIdAsync(Guid rideId, CancellationToken cancellationToken = default);
    Task AddRideAsync(RideRequest ride, CancellationToken cancellationToken = default);
    Task UpdateRideAsync(RideRequest ride, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RideRequest>> GetPendingRidesAsync(int page = 1, int pageSize = 50, CancellationToken cancellationToken = default);
}
