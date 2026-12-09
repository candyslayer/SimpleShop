using Aether.Common.Exceptions;
using Aether.Security.Models;
using Aether.System.Authorization;

namespace Aether.UnitTests;

public class DataPermissionTests
{
    private readonly Guid _tenant = Guid.NewGuid();
    private readonly Guid _otherTenant = Guid.NewGuid();
    private readonly Guid _user = Guid.NewGuid();
    private readonly Guid _otherUser = Guid.NewGuid();
    private readonly Guid _dept = Guid.NewGuid();
    private readonly Guid _childDept = Guid.NewGuid();
    private readonly Guid _outsideDept = Guid.NewGuid();
    private readonly DataPermissionEvaluator _evaluator = new();

    [Fact]
    public void CanAccess_CrossTenant_AlwaysDenied_EvenForAdmin()
    {
        var adminSnapshot = new AuthorizationSnapshot(_user, _tenant, _dept, true, ["ADMIN"], ["*"], true, false, []);
        var ctx = DataPermissionContext.FromSnapshot(adminSnapshot);

        var allowed = _evaluator.CanAccess(ctx, _otherTenant, _dept, _user);
        Assert.False(allowed, "Tenant isolation must never be bypassed.");
    }

    [Fact]
    public void CanAccess_AllScope_GrantsAccessWithinSameTenant()
    {
        var allSnapshot = new AuthorizationSnapshot(_user, _tenant, _dept, false, ["ROLE"], [], true, false, []);
        var ctx = DataPermissionContext.FromSnapshot(allSnapshot);

        Assert.True(_evaluator.CanAccess(ctx, _tenant, _outsideDept, _otherUser));
        Assert.False(_evaluator.CanAccess(ctx, _otherTenant, _outsideDept, _otherUser));
    }

    [Fact]
    public void CanAccess_SelfScope_OnlyGrantsOwnResource()
    {
        var selfSnapshot = new AuthorizationSnapshot(_user, _tenant, _dept, false, ["ROLE"], [], false, true, []);
        var ctx = DataPermissionContext.FromSnapshot(selfSnapshot);

        Assert.True(_evaluator.CanAccess(ctx, _tenant, _dept, _user));
        Assert.False(_evaluator.CanAccess(ctx, _tenant, _dept, _otherUser));
    }

    [Fact]
    public void CanAccess_DeptScope_GrantsOwnDepartment()
    {
        var deptSnapshot = new AuthorizationSnapshot(_user, _tenant, _dept, false, ["ROLE"], [], false, false, [_dept]);
        var ctx = DataPermissionContext.FromSnapshot(deptSnapshot);

        Assert.True(_evaluator.CanAccess(ctx, _tenant, _dept, _otherUser));
        Assert.False(_evaluator.CanAccess(ctx, _tenant, _outsideDept, _otherUser));
    }

    [Fact]
    public void CanAccess_DeptChildScope_GrantsSubtreeDepartments()
    {
        var subtreeSnapshot = new AuthorizationSnapshot(_user, _tenant, _dept, false, ["ROLE"], [], false, false, [_dept, _childDept]);
        var ctx = DataPermissionContext.FromSnapshot(subtreeSnapshot);

        Assert.True(_evaluator.CanAccess(ctx, _tenant, _dept, _otherUser));
        Assert.True(_evaluator.CanAccess(ctx, _tenant, _childDept, _otherUser));
        Assert.False(_evaluator.CanAccess(ctx, _tenant, _outsideDept, _otherUser));
    }

    [Fact]
    public void CanAccess_CustomScope_GrantsExplicitDepartments()
    {
        var customSnapshot = new AuthorizationSnapshot(_user, _tenant, _dept, false, ["ROLE"], [], false, false, [_outsideDept]);
        var ctx = DataPermissionContext.FromSnapshot(customSnapshot);

        Assert.True(_evaluator.CanAccess(ctx, _tenant, _outsideDept, _otherUser));
        Assert.False(_evaluator.CanAccess(ctx, _tenant, _dept, _otherUser));
    }

    [Fact]
    public void CanAccess_NoScope_DefaultDeny()
    {
        var emptySnapshot = new AuthorizationSnapshot(_user, _tenant, _dept, false, ["ROLE"], [], false, false, []);
        var ctx = DataPermissionContext.FromSnapshot(emptySnapshot);

        Assert.False(_evaluator.CanAccess(ctx, _tenant, _dept, _otherUser));
        Assert.False(_evaluator.CanAccess(ctx, _tenant, _dept, _user));
    }

    [Fact]
    public void DemandDepartment_ThrowsWhenOutsideScope()
    {
        var snapshot = new AuthorizationSnapshot(_user, _tenant, _dept, false, ["ROLE"], [], false, false, [_dept]);

        DataPermissionService.DemandDepartment(snapshot, _dept);
        var ex = Assert.Throws<AppException>(() => DataPermissionService.DemandDepartment(snapshot, _outsideDept));
        Assert.Equal(403, ex.Status);
    }

    [Fact]
    public void DemandAdministrator_ThrowsWhenNotAdministrator()
    {
        var regularUser = new AuthorizationSnapshot(_user, _tenant, _dept, false, ["USER"], [], false, false, []);
        var adminUser = new AuthorizationSnapshot(_user, _tenant, _dept, true, ["ADMIN"], [], true, false, []);

        DataPermissionService.DemandAdministrator(adminUser);
        var ex = Assert.Throws<AppException>(() => DataPermissionService.DemandAdministrator(regularUser));
        Assert.Equal(403, ex.Status);
    }
}
