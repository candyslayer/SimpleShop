using Aether.Data.Abstractions;
using Aether.Framework.Permissions;
using Aether.Modules.Content.Configurations;
using Aether.Modules.Content.Endpoints;
using Aether.Modules.Content.Permissions;
using Aether.Modules.Content.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Modules.Content;

public static class DependencyInjection
{
    public static IServiceCollection AddContentModule(this IServiceCollection services)
    {
        services.AddSingleton<IEntityConfigurationContributor, ContentEntityConfigurationContributor>();
        services.AddSingleton<IPermissionDefinitionContributor, ContentAdminPermissionContributor>();
        services.AddScoped<IContentService, ContentService>();
        services.AddScoped<IContentAdminService, ContentAdminService>();
        return services;
    }

    public static IEndpointRouteBuilder MapContentModule(this IEndpointRouteBuilder app)
    {
        app.MapContentEndpoints();
        app.MapContentAdminEndpoints();
        return app;
    }
}
