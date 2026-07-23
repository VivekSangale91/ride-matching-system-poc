using System.Collections.Concurrent;
using System.Text.Json;
using RideMatching.Application.Common.Interfaces;

namespace RideMatching.Infrastructure.Services;

public class InMemoryIdempotencyService : IIdempotencyService
{
    private record IdempotencyEntry(string Json, DateTime ExpiryUtc);
    private readonly ConcurrentDictionary<string, IdempotencyEntry> _store = new();
    private readonly TimeSpan _defaultTtl = TimeSpan.FromHours(24);

    public Task<bool> HasBeenProcessedAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        CleanupExpired();
        if (_store.TryGetValue(idempotencyKey, out var entry))
        {
            if (entry.ExpiryUtc > DateTime.UtcNow)
            {
                return Task.FromResult(true);
            }
            _store.TryRemove(idempotencyKey, out _);
        }

        return Task.FromResult(false);
    }

    public Task MarkAsProcessedAsync(string idempotencyKey, object response, CancellationToken cancellationToken = default)
    {
        CleanupExpired();
        string json = response is string str ? str : JsonSerializer.Serialize(response);
        var entry = new IdempotencyEntry(json, DateTime.UtcNow.Add(_defaultTtl));
        _store[idempotencyKey] = entry;
        return Task.CompletedTask;
    }

    public Task<TResponse?> GetCachedResponseAsync<TResponse>(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        CleanupExpired();
        if (_store.TryGetValue(idempotencyKey, out var entry) && entry.ExpiryUtc > DateTime.UtcNow)
        {
            if (typeof(TResponse) == typeof(string))
            {
                return Task.FromResult((TResponse?)(object)entry.Json);
            }

            var response = JsonSerializer.Deserialize<TResponse>(entry.Json);
            return Task.FromResult(response);
        }

        return Task.FromResult<TResponse?>(default);
    }

    private void CleanupExpired()
    {
        if (_store.Count > 1000)
        {
            var now = DateTime.UtcNow;
            foreach (var kvp in _store)
            {
                if (kvp.Value.ExpiryUtc <= now)
                {
                    _store.TryRemove(kvp.Key, out _);
                }
            }
        }
    }
}
