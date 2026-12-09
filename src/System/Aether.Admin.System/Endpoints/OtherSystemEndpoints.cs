using System.Security.Cryptography;
using System.Text;
using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Framework.Permissions;
using Aether.Security.Interfaces;
using Aether.System.DTOs;
using Aether.System.Permissions;
using Aether.System.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.System.Endpoints;

public static class RoleEndpoints
{
    public static IEndpointRouteBuilder MapRoleEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/roles").WithTags("roles").RequireAuthorization();
        g.MapGet("", async (IRoleService service, CancellationToken ct) => Ok(await service.RolesAsync(ct))).RequirePermission("system:role:list", true);
        g.MapPost("", async (CatalogRequest request, IRoleService service, CancellationToken ct) => Ok(await service.SaveRoleAsync(null, request, ct))).RequirePermission("system:role:create", true);
        g.MapPut("/{id:guid}", async (Guid id, CatalogRequest request, IRoleService service, CancellationToken ct) => Ok(await service.SaveRoleAsync(id, request, ct))).RequirePermission("system:role:update", true);
        g.MapDelete("/{id:guid}", async (Guid id, IRoleService service, CancellationToken ct) => { await service.DeleteRoleAsync(id, ct); return Done(); }).RequirePermission("system:role:delete", true);
        return app;
    }
}

public static class PostEndpoints
{
    public static IEndpointRouteBuilder MapPostEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/posts").WithTags("posts").RequireAuthorization();
        g.MapGet("", async (IPostService service, CancellationToken ct) => Ok(await service.PostsAsync(ct))).RequirePermission("system:post:list", true);
        g.MapPost("", async (CatalogRequest request, IPostService service, CancellationToken ct) => Ok(await service.SavePostAsync(null, request, ct))).RequirePermission("system:post:create", true);
        g.MapPut("/{id:guid}", async (Guid id, CatalogRequest request, IPostService service, CancellationToken ct) => Ok(await service.SavePostAsync(id, request, ct))).RequirePermission("system:post:update", true);
        g.MapDelete("/{id:guid}", async (Guid id, IPostService service, CancellationToken ct) => { await service.DeletePostAsync(id, ct); return Done(); }).RequirePermission("system:post:delete", true);
        return app;
    }
}

public static class OrganizationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/organizations").WithTags("organizations").RequireAuthorization();
        g.MapGet("", async (IOrganizationService service, CancellationToken ct) => Ok(await service.OrganizationsAsync(ct))).RequirePermission("system:organization:list", true);
        g.MapPost("", async (CatalogRequest request, IOrganizationService service, CancellationToken ct) => Ok(await service.SaveOrganizationAsync(null, request, ct))).RequirePermission("system:organization:create", true);
        g.MapPut("/{id:guid}", async (Guid id, CatalogRequest request, IOrganizationService service, CancellationToken ct) => Ok(await service.SaveOrganizationAsync(id, request, ct))).RequirePermission("system:organization:update", true);
        g.MapDelete("/{id:guid}", async (Guid id, IOrganizationService service, CancellationToken ct) => { await service.DeleteOrganizationAsync(id, ct); return Done(); }).RequirePermission("system:organization:delete", true);
        return app;
    }
}

public static class MenuEndpoints
{
    public static IEndpointRouteBuilder MapMenuEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/menus").WithTags("Menus").RequireAuthorization();
        g.MapGet("", async (IMenuService service, CancellationToken ct) => Ok(await service.MenusAsync(false, ct))).RequirePermission("system:menu:list", true);
        g.MapPost("", async (MenuRequest request, IMenuService service, CancellationToken ct) => Ok(await service.SaveMenuAsync(null, request, ct))).RequirePermission("system:menu:create", true);
        g.MapPut("/{id:guid}", async (Guid id, MenuRequest request, IMenuService service, CancellationToken ct) => Ok(await service.SaveMenuAsync(id, request, ct))).RequirePermission("system:menu:update", true);
        g.MapDelete("/{id:guid}", async (Guid id, IMenuService service, CancellationToken ct) => { await service.DeleteMenuAsync(id, ct); return Done(); }).RequirePermission("system:menu:delete", true);
        return app;
    }
}

public static class PermissionEndpoints
{
    public static IEndpointRouteBuilder MapPermissionEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/permissions", (IPermissionRegistry registry) => Ok(registry.GetAllPermissions().ToArray())).RequirePermission("system:permission:assign", true);
        app.MapGet("/api/roles/{id:guid}/permissions", async (Guid id, IRolePermissionService service, CancellationToken ct) => Ok(await service.GrantsAsync(id, ct))).RequirePermission("system:permission:assign", true);
        app.MapPut("/api/roles/{id:guid}/permissions", async (Guid id, GrantRequest request, IRolePermissionService service, CancellationToken ct) => { await service.SetGrantsAsync(id, request, ct); return Done(); }).RequirePermission("system:permission:assign", true);
        return app;
    }
}

public static class AuditEndpoints
{
    public static IEndpointRouteBuilder MapAuditEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/audit-logs", async (
            IAuditService service,
            CancellationToken ct,
            int page = 1,
            int size = 20,
            string? method = null,
            string? endpoint = null,
            int? result = null,
            string? traceId = null,
            string? ip = null,
            DateTimeOffset? startTime = null,
            DateTimeOffset? endTime = null) =>
            Ok(await service.AuditsAsync(page, size, method, endpoint, result, traceId, ip, startTime, endTime, ct)))
            .RequirePermission("system:audit:list", true);
        return app;
    }
}

public static class TenantEndpoints
{
    public static IEndpointRouteBuilder MapTenantEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/tenants").WithTags("Tenants");
        g.MapGet("/current", async (ITenantService service, ICurrentUser current, CancellationToken ct) =>
            Ok(await service.GetCurrentTenantAsync(current.Snapshot.TenantId, ct)))
            .RequireAuthorization();

        g.MapPost("/provision", async (HttpContext http, ProvisionTenantRequest request, ITenantService service, IConfiguration config, CancellationToken ct) =>
        {
            var configuredKey = config["TenantProvisioning:ApiKey"];
            if (string.IsNullOrWhiteSpace(configuredKey) || configuredKey.Length < 16)
                throw new AppException(503, "Tenant provisioning is disabled. Configure TenantProvisioning:ApiKey on the server.");

            var providedKey = http.Request.Headers["X-Provisioning-Key"].ToString();
            if (string.IsNullOrEmpty(providedKey) ||
                !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(providedKey), Encoding.UTF8.GetBytes(configuredKey)))
            {
                throw new AppException(403, "Invalid provisioning key.");
            }

            return TypedResults.Created("/api/tenants/current", new ApiResponse<ProvisionTenantResponse>(0, "Created", await service.ProvisionTenantAsync(request, ct)));
        }).RequireRateLimiting("login");

        return app;
    }
}
