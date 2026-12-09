using Aether.Common.Exceptions;
using Aether.Security.Models;

namespace Aether.System.Authorization;

public sealed class DataPermissionService
{
    private static readonly DataPermissionEvaluator _evaluator = new();

    public const string UserPredicate = "u.tenant_id=@tenant AND (@all OR (@self AND u.id=@actor) OR u.dept_id=ANY(@depts))";

    internal static (string Name, object? Value)[] Parameters(AuthorizationSnapshot actor) =>
        [("tenant", actor.TenantId), ("all", actor.All), ("self", actor.Self), ("actor", actor.UserId), ("depts", actor.DepartmentIds)];

    public static bool CanAccessUser(AuthorizationSnapshot actor, Guid id, Guid dept) =>
        _evaluator.CanAccess(actor, dept, id);

    public static bool CanAccess(AuthorizationSnapshot actor, Guid dept, Guid? userId = null) =>
        _evaluator.CanAccess(actor, dept, userId);

    public static void DemandDepartment(AuthorizationSnapshot actor, Guid dept)
    {
        if (!actor.All && !actor.DepartmentIds.Contains(dept))
            throw new AppException(403, "Department is outside your data scope.");
    }

    public static void DemandAdministrator(AuthorizationSnapshot actor)
    {
        if (!actor.IsAdministrator)
            throw new AppException(403, "Tenant administrator required for security configuration.");
    }

    public DataPermissionEvaluator Evaluator => _evaluator;
}
