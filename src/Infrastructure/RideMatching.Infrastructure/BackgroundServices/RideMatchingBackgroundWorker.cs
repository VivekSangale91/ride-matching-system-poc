using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RideMatching.Application.Common.Interfaces;

namespace RideMatching.Infrastructure.BackgroundServices;

public class RideMatchingBackgroundWorker : BackgroundService
{
    private const int MaxMatchAttempts = 5;
    private readonly IMatchingChannel _matchingChannel;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<RideMatchingBackgroundWorker> _logger;

    public RideMatchingBackgroundWorker(
        IMatchingChannel matchingChannel,
        IServiceProvider serviceProvider,
        ILogger<RideMatchingBackgroundWorker> logger)
    {
        _matchingChannel = matchingChannel;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Ride Matching Background Worker initialized and listening...");

        await foreach (var taskItem in _matchingChannel.ReadRideIdForMatchingAsync(stoppingToken))
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var matchingEngine = scope.ServiceProvider.GetRequiredService<IRideMatchingEngine>();

                _logger.LogDebug("Processing queued match retry (Attempt {Attempt}/{MaxAttempts}) for Ride {RideId}",
                    taskItem.AttemptCount, MaxMatchAttempts, taskItem.RideId);

                bool matched = await matchingEngine.TryMatchRideAsync(taskItem.RideId, stoppingToken);

                if (!matched && taskItem.AttemptCount < MaxMatchAttempts)
                {
                    int delayMs = (int)Math.Min(1000 * Math.Pow(2, taskItem.AttemptCount - 1), 10000);
                    
                    _ = Task.Run(async () =>
                    {
                        try
                        {
                            await Task.Delay(delayMs, stoppingToken);
                            await _matchingChannel.QueueRideForMatchingAsync(taskItem.RideId, taskItem.AttemptCount + 1, stoppingToken);
                        }
                        catch (OperationCanceledException) { }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, "Failed to re-queue match retry for Ride {RideId}", taskItem.RideId);
                        }
                    }, stoppingToken);
                }
                else if (!matched)
                {
                    _logger.LogWarning("Ride {RideId} reached maximum match attempt limit ({MaxAttempts}). Giving up background retry.",
                        taskItem.RideId, MaxMatchAttempts);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error occurred during background matching for Ride {RideId}", taskItem.RideId);
            }
        }
    }
}
