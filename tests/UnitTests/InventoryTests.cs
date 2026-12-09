using Aether.Framework.Data;
using Aether.Framework.Permissions;
using Aether.Modules.Inventory.Entities;
using Aether.Modules.Inventory.Permissions;
using Aether.Security.Models;
using Aether.System.Permissions;

namespace Aether.UnitTests;

public class InventoryTests
{
    [Fact]
    public void InventoryPermissions_ContainsStandardCrudCodes()
    {
        var perms = InventoryPermissions.All;
        Assert.Contains("inventory:query", perms);
        Assert.Contains("inventory:create", perms);
        Assert.Contains("inventory:update", perms);
        Assert.Contains("inventory:delete", perms);
    }

    [Fact]
    public void InventoryPermissionContributor_ReturnsAllCodes()
    {
        var contributor = new InventoryPermissionContributor();
        var perms = contributor.GetPermissions().ToList();
        Assert.Equal(4, perms.Count);
        Assert.Contains(InventoryPermissions.Query, perms);
    }

    [Fact]
    public void PermissionRegistry_IncludesAllModulePermissions()
    {
        var registry = new PermissionRegistry([new SystemPermissionContributor(), new InventoryPermissionContributor()]);
        var all = registry.GetAllPermissions();
        Assert.Contains("system:user:list", all);
        Assert.Contains(InventoryPermissions.Query, all);
        Assert.Contains(InventoryPermissions.Delete, all);
    }

    [Fact]
    public void ApplyDataPermission_EnforcesTenantAndScope()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var dept1 = Guid.NewGuid();
        var dept2 = Guid.NewGuid();
        var user1 = Guid.NewGuid();
        var user2 = Guid.NewGuid();

        var items = new List<InventoryItem>
        {
            new() { Id = Guid.NewGuid(), TenantId = tenantA, DeptId = dept1, CreatedBy = user1, Sku = "A1" },
            new() { Id = Guid.NewGuid(), TenantId = tenantA, DeptId = dept2, CreatedBy = user2, Sku = "A2" },
            new() { Id = Guid.NewGuid(), TenantId = tenantA, DeptId = dept2, CreatedBy = user1, Sku = "A3" },
            new() { Id = Guid.NewGuid(), TenantId = tenantB, DeptId = dept1, CreatedBy = user1, Sku = "B1" }
        }.AsQueryable();

        var selfOnly = new AuthorizationSnapshot(user1, tenantA, dept1, false, [], [], false, true, []);
        Assert.Equal(["A1", "A3"], items.ApplyDataPermission(selfOnly).Select(x => x.Sku).Order().ToArray());

        var deptOnly = new AuthorizationSnapshot(user1, tenantA, dept1, false, [], [], false, false, [dept1]);
        Assert.Equal(["A1"], items.ApplyDataPermission(deptOnly).Select(x => x.Sku).ToArray());

        var allInTenant = new AuthorizationSnapshot(user1, tenantA, dept1, true, [], [], true, false, []);
        Assert.Equal(["A1", "A2", "A3"], items.ApplyDataPermission(allInTenant).Select(x => x.Sku).Order().ToArray());
    }
}
