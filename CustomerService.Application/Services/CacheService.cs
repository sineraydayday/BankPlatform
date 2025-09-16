using Microsoft.Extensions.Caching.Memory;
using StackExchange.Redis;
using System.Text.Json;
using System.Diagnostics;
using Microsoft.Extensions.Logging;

namespace CustomerService.Application.Services;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key);
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null);
    Task RemoveAsync(string key);
    Task RemoveByPatternAsync(string pattern);
    Task<bool> ExistsAsync(string key);
    Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null);
}

public class CacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly IDatabase _redis;
    private readonly ILogger<CacheService> _logger;
    private readonly SemaphoreSlim _semaphore;

    public CacheService(
        IMemoryCache memoryCache,
        IConnectionMultiplexer redis,
        ILogger<CacheService> logger)
    {
        _memoryCache = memoryCache;
        _redis = redis.GetDatabase();
        _logger = logger;
        _semaphore = new SemaphoreSlim(Environment.ProcessorCount * 2);
    }

    public async Task<T?> GetAsync<T>(string key)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            if (_memoryCache.TryGetValue(key, out T cachedValue))
            {
                _logger.LogDebug("Cache hit in memory for key {Key}", key);
                return cachedValue;
            }

            var redisValue = await _redis.StringGetAsync(key);
            if (redisValue.HasValue)
            {
                var deserializedValue = JsonSerializer.Deserialize<T>(redisValue);
                if (deserializedValue != null)
                {
                    _memoryCache.Set(key, deserializedValue, TimeSpan.FromMinutes(5));
                    _logger.LogDebug("Cache hit in Redis for key {Key}", key);
                    return deserializedValue;
                }
            }

            _logger.LogDebug("Cache miss for key {Key}", key);
            return default(T);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting cache value for key {Key}", key);
            return default(T);
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogDebug("Cache get operation took {ElapsedMs}ms for key {Key}", stopwatch.ElapsedMilliseconds, key);
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await _semaphore.WaitAsync();

            _memoryCache.Set(key, value, expiration ?? TimeSpan.FromMinutes(5));

            var serializedValue = JsonSerializer.Serialize(value);
            await _redis.StringSetAsync(key, serializedValue, expiration ?? TimeSpan.FromHours(1));

            _logger.LogDebug("Cache set for key {Key} with expiration {Expiration}", key, expiration);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting cache value for key {Key}", key);
        }
        finally
        {
            _semaphore.Release();
            stopwatch.Stop();
            _logger.LogDebug("Cache set operation took {ElapsedMs}ms for key {Key}", stopwatch.ElapsedMilliseconds, key);
        }
    }

    public async Task RemoveAsync(string key)
    {
        try
        {
            _memoryCache.Remove(key);

            await _redis.KeyDeleteAsync(key);

            _logger.LogDebug("Cache removed for key {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing cache value for key {Key}", key);
        }
    }

    public async Task RemoveByPatternAsync(string pattern)
    {
        try
        {
            var server = _redis.Multiplexer.GetServer(_redis.Multiplexer.GetEndPoints().First());
            var keys = server.Keys(pattern: pattern);
            
            if (keys.Any())
            {
                await _redis.KeyDeleteAsync(keys.ToArray());
                _logger.LogDebug("Cache removed for pattern {Pattern}, {Count} keys deleted", pattern, keys.Count());
            }


            _logger.LogWarning("Memory cache pattern removal not implemented for pattern {Pattern}", pattern);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing cache values for pattern {Pattern}", pattern);
        }
    }

    public async Task<bool> ExistsAsync(string key)
    {
        try
        {
            if (_memoryCache.TryGetValue(key, out _))
            {
                return true;
            }

            return await _redis.KeyExistsAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking cache existence for key {Key}", key);
            return false;
        }
    }

    public async Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null)
    {
        var cachedValue = await GetAsync<T>(key);
        if (cachedValue != null)
        {
            return cachedValue;
        }

        var value = await factory();
        if (value != null)
        {
            await SetAsync(key, value, expiration);
        }

        return value;
    }
}
