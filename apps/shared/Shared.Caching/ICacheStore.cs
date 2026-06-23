namespace Shared.Caching;

/// <summary>
/// Typed async wrapper over a distributed (Redis) cache — JSON-serialized values, optional TTL.
/// Used both as a real cache (e.g. catalog reads) and as a primary store (e.g. the basket).
/// </summary>
public interface ICacheStore
{
    Task<T?> GetAsync<T>(string key, CancellationToken ct = default);
    Task SetAsync<T>(string key, T value, TimeSpan? ttl = null, CancellationToken ct = default);
    Task RemoveAsync(string key, CancellationToken ct = default);

    /// <summary>Return the cached value, or compute + store it (cache-aside) if missing.</summary>
    Task<T> GetOrSetAsync<T>(string key, Func<CancellationToken, Task<T>> factory, TimeSpan? ttl = null, CancellationToken ct = default);
}
