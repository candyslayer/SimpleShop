using Aether.Security.Models;
using Aether.System.Entities;

namespace Aether.UnitTests;

public class TenantTests
{
    [Fact]
    public void Tenant_PermissionVersion_InitializesTo1()
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), Name = "Test Tenant", Code = "test" };
        Assert.Equal(1L, tenant.PermissionVersion);
        Assert.True(tenant.Status);
    }

    [Fact]
    public void TenantEntity_Version_InitializesTo1()
    {
        var user = new User { Id = Guid.NewGuid(), TenantId = Guid.NewGuid(), Username = "test" };
        Assert.Equal(1L, user.Version);
    }

    [Fact]
    public void IdentityState_CreatesCorrectIdentityRecord()
    {
        var userId = Guid.NewGuid();
        var tenantId = Guid.NewGuid();
        var deptId = Guid.NewGuid();
        var stamp = Guid.NewGuid();
        var state = new IdentityState(userId, tenantId, deptId, stamp, 42);

        Assert.Equal(userId, state.UserId);
        Assert.Equal(tenantId, state.TenantId);
        Assert.Equal(deptId, state.DeptId);
        Assert.Equal(stamp, state.SecurityStamp);
        Assert.Equal(42L, state.PermissionVersion);
    }
}
