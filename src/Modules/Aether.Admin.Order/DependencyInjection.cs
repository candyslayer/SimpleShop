using Aether.Data.Abstractions;
using Aether.Framework.Permissions;
using Aether.Modules.Order.Configurations;
using Aether.Modules.Order.Endpoints;
using Aether.Modules.Order.Permissions;
using Aether.Modules.Order.Repositories;
using Aether.Modules.Order.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Modules.Order;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderModule(this IServiceCollection services)
    {
        services.AddSingleton<IEntityConfigurationContributor, OrderEntityConfigurationContributor>();
        services.AddSingleton<IPermissionDefinitionContributor, OrderAdminPermissionContributor>();
        services.AddHttpClient(WechatPayGateway.HttpClientName, client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });
        services.AddScoped<IWechatPayGateway, WechatPayGateway>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IOrderAdminService, OrderAdminService>();
        return services;
    }

    public static IEndpointRouteBuilder MapOrderModule(this IEndpointRouteBuilder app)
    {
        app.MapOrderEndpoints();
        app.MapOrderAdminEndpoints();
        return app;
    }
}
