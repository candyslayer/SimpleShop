using Aether.Common.Exceptions;
using Aether.Security.Models;
using Aether.System.DTOs;
using Aether.System.Entities;
using Aether.System.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IMenuRepository
{
    Task<List<MenuDto>> MenusAsync(AuthorizationSnapshot actor, bool assignedOnly, CancellationToken ct);
    Task<MenuDto> SaveMenuAsync(Guid tenantId, Guid? id, MenuRequest request, CancellationToken ct);
    Task DeleteMenuAsync(Guid tenantId, Guid id, CancellationToken ct);
}

public sealed class MenuRepository(SystemDb db, ITenantRepository tenants) : IMenuRepository
{
    public async Task<List<MenuDto>> MenusAsync(AuthorizationSnapshot actor, bool assignedOnly, CancellationToken ct)
    {
        var allMenus = await db.Menus.AsNoTracking()
            .Where(m => m.TenantId == actor.TenantId)
            .OrderBy(m => m.Sort)
            .ThenBy(m => m.Id)
            .ToListAsync(ct);

        if (!assignedOnly)
        {
            return allMenus.Select(m => new MenuDto(
                m.Id,
                m.Name,
                m.Type,
                m.ParentId,
                m.Path,
                m.Component,
                m.PermissionCode,
                m.Sort,
                m.Visible,
                m.Status,
                m.Version,
                [],
                m.Icon
            )).ToList();
        }

        HashSet<Guid> assignedIds;
        if (actor.IsAdministrator)
        {
            assignedIds = allMenus.Where(m => m.Status).Select(m => m.Id).ToHashSet();
        }
        else
        {
            var assigned = await db.UserRoles.AsNoTracking()
                .Where(ur => ur.TenantId == actor.TenantId && ur.UserId == actor.UserId)
                .Join(db.Roles.AsNoTracking().Where(r => r.TenantId == actor.TenantId && r.Status),
                      ur => ur.RoleId,
                      r => r.Id,
                      (ur, r) => ur)
                .Join(db.RoleMenus.AsNoTracking().Where(rm => rm.TenantId == actor.TenantId),
                      ur => ur.RoleId,
                      rm => rm.RoleId,
                      (ur, rm) => rm)
                .Join(db.Menus.AsNoTracking().Where(m => m.TenantId == actor.TenantId && m.Status),
                      rm => rm.MenuId,
                      m => m.Id,
                      (rm, m) => m.Id)
                .Distinct()
                .ToListAsync(ct);
            assignedIds = assigned.ToHashSet();
        }

        var menuMap = allMenus.ToDictionary(m => m.Id);
        var visibleIds = new HashSet<Guid>();
        foreach (var id in assignedIds)
        {
            var current = id;
            while (menuMap.TryGetValue(current, out var menuNode))
            {
                if (!menuNode.Status) break;
                if (!visibleIds.Add(current)) break;
                if (menuNode.ParentId is { } parentId)
                    current = parentId;
                else
                    break;
            }
        }

        var result = new List<MenuDto>();
        foreach (var m in allMenus)
        {
            if (!visibleIds.Contains(m.Id)) continue;
            var permCode = assignedIds.Contains(m.Id) ? m.PermissionCode : null;
            result.Add(new MenuDto(
                m.Id,
                m.Name,
                m.Type,
                m.ParentId,
                m.Path,
                m.Component,
                permCode,
                m.Sort,
                m.Visible,
                m.Status,
                m.Version,
                [],
                m.Icon
            ));
        }
        return result;
    }

    public async Task<MenuDto> SaveMenuAsync(Guid tenant, Guid? id, MenuRequest r, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenant, ct);

        var nodes = await db.Menus.AsNoTracking().Where(m => m.TenantId == tenant).ToListAsync(ct);
        var menuId = id ?? Guid.NewGuid();
        if (id is not null && nodes.All(x => x.Id != id)) throw new AppException(404, "Menu not found.");

        var parent = r.ParentId;
        var visited = new HashSet<Guid> { menuId };
        while (parent is { } p)
        {
            if (!visited.Add(p)) throw new AppException(409, "Menu cycle detected.");
            var node = nodes.SingleOrDefault(x => x.Id == p) ?? throw new AppException(400, "Menu parent not found.");
            if (p == r.ParentId && node.Type == MenuType.Button) throw new AppException(400, "Buttons cannot have children.");
            parent = node.ParentId;
        }
        if (r.Type == MenuType.Button && (r.ParentId is null || nodes.Any(x => x.ParentId == menuId) || string.IsNullOrWhiteSpace(r.PermissionCode)))
            throw new AppException(400, "Button needs a parent and permission, and cannot have children.");

        var permCode = string.IsNullOrWhiteSpace(r.PermissionCode) ? null : r.PermissionCode;

        if (id is null)
        {
            var newMenu = new Menu
            {
                Id = menuId,
                TenantId = tenant,
                Name = r.Name,
                Type = r.Type,
                ParentId = r.ParentId,
                Path = r.Path,
                Component = r.Component,
                PermissionCode = permCode,
                Icon = r.Icon,
                Sort = r.Sort,
                Visible = r.Visible,
                Status = r.Status,
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await db.Menus.AddAsync(newMenu, ct);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            var affected = await db.Menus
                .Where(m => m.TenantId == tenant && m.Id == menuId && m.Version == r.Version)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(m => m.Name, r.Name)
                    .SetProperty(m => m.Type, r.Type)
                    .SetProperty(m => m.ParentId, r.ParentId)
                    .SetProperty(m => m.Path, r.Path)
                    .SetProperty(m => m.Component, r.Component)
                    .SetProperty(m => m.PermissionCode, permCode)
                    .SetProperty(m => m.Icon, r.Icon)
                    .SetProperty(m => m.Sort, r.Sort)
                    .SetProperty(m => m.Visible, r.Visible)
                    .SetProperty(m => m.Status, r.Status)
                    .SetProperty(m => m.Version, m => m.Version + 1)
                    .SetProperty(m => m.UpdatedAt, DateTimeOffset.UtcNow), ct);
            if (affected == 0) throw new AppException(409, "Resource changed or does not exist; reload and retry.");
        }

        await tenants.CommitTenantAsync(tenant, tx, ct);
        return new MenuDto(menuId, r.Name, r.Type, r.ParentId, r.Path, r.Component, r.PermissionCode, r.Sort, r.Visible, r.Status, id is null ? 1 : r.Version + 1, [], r.Icon);
    }

    public async Task DeleteMenuAsync(Guid tenant, Guid id, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenant, ct);
        var count = await db.Menus.Where(m => m.TenantId == tenant && m.Id == id).ExecuteDeleteAsync(ct);
        if (count == 0) throw new AppException(404, "Menu not found.");
        await tenants.CommitTenantAsync(tenant, tx, ct);
    }
}
