using Aether.Framework.Permissions;
using Aether.Security.Models;
using Aether.System.Entities;
using Aether.System.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IIdentityRepository
{
    Task<LoginIdentity?> FindLoginAsync(string tenantCode, string username, CancellationToken ct);
    Task<IdentityState?> FindActiveAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<AuthorizationSnapshot> GetAuthorizationAsync(IdentityState state, CancellationToken ct);
}

public sealed class IdentityRepository(SystemDb db, IPermissionRegistry permissionRegistry) : IIdentityRepository
{
    public async Task<LoginIdentity?> FindLoginAsync(string tenantCode, string username, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var item = await db.Users.AsNoTracking()
            .Join(db.Tenants.AsNoTracking(), u => u.TenantId, t => t.Id, (u, t) => new { u, t })
            .Join(db.Departments.AsNoTracking(), ut => ut.u.DeptId, d => d.Id, (ut, d) => new { ut.u, ut.t, d })
            .Join(db.Organizations.AsNoTracking(), utd => utd.d.OrganizationId, o => o.Id, (utd, o) => new { utd.u, utd.t, utd.d, o })
            .Where(x => x.t.Code == tenantCode
                     && x.u.Username == username
                     && x.u.TenantId == x.t.Id
                     && x.d.TenantId == x.t.Id
                     && x.o.TenantId == x.t.Id
                     && x.u.Status && x.t.Status && x.d.Status && x.o.Status
                     && (x.t.ExpireTime == null || x.t.ExpireTime > now))
            .Select(x => new
            {
                x.u.Id,
                x.u.TenantId,
                x.u.DeptId,
                x.u.SecurityStamp,
                x.t.PermissionVersion,
                x.u.PasswordHash
            })
            .SingleOrDefaultAsync(ct);

        if (item is null) return null;
        return new LoginIdentity(
            new IdentityState(item.Id, item.TenantId, item.DeptId, item.SecurityStamp, item.PermissionVersion),
            item.PasswordHash);
    }

    public async Task<IdentityState?> FindActiveAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var item = await db.Users.AsNoTracking()
            .Join(db.Tenants.AsNoTracking(), u => u.TenantId, t => t.Id, (u, t) => new { u, t })
            .Join(db.Departments.AsNoTracking(), ut => ut.u.DeptId, d => d.Id, (ut, d) => new { ut.u, ut.t, d })
            .Join(db.Organizations.AsNoTracking(), utd => utd.d.OrganizationId, o => o.Id, (utd, o) => new { utd.u, utd.t, utd.d, o })
            .Where(x => x.t.Id == tenantId
                     && x.u.Id == userId
                     && x.u.TenantId == tenantId
                     && x.d.TenantId == tenantId
                     && x.o.TenantId == tenantId
                     && x.u.Status && x.t.Status && x.d.Status && x.o.Status
                     && (x.t.ExpireTime == null || x.t.ExpireTime > now))
            .Select(x => new
            {
                x.u.Id,
                x.u.TenantId,
                x.u.DeptId,
                x.u.SecurityStamp,
                x.t.PermissionVersion
            })
            .SingleOrDefaultAsync(ct);

        if (item is null) return null;
        return new IdentityState(item.Id, item.TenantId, item.DeptId, item.SecurityStamp, item.PermissionVersion);
    }

    public async Task<AuthorizationSnapshot> GetAuthorizationAsync(IdentityState state, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(global::System.Data.IsolationLevel.RepeatableRead, ct);

        var roles = await db.UserRoles.AsNoTracking()
            .Where(ur => ur.TenantId == state.TenantId && ur.UserId == state.UserId)
            .Join(db.Roles.AsNoTracking().Where(r => r.TenantId == state.TenantId && r.Status),
                  ur => ur.RoleId,
                  r => r.Id,
                  (ur, r) => r)
            .GroupJoin(db.DataScopes.AsNoTracking().Where(s => s.TenantId == state.TenantId),
                       r => r.Id,
                       s => s.RoleId,
                       (r, scopes) => new { r, scopes })
            .SelectMany(x => x.scopes.DefaultIfEmpty(),
                        (x, s) => new
                        {
                            x.r.Id,
                            x.r.Code,
                            Type = (int)x.r.Type,
                            Scope = s == null ? (int)DataScopeType.Self : (int)s.ScopeType
                        })
            .ToListAsync(ct);

        var admin = roles.Any(r => r.Code == "ADMIN" && r.Type == 1);

        List<string> permissions;
        if (admin)
        {
            permissions = permissionRegistry.GetAllPermissions().ToList();
        }
        else
        {
            permissions = await db.UserRoles.AsNoTracking()
                .Where(ur => ur.TenantId == state.TenantId && ur.UserId == state.UserId)
                .Join(db.Roles.AsNoTracking().Where(r => r.TenantId == state.TenantId && r.Status),
                      ur => ur.RoleId,
                      r => r.Id,
                      (ur, r) => ur)
                .Join(db.RoleMenus.AsNoTracking().Where(rm => rm.TenantId == state.TenantId),
                      ur => ur.RoleId,
                      rm => rm.RoleId,
                      (ur, rm) => rm)
                .Join(db.Menus.AsNoTracking().Where(m => m.TenantId == state.TenantId && m.Status && m.PermissionCode != null),
                      rm => rm.MenuId,
                      m => m.Id,
                      (rm, m) => m.PermissionCode!)
                .Distinct()
                .ToListAsync(ct);
        }

        var depts = new HashSet<Guid>();
        if (roles.Any(r => r.Scope == (int)DataScopeType.Dept))
        {
            depts.Add(state.DeptId);
        }
        if (roles.Any(r => r.Scope == (int)DataScopeType.DeptChild))
        {
            var deptNode = await db.Departments.AsNoTracking()
                .Where(d => d.TenantId == state.TenantId && d.Id == state.DeptId)
                .Select(d => new { d.Id, d.TreePath })
                .SingleOrDefaultAsync(ct);

            if (deptNode is not null)
            {
                if (!string.IsNullOrEmpty(deptNode.TreePath))
                {
                    var descendants = await db.Departments.AsNoTracking()
                        .Where(d => d.TenantId == state.TenantId && d.TreePath.StartsWith(deptNode.TreePath))
                        .Select(d => d.Id)
                        .ToListAsync(ct);
                    depts.UnionWith(descendants);
                }
                else
                {
                    depts.Add(deptNode.Id);
                }
            }
        }

        var customRoleIds = roles.Where(r => r.Scope == (int)DataScopeType.Custom).Select(r => r.Id).ToList();
        if (customRoleIds.Count != 0)
        {
            var custom = await db.RoleDepartments.AsNoTracking()
                .Where(rd => rd.TenantId == state.TenantId && customRoleIds.Contains(rd.RoleId))
                .Select(rd => rd.DeptId)
                .ToListAsync(ct);
            depts.UnionWith(custom);
        }

        await tx.CommitAsync(ct);

        return new AuthorizationSnapshot(
            state.UserId,
            state.TenantId,
            state.DeptId,
            admin,
            roles.Select(r => r.Code).ToArray(),
            permissions.ToArray(),
            admin || roles.Any(r => r.Scope == (int)DataScopeType.All),
            roles.Any(r => r.Scope == (int)DataScopeType.Self),
            depts.ToArray()
        );
    }
}
