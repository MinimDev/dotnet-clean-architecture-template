using System.Collections.Concurrent;
using CleanArchitecture.Application.Common.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CleanArchitecture.Infrastructure.Shared.Services;

/// <summary>
/// Implementasi <see cref="IIdempotencyService"/> menggunakan <see cref="IMemoryCache"/>
/// dilengkapi per-key in-flight <see cref="SemaphoreSlim"/> ber-reference-count untuk mencegah
/// race condition pada pengiriman duplikat paralel tanpa kebocoran memori.
///
/// Catatan Arsitektur: Untuk deployment multi-instance (multiple pods/servers),
/// ganti implementasi ini dengan <c>IDistributedCache</c> + distributed lock (Redis).
/// </summary>
public class IdempotencyService : IIdempotencyService
{
    private const string CacheKeyPrefix = "idempotency:";

    private readonly IMemoryCache _cache;
    private readonly ILogger<IdempotencyService> _logger;
    private readonly TimeSpan _cacheDuration;
    private readonly ConcurrentDictionary<string, LockEntry> _locks = new(StringComparer.Ordinal);
    private readonly object _lockTableSync = new();

    public IdempotencyService(
        IMemoryCache cache,
        IConfiguration configuration,
        ILogger<IdempotencyService> logger)
    {
        _cache = cache;
        _logger = logger;

        var configuredHours = configuration.GetValue<int>("Idempotency:CacheDurationHours", 24);
        _cacheDuration = TimeSpan.FromHours(configuredHours);

        _logger.LogDebug("[IdempotencyService] Initialized dengan cache duration: {Duration}", _cacheDuration);
    }

    /// <inheritdoc/>
    public async Task<IAsyncDisposable> AcquireLockAsync(string scopedKey, CancellationToken cancellationToken = default)
    {
        var cacheKey = BuildCacheKey(scopedKey);
        LockEntry entry;

        lock (_lockTableSync)
        {
            entry = _locks.GetOrAdd(cacheKey, static _ => new LockEntry());
            entry.RefCount++;
        }

        try
        {
            await entry.Semaphore.WaitAsync(cancellationToken);
            return new Releaser(this, cacheKey, entry);
        }
        catch
        {
            ReleaseRef(cacheKey, entry, releaseSemaphore: false);
            throw;
        }
    }

    /// <inheritdoc/>
    public Task<IdempotencyResult?> GetCachedResponseAsync(string scopedKey)
    {
        var cacheKey = BuildCacheKey(scopedKey);
        _cache.TryGetValue(cacheKey, out IdempotencyResult? result);
        return Task.FromResult(result);
    }

    /// <inheritdoc/>
    public Task CacheResponseAsync(string scopedKey, string serializedResponse, TimeSpan ttl, string? requestHash = null)
    {
        var cacheKey = BuildCacheKey(scopedKey);
        var effectiveTtl = _cacheDuration;

        var result = new IdempotencyResult(serializedResponse, DateTime.UtcNow, requestHash);

        var cacheOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = effectiveTtl,
            Priority = CacheItemPriority.Normal,
            Size = 1
        };

        _cache.Set(cacheKey, result, cacheOptions);

        _logger.LogDebug("[IdempotencyService] Cached response untuk key '{Key}', expires in {Hours}h",
            cacheKey, effectiveTtl.TotalHours);

        return Task.CompletedTask;
    }

    private void ReleaseRef(string cacheKey, LockEntry entry, bool releaseSemaphore)
    {
        if (releaseSemaphore)
        {
            entry.Semaphore.Release();
        }

        lock (_lockTableSync)
        {
            entry.RefCount--;
            if (entry.RefCount <= 0)
            {
                _locks.TryRemove(cacheKey, out _);
            }
        }
    }

    private static string BuildCacheKey(string scopedKey) =>
        $"{CacheKeyPrefix}{scopedKey.Trim()}";

    private sealed class LockEntry
    {
        public SemaphoreSlim Semaphore { get; } = new(1, 1);
        public int RefCount;
    }

    private sealed class Releaser(IdempotencyService owner, string cacheKey, LockEntry entry) : IAsyncDisposable
    {
        private int _disposed;

        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
            {
                owner.ReleaseRef(cacheKey, entry, releaseSemaphore: true);
            }
            return ValueTask.CompletedTask;
        }
    }
}
