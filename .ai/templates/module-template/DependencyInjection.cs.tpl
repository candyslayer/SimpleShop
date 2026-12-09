using Aether.Data.Abstractions;
using Aether.Framework.Permissions;
using Aether.Modules.__Module__.Configurations;
using Aether.Modules.__Module__.Endpoints;
using Aether.Modules.__Module__.Permissions;
using Aether.Modules.__Module__.Repositories;
using Aether.Modules.__Module__.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Modules.__Module__;

public static class DependencyInjection
{
    public static IServiceCollection Add__Module__Module(this IServiceCollection services)
    {
        services.AddSingleton<IEntityConfigurationContributor, __Module__EntityConfigurationContributor>();
        services.AddSingleton<IPermissionDefinitionContributor, __Module__PermissionContributor>();
        services.AddScoped<I__Entity__Repository, __Entity__Repository>();
        services.AddScoped<I__Entity__Service, __Entity__Service>();
        return services;
    }

    public static IEndpointRouteBuilder Map__Module__Module(this IEndpointRouteBuilder app)
    {
        app.Map__Entity__Endpoints();
        return app;
    }
}
