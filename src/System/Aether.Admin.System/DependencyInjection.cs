using Aether.Data.Abstractions;
using Aether.Framework.Auditing;
using Aether.Framework.Permissions;
using Aether.Security.Interfaces;
using Aether.System.Configurations;
using Aether.System.Endpoints;
using Aether.System.Options;
using Aether.System.Permissions;
using Aether.System.Repositories;
using Aether.System.Services;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Aether.System;

public static class DependencyInjection
{
    public static IServiceCollection AddSystemModule(this IServiceCollection services)
    {
        // Entity configuration contributor for EF Core
        services.AddSingleton<IEntityConfigurationContributor, SystemEntityConfigurationContributor>();

        // Permission catalog contributor
        services.AddSingleton<IPermissionDefinitionContributor, SystemPermissionContributor>();

        // SystemDb wrapper for clean typed entity sets
        services.AddScoped<SystemDb>();

        // Repositories
        services.AddScoped<ITenantRepository, TenantRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IDepartmentRepository, DepartmentRepository>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IPostRepository, PostRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();
        services.AddScoped<IMenuRepository, MenuRepository>();
        services.AddScoped<IPermissionRepository, PermissionRepository>();
        services.AddScoped<IIdentityRepository, IdentityRepository>();
        services.AddScoped<IProfileRepository, ProfileRepository>();
        services.AddScoped<ISystemAuditRepository, AuditRepository>();
        services.AddScoped<Aether.Framework.Auditing.IAuditRepository>(sp => sp.GetRequiredService<ISystemAuditRepository>());
        services.AddScoped<IAdminRepository, AdminRepository>();

        // Services
        services.AddScoped<ITenantService, TenantService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.TryAddSingleton(AvatarStorageOptions.Default);
        services.AddScoped<IDepartmentService, DepartmentService>();
        services.AddScoped<IOrganizationService, OrganizationService>();
        services.AddScoped<IPostService, PostService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddScoped<IMenuService, MenuService>();
        services.AddScoped<IRolePermissionService, RolePermissionService>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<PermissionService>();
        services.AddScoped<AuthService>();
        services.AddScoped<AdminService>();

        // Security session validator
        services.AddScoped<IUserSessionValidator, UserSessionValidator>();

        return services;
    }

    public static IEndpointRouteBuilder MapSystemModule(this IEndpointRouteBuilder app)
    {
        app.MapAuthEndpoints();
        app.MapUserEndpoints();
        app.MapDeptEndpoints();
        app.MapRoleEndpoints();
        app.MapPostEndpoints();
        app.MapOrganizationEndpoints();
        app.MapMenuEndpoints();
        app.MapPermissionEndpoints();
        app.MapAuditEndpoints();
        app.MapTenantEndpoints();

        return app;
    }
}
