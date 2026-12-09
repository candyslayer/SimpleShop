using Aether.Data.Abstractions;
using Aether.Framework.Permissions;
using Aether.Modules.Order.Services;
using Aether.Modules.Platform.Configurations;
using Aether.Modules.Platform.Endpoints;
using Aether.Modules.Platform.Permissions;
using Aether.Modules.Platform.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Modules.Platform;

public static class DependencyInjection
{
    public static IServiceCollection AddPlatformModule(this IServiceCollection services)
    {
        services.AddSingleton<IEntityConfigurationContributor, PlatformEntityConfigurationContributor>();
        services.AddSingleton<IPermissionDefinitionContributor, PlatformPermissionContributor>();
        services.AddHttpContextAccessor();
        services.AddScoped<IWechatPayConfigProvider, PlatformWechatPayConfigProvider>();
        services.AddScoped<IPlatformService, PlatformService>();
        return services;
    }

    public static IEndpointRouteBuilder MapPlatformModule(this IEndpointRouteBuilder app)
    {
        app.MapPlatformSystemEndpoints();
        app.MapPlatformWechatSmsEndpoints();
        return app;
    }
}
