using Aether.Security.Models;
using Aether.System.Authorization;

namespace Aether.IntegrationTests;

public class TenantIsolationTests
{
    [Fact]
    public void TenantIsolation_DataScope_NeverCrossesTenantBoundary()
    {
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();
        var user = Guid.NewGuid();
        var dept = Guid.NewGuid();

        var adminTenant1 = new AuthorizationSnapshot(user, tenant1, dept, true, ["ADMIN"], ["*"], true, false, []);
        var evaluator = new DataPermissionEvaluator();
        var context = DataPermissionContext.FromSnapshot(adminTenant1);

        // Same tenant -> allowed
        Assert.True(evaluator.CanAccess(context, tenant1, dept, user));

        // Different tenant -> strictly rejected
        Assert.False(evaluator.CanAccess(context, tenant2, dept, user));
    }
}
