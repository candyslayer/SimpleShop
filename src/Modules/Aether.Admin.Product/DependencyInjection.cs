using Aether.Data.Abstractions;
using Aether.Framework.Permissions;
using Aether.Modules.Product.Configurations;
using Aether.Modules.Product.Endpoints;
using Aether.Modules.Product.Permissions;
using Aether.Modules.Product.Repositories;
using Aether.Modules.Product.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Modules.Product;

public static class DependencyInjection
{
    public static IServiceCollection AddProductModule(this IServiceCollection services)
    {
        services.AddSingleton<IEntityConfigurationContributor, ProductEntityConfigurationContributor>();
        services.AddSingleton<IPermissionDefinitionContributor, ProductAdminPermissionContributor>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IProductAdminService, ProductAdminService>();
        return services;
    }

    public static IEndpointRouteBuilder MapProductModule(this IEndpointRouteBuilder app)
    {
        app.MapProductEndpoints();
        app.MapProductAdminEndpoints();
        return app;
    }
}
