using Aether.Security.Models;

namespace Aether.System.Authorization;

public sealed record DataPermissionContext(
    Guid TenantId,
    Guid UserId,
    Guid DeptId,
    bool IsAdministrator,
    bool All,
    bool Self,
    Guid[] DepartmentIds)
{
    public static DataPermissionContext FromSnapshot(AuthorizationSnapshot snapshot) =>
        new(snapshot.TenantId, snapshot.UserId, snapshot.DeptId, snapshot.IsAdministrator, snapshot.All, snapshot.Self, snapshot.DepartmentIds);
}
