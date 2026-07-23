namespace RideMatching.Application.Common.Interfaces;

public record RideMatchingTask(Guid RideId, int AttemptCount = 1);

public interface IMatchingChannel
{
    ValueTask QueueRideForMatchingAsync(Guid rideId, int attemptCount = 1, CancellationToken cancellationToken = default);
    IAsyncEnumerable<RideMatchingTask> ReadRideIdForMatchingAsync(CancellationToken cancellationToken = default);
}
