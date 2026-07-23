using FluentAssertions;
using RideMatching.Infrastructure.BackgroundServices;
using RideMatching.Infrastructure.Services;
using Xunit;

namespace RideMatching.UnitTests.InfrastructureTests;

public class IdempotencyAndChannelTests
{
    [Fact]
    public async Task IdempotencyService_ProcessKey_ShouldStoreAndRetrieveResponse()
    {
        var service = new InMemoryIdempotencyService();
        string key = "test-key-123";

        bool before = await service.HasBeenProcessedAsync(key);
        before.Should().BeFalse();

        var payload = new { Message = "Success", Code = 200 };
        await service.MarkAsProcessedAsync(key, payload);

        bool after = await service.HasBeenProcessedAsync(key);
        after.Should().BeTrue();

        var cached = await service.GetCachedResponseAsync<object>(key);
        cached.Should().NotBeNull();
    }

    [Fact]
    public async Task MatchingChannel_QueueAndRead_ShouldPassTaskItems()
    {
        var channel = new MatchingChannel();
        var rideId = Guid.NewGuid();

        await channel.QueueRideForMatchingAsync(rideId, attemptCount: 1);

        var reader = channel.ReadRideIdForMatchingAsync();
        await foreach (var taskItem in reader)
        {
            taskItem.RideId.Should().Be(rideId);
            taskItem.AttemptCount.Should().Be(1);
            break;
        }
    }
}
