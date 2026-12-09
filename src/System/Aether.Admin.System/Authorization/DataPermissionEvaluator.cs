using Aether.Security.Models;

namespace Aether.System.Authorization;

public sealed class DataPermissionEvaluator
{
    public bool CanAccess(DataPermissionContext context, Guid entityTenantId, Guid entityDeptId, Guid? entityUserId = null)
    {
        if (context.TenantId != entityTenantId) return false;
        if (context.All || context.IsAdministrator) return true;
        if (context.Self && entityUserId.HasValue && entityUserId.Value == context.UserId) return true;
        if (context.DepartmentIds.Contains(entityDeptId)) return true;
        return false;
    }

    public bool CanAccess(AuthorizationSnapshot actor, Guid entityDeptId, Guid? entityUserId = null) =>
        CanAccess(DataPermissionContext.FromSnapshot(actor), actor.TenantId, entityDeptId, entityUserId);
}
