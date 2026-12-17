using CaptchaKit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StackExchange.Redis;

namespace CaptchaKit.AspNetCore;

/// <summary>Redis-backed store with atomic consumption across application instances.</summary>
public sealed class RedisCaptchaChallengeStore(IConnectionMultiplexer connection, CaptchaKitOptions options) : ICaptchaChallengeStore
{
    private const string TakeScript = "local value = redis.call('GET', KEYS[1]); if value then redis.call('DEL', KEYS[1]); end; return value";

    public async Task StoreAsync(string id, string verificationValue, DateTimeOffset expiresAt, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var ttl = expiresAt - DateTimeOffset.UtcNow;
        if (ttl <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(expiresAt));
        await connection.GetDatabase().StringSetAsync(options.CacheKeyPrefix + id, verificationValue, ttl).WaitAsync(cancellationToken);
    }

    public async Task<string?> TakeAsync(string id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = await connection.GetDatabase().ScriptEvaluateAsync(TakeScript,
            new RedisKey[] { options.CacheKeyPrefix + id }).WaitAsync(cancellationToken);
        return result.IsNull ? null : (string?)result;
    }
}

public static class CaptchaKitRedisExtensions
{
    /// <summary>Configure a shared Redis store. Call after AddCaptchaKit.</summary>
    public static IServiceCollection AddCaptchaKitRedisStore(this IServiceCollection services, string configuration)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configuration);
        services.TryAddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(configuration));
        services.Replace(ServiceDescriptor.Singleton<ICaptchaChallengeStore, RedisCaptchaChallengeStore>());
        return services;
    }
}
