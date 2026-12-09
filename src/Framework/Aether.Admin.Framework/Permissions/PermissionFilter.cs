using Aether.Common.DTOs;
using Aether.Security.Interfaces;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Aether.Framework.Permissions;

public interface IPermissionDefinitionContributor
{
    IEnumerable<string> GetPermissions();
}

public interface IPermissionRegistry
{
    IReadOnlyList<string> GetAllPermissions();
}

public sealed class PermissionRegistry(IEnumerable<IPermissionDefinitionContributor> contributors) : IPermissionRegistry
{
    public IReadOnlyList<string> GetAllPermissions()
    {
        return contributors.SelectMany(c => c.GetPermissions()).Distinct().Order().ToList();
    }
}

public sealed class PermissionFilter(string permission, bool administratorOnly) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var currentUser = context.HttpContext.RequestServices.GetRequiredService<ICurrentUser>();
        var actor = currentUser.Snapshot;
        if (!actor.Permissions.Contains(permission) || (administratorOnly && !actor.IsAdministrator))
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<PermissionFilter>>();
            logger.LogWarning("Permission denied: tenant {TenantId}, user {UserId}, permission {Permission}", actor.TenantId, actor.UserId, permission);
            return ValueTask.FromResult<object?>(
                TypedResults.Json(new ApiResponse<string>(403, "Permission denied.", null), FrameworkJsonContext.Default.ApiResponseString, statusCode: 403));
        }
        return next(context);
    }
}

public static class PermissionExtensions
{
    public static RouteHandlerBuilder RequirePermission(this RouteHandlerBuilder builder, string permission, bool administratorOnly = false)
        => builder.RequireAuthorization().AddEndpointFilter(new PermissionFilter(permission, administratorOnly));
}
