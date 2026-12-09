using Aether.Data.Abstractions;
using Aether.Framework.Permissions;
using Aether.Modules.Inventory.Configurations;
using Aether.Modules.Inventory.Endpoints;
using Aether.Modules.Inventory.Permissions;
using Aether.Modules.Inventory.Repositories;
using Aether.Modules.Inventory.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Modules.Inventory;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryModule(this IServiceCollection services)
    {
        services.AddSingleton<IEntityConfigurationContributor, InventoryEntityConfigurationContributor>();
        services.AddSingleton<IPermissionDefinitionContributor, InventoryPermissionContributor>();
        services.AddScoped<IInventoryRepository, InventoryRepository>();
        services.AddScoped<IInventoryService, InventoryService>();
        return services;
    }

    public static IEndpointRouteBuilder MapInventoryModule(this IEndpointRouteBuilder app)
    {
        app.MapInventoryEndpoints();
        return app;
    }
}
