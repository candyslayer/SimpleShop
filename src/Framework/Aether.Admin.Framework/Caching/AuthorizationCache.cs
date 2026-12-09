using System.Text.Json;
using Aether.Security.Models;
using StackExchange.Redis;

namespace Aether.Framework.Caching;

public interface IAuthorizationCache
{
    Task<IdentityState?> GetIdentityAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task SetIdentityAsync(IdentityState identity, CancellationToken ct);
    Task InvalidateIdentityAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<AuthorizationSnapshot?> GetAsync(IdentityState identity, CancellationToken ct);
    Task SetAsync(IdentityState identity, AuthorizationSnapshot snapshot, CancellationToken ct);
}

public interface IAetherRedisState
{
    bool Connected { get; }
}

public sealed class AetherRedisState(IConnectionMultiplexer? connection) : IAetherRedisState
{
    public bool Connected => connection?.IsConnected == true;
}

public sealed class RedisAuthorizationCache(IConnectionMultiplexer? redis) : IAuthorizationCache
{
    private static string IdentityKey(Guid tenantId, Guid userId) => $"aether:identity:{tenantId}:{userId}";
    private static string Key(IdentityState s) => $"aether:permission:{s.TenantId}:{s.PermissionVersion}:{s.UserId}:{s.SecurityStamp}";

    public async Task<IdentityState?> GetIdentityAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        if (redis is null) return null;
        try
        {
            var json = await redis.GetDatabase().StringGetAsync(IdentityKey(tenantId, userId)).WaitAsync(ct);
            return json.IsNullOrEmpty ? null : JsonSerializer.Deserialize(json.ToString(), FrameworkJsonContext.Default.IdentityState);
        }
        catch (Exception ex) when (ex is RedisException or JsonException)
        {
            return null;
        }
    }

    public async Task SetIdentityAsync(IdentityState identity, CancellationToken ct)
    {
        if (redis is null) return;
        try
        {
            await redis.GetDatabase().StringSetAsync(
                IdentityKey(identity.TenantId, identity.UserId),
                JsonSerializer.Serialize(identity, FrameworkJsonContext.Default.IdentityState),
                TimeSpan.FromSeconds(30)).WaitAsync(ct);
        }
        catch (RedisException)
        {
            /* Database remains the authoritative fallback. */
        }
    }

    public async Task InvalidateIdentityAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        if (redis is null) return;
        try
        {
            await redis.GetDatabase().KeyDeleteAsync(IdentityKey(tenantId, userId)).WaitAsync(ct);
        }
        catch (RedisException)
        {
            /* Short TTL ensures eventual consistency if Redis delete fails. */
        }
    }

    public async Task<AuthorizationSnapshot?> GetAsync(IdentityState identity, CancellationToken ct)
    {
        if (redis is null) return null;
        try
        {
            var json = await redis.GetDatabase().StringGetAsync(Key(identity)).WaitAsync(ct);
            return json.IsNullOrEmpty ? null : JsonSerializer.Deserialize(json.ToString(), FrameworkJsonContext.Default.AuthorizationSnapshot);
        }
        catch (Exception ex) when (ex is RedisException or JsonException)
        {
            return null;
        }
    }

    public async Task SetAsync(IdentityState identity, AuthorizationSnapshot snapshot, CancellationToken ct)
    {
        if (redis is null) return;
        try
        {
            await redis.GetDatabase().StringSetAsync(
                Key(identity),
                JsonSerializer.Serialize(snapshot, FrameworkJsonContext.Default.AuthorizationSnapshot),
                TimeSpan.FromMinutes(5)).WaitAsync(ct);
        }
        catch (RedisException)
        {
            /* Database remains the authoritative fallback. */
        }
    }
}
