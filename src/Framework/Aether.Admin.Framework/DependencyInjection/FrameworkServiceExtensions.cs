using Aether.Framework.Caching;
using Aether.Framework.Permissions;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace Aether.Framework.DependencyInjection;

public static class FrameworkServiceExtensions
{
    public static IServiceCollection AddAetherFramework(this IServiceCollection services, string? redisConfiguration)
    {
        IConnectionMultiplexer? redis = null;
        if (!string.IsNullOrWhiteSpace(redisConfiguration))
        {
            var options = ConfigurationOptions.Parse(redisConfiguration);
            options.AbortOnConnectFail = false;
            redis = ConnectionMultiplexer.Connect(options);
            services.AddSingleton(redis);
        }

        var redisState = new AetherRedisState(redis);
        services.AddSingleton<IAetherRedisState>(redisState);
        services.AddSingleton<IAuthorizationCache>(new RedisAuthorizationCache(redis));
        services.AddSingleton<IPermissionRegistry, PermissionRegistry>();

        return services;
    }
}
