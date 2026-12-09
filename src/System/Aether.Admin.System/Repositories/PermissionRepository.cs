using Aether.Common.Exceptions;
using Aether.System.DTOs;
using Aether.System.Entities;
using Aether.System.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IPermissionRepository
{
    Task<GrantDto> GrantsAsync(Guid tenantId, Guid roleId, CancellationToken ct);
    Task SetGrantsAsync(Guid tenantId, Guid roleId, GrantRequest request, CancellationToken ct);
}

public sealed class PermissionRepository(SystemDb db, ITenantRepository tenants) : IPermissionRepository
{
    public async Task<GrantDto> GrantsAsync(Guid tenant, Guid role, CancellationToken ct)
    {
        var scope = await db.DataScopes.AsNoTracking()
            .Where(s => s.TenantId == tenant && s.RoleId == role)
            .Select(s => (DataScopeType?)s.ScopeType)
            .SingleOrDefaultAsync(ct);
        if (scope is null) throw new AppException(404, "Role data scope not found.");

        var menus = await db.RoleMenus.AsNoTracking()
            .Where(rm => rm.TenantId == tenant && rm.RoleId == role)
            .Select(rm => rm.MenuId)
            .ToArrayAsync(ct);

        var depts = await db.RoleDepartments.AsNoTracking()
            .Where(rd => rd.TenantId == tenant && rd.RoleId == role)
            .Select(rd => rd.DeptId)
            .ToArrayAsync(ct);

        return new GrantDto(menus, scope.Value, depts);
    }

    public async Task SetGrantsAsync(Guid tenant, Guid role, GrantRequest r, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenant, ct);
        await tenants.ValidateRoleIdsAsync(tenant, [role], ct);

        var isSys = await db.Roles.AsNoTracking().AnyAsync(x => x.TenantId == tenant && x.Id == role && x.Type == RoleType.System, ct);
        if (isSys) throw new AppException(409, "System role is immutable.");

        await tenants.ValidateMenuIdsAsync(tenant, r.MenuIds, ct);
        await tenants.ValidateDepartmentIdsAsync(tenant, r.DepartmentIds, ct);

        await db.RoleMenus.Where(rm => rm.TenantId == tenant && rm.RoleId == role).ExecuteDeleteAsync(ct);
        await db.RoleDepartments.Where(rd => rd.TenantId == tenant && rd.RoleId == role).ExecuteDeleteAsync(ct);

        if (r.MenuIds.Length > 0)
        {
            await db.RoleMenus.AddRangeAsync(r.MenuIds.Select(m => new RoleMenu { TenantId = tenant, RoleId = role, MenuId = m }), ct);
        }
        if (r.DepartmentIds.Length > 0)
        {
            await db.RoleDepartments.AddRangeAsync(r.DepartmentIds.Select(d => new RoleDepartment { TenantId = tenant, RoleId = role, DeptId = d }), ct);
        }

        await db.DataScopes
            .Where(s => s.TenantId == tenant && s.RoleId == role)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.ScopeType, r.ScopeType)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow)
                .SetProperty(x => x.Version, x => x.Version + 1), ct);

        await db.SaveChangesAsync(ct);
        await tenants.CommitTenantAsync(tenant, tx, ct);
    }
}
