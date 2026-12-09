using Aether.Data.Context;
using Aether.Framework.Caching;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Aether.Host;

public sealed class DatabaseHealthCheck(AppDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await db.Database.CanConnectAsync(cancellationToken);
            return canConnect ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy("Database unavailable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database unavailable.", ex);
        }
    }
}

public sealed class RedisHealthCheck(IAetherRedisState state) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        => Task.FromResult(state.Connected ? HealthCheckResult.Healthy() : HealthCheckResult.Degraded("Redis disabled or unavailable; authorization uses database fallback."));
}
