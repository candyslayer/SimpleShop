using Aether.Data.Abstractions;
using Aether.Framework.Permissions;
using Aether.Modules.Marketing.Configurations;
using Aether.Modules.Marketing.Endpoints;
using Aether.Modules.Marketing.Permissions;
using Aether.Modules.Marketing.Repositories;
using Aether.Modules.Marketing.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Modules.Marketing;

public static class DependencyInjection
{
    public static IServiceCollection AddMarketingModule(this IServiceCollection services)
    {
        services.AddSingleton<IEntityConfigurationContributor, MarketingEntityConfigurationContributor>();
        services.AddSingleton<IPermissionDefinitionContributor, MarketingAdminPermissionContributor>();
        services.AddScoped<IMarketingRepository, MarketingRepository>();
        services.AddScoped<IMarketingService, MarketingService>();
        services.AddScoped<IMarketingAdminService, MarketingAdminService>();
        services.AddScoped<IActivityService, ActivityService>();
        return services;
    }

    public static IEndpointRouteBuilder MapMarketingModule(this IEndpointRouteBuilder app)
    {
        app.MapMarketingEndpoints();
        app.MapMarketingAdminEndpoints();
        app.MapActivityEndpoints();
        return app;
    }
}
