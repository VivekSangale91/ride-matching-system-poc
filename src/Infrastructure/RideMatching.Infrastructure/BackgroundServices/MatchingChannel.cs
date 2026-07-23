using System.Threading.Channels;
using RideMatching.Application.Common.Interfaces;

namespace RideMatching.Infrastructure.BackgroundServices;

public class MatchingChannel : IMatchingChannel
{
    private readonly Channel<RideMatchingTask> _channel = Channel.CreateBounded<RideMatchingTask>(new BoundedChannelOptions(1000)
    {
        FullMode = BoundedChannelFullMode.Wait,
        SingleReader = false,
        SingleWriter = false
    });

    public ValueTask QueueRideForMatchingAsync(Guid rideId, int attemptCount = 1, CancellationToken cancellationToken = default)
    {
        return _channel.Writer.WriteAsync(new RideMatchingTask(rideId, attemptCount), cancellationToken);
    }

    public IAsyncEnumerable<RideMatchingTask> ReadRideIdForMatchingAsync(CancellationToken cancellationToken = default)
    {
        return _channel.Reader.ReadAllAsync(cancellationToken);
    }
}
