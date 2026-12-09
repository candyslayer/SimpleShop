using Aether.Security.Models;
using Aether.System.Entities;

namespace Aether.System.Authorization;

public static class DataPermissionQueryExtensions
{
    public static IQueryable<User> ApplyUserDataPermission(this IQueryable<User> query, AuthorizationSnapshot actor)
    {
        var tenantId = actor.TenantId;
        query = query.Where(u => u.TenantId == tenantId);

        if (actor.All)
        {
            return query;
        }

        var userId = actor.UserId;
        var depts = actor.DepartmentIds;

        if (actor.Self && depts.Length > 0)
        {
            return query.Where(u => u.Id == userId || depts.Contains(u.DeptId));
        }

        if (actor.Self)
        {
            return query.Where(u => u.Id == userId);
        }

        if (depts.Length > 0)
        {
            return query.Where(u => depts.Contains(u.DeptId));
        }

        return query.Where(_ => false);
    }
}
