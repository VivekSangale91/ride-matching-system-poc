namespace RideMatching.Application.Common.Interfaces;

public interface IRideMatchingEngine
{
    Task<bool> TryMatchRideAsync(Guid rideId, CancellationToken cancellationToken = default);
}
