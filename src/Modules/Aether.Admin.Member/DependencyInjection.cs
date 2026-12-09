using Aether.Data.Abstractions;
using Aether.Framework.Permissions;
using Aether.Modules.Member.Auth;
using Aether.Modules.Member.Configurations;
using Aether.Modules.Member.Endpoints;
using Aether.Modules.Member.Permissions;
using Aether.Modules.Member.Repositories;
using Aether.Modules.Member.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Aether.Modules.Member;

public static class DependencyInjection
{
    public static IServiceCollection AddMemberModule(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddShopAuthentication();
        services.AddSingleton<IEntityConfigurationContributor, MemberEntityConfigurationContributor>();
        services.AddSingleton<IPermissionDefinitionContributor, MemberAdminPermissionContributor>();
        services.AddScoped<IMemberRepository, MemberRepository>();
        services.AddScoped<IMemberService, MemberService>();
        services.AddScoped<IMemberExtraService, MemberExtraService>();
        services.AddScoped<IMemberAdminService, MemberAdminService>();
        services.AddScoped<IMemberStage2Service, MemberStage2Service>();
        return services;
    }

    public static IEndpointRouteBuilder MapMemberModule(this IEndpointRouteBuilder app)
    {
        app.MapMemberEndpoints();
        app.MapMemberExtraEndpoints();
        app.MapMemberAdminEndpoints();
        app.MapMemberStage2Endpoints();
        return app;
    }
}
