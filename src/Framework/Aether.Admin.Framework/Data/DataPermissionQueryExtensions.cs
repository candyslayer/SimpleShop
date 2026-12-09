using Aether.Data.Interfaces;
using Aether.Security.Models;

namespace Aether.Framework.Data;

public static class DataPermissionQueryExtensions
{
    public static IQueryable<T> ApplyDataPermission<T>(this IQueryable<T> query, AuthorizationSnapshot actor)
        where T : class, IDataScopedEntity
    {
        var tenantId = actor.TenantId;
        query = query.Where(x => x.TenantId == tenantId);

        if (actor.All)
        {
            return query;
        }

        var userId = actor.UserId;
        var depts = actor.DepartmentIds;

        if (actor.Self && depts.Length > 0)
        {
            return query.Where(x => x.CreatedBy == userId || depts.Contains(x.DeptId));
        }

        if (actor.Self)
        {
            return query.Where(x => x.CreatedBy == userId);
        }

        if (depts.Length > 0)
        {
            return query.Where(x => depts.Contains(x.DeptId));
        }

        return query.Where(_ => false);
    }
}
