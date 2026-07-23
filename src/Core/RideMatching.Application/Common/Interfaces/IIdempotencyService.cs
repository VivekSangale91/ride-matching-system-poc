namespace RideMatching.Application.Common.Interfaces;

public interface IIdempotencyService
{
    Task<bool> HasBeenProcessedAsync(string idempotencyKey, CancellationToken cancellationToken = default);
    Task MarkAsProcessedAsync(string idempotencyKey, object response, CancellationToken cancellationToken = default);
    Task<TResponse?> GetCachedResponseAsync<TResponse>(string idempotencyKey, CancellationToken cancellationToken = default);
}
