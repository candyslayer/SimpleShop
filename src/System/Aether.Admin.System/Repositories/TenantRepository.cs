using Aether.Common.Exceptions;
using Aether.System.DTOs;
using Aether.System.Entities;
using Aether.System.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Aether.System.Repositories;

public interface ITenantTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}

public interface ITenantRepository
{
    Task<TenantDto> GetCurrentTenantAsync(Guid tenantId, CancellationToken ct);
    Task<ProvisionTenantResponse> ProvisionTenantAsync(ProvisionTenantRequest request, string passwordHash, IReadOnlyList<string> permissionCodes, CancellationToken ct);
    Task LockTenantAsync(Guid tenantId, CancellationToken ct);
    Task CommitTenantAsync(Guid tenantId, ITenantTransaction tx, CancellationToken ct);
    Task<ITenantTransaction> BeginTransactionAsync(CancellationToken ct);
    Task ValidateDepartmentIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidateRoleIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidatePostIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidateOrganizationIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidateUserIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidateMenuIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
}

public sealed class TenantRepository(SystemDb db) : ITenantRepository
{
    private sealed class EfTenantTransaction(IDbContextTransaction tx) : ITenantTransaction
    {
        public Task CommitAsync(CancellationToken ct) => tx.CommitAsync(ct);
        public ValueTask DisposeAsync() => tx.DisposeAsync();
    }

    public async Task<TenantDto> GetCurrentTenantAsync(Guid tenantId, CancellationToken ct)
    {
        return await db.Tenants.AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => new TenantDto(t.Id, t.Name, t.Code, t.Status, t.ExpireTime, t.PermissionVersion, t.CreatedAt, t.UpdatedAt))
            .SingleOrDefaultAsync(ct) ?? throw new AppException(404, "Tenant not found.");
    }

    public async Task<ProvisionTenantResponse> ProvisionTenantAsync(ProvisionTenantRequest request, string passwordHash, IReadOnlyList<string> permissionCodes, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var exists = await db.Tenants.AsNoTracking().AnyAsync(t => t.Code == request.Code, ct);
        if (exists) throw new AppException(409, "Tenant code already exists.");

        var now = DateTimeOffset.UtcNow;
        var tenantId = Guid.NewGuid();
        var orgId = Guid.NewGuid();
        var deptId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var roleId = Guid.NewGuid();
        var rootMenuId = Guid.NewGuid();

        await db.Tenants.AddAsync(new Tenant
        {
            Id = tenantId,
            Name = request.Name,
            Code = request.Code,
            Status = true,
            ExpireTime = request.ExpireTime,
            PermissionVersion = 1,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        await db.Organizations.AddAsync(new Organization
        {
            Id = orgId,
            TenantId = tenantId,
            Name = "Headquarters",
            Code = "HQ",
            Status = true,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        await db.Departments.AddAsync(new Department
        {
            Id = deptId,
            TenantId = tenantId,
            OrganizationId = orgId,
            Name = "Headquarters",
            TreePath = $"/{deptId}/",
            Sort = 0,
            Status = true,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        await db.Users.AddAsync(new User
        {
            Id = userId,
            TenantId = tenantId,
            DeptId = deptId,
            Username = request.AdminUsername,
            PasswordHash = passwordHash,
            Nickname = request.AdminNickname,
            Status = true,
            SecurityStamp = Guid.NewGuid(),
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        await db.Roles.AddAsync(new Role
        {
            Id = roleId,
            TenantId = tenantId,
            Name = "Tenant administrator",
            Code = "ADMIN",
            Type = RoleType.System,
            Status = true,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        await db.UserRoles.AddAsync(new UserRole
        {
            TenantId = tenantId,
            UserId = userId,
            RoleId = roleId
        }, ct);

        await db.DataScopes.AddAsync(new DataScope
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            RoleId = roleId,
            ScopeType = DataScopeType.All,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        await db.Menus.AddAsync(new Menu
        {
            Id = rootMenuId,
            TenantId = tenantId,
            Name = "System",
            Type = MenuType.Directory,
            Path = "/system",
            Sort = 0,
            Visible = true,
            Status = true,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        }, ct);

        foreach (var code in permissionCodes)
        {
            var menuId = Guid.NewGuid();
            await db.Menus.AddAsync(new Menu
            {
                Id = menuId,
                TenantId = tenantId,
                ParentId = rootMenuId,
                Name = code,
                Type = MenuType.Button,
                PermissionCode = code,
                Sort = 0,
                Visible = true,
                Status = true,
                Version = 1,
                CreatedAt = now,
                UpdatedAt = now
            }, ct);
            await db.RoleMenus.AddAsync(new RoleMenu
            {
                TenantId = tenantId,
                RoleId = roleId,
                MenuId = menuId
            }, ct);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new ProvisionTenantResponse(tenantId, request.Name, request.Code, userId, request.AdminUsername);
    }

    public async Task LockTenantAsync(Guid tenant, CancellationToken ct)
    {
        var locked = await db.Tenants
            .Where(t => t.Id == tenant && t.Status && (t.ExpireTime == null || t.ExpireTime > DateTimeOffset.UtcNow))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UpdatedAt, t => t.UpdatedAt), ct);

        if (locked == 0) throw new AppException(404, "Tenant not found or inactive.");
    }

    public async Task CommitTenantAsync(Guid tenant, ITenantTransaction tx, CancellationToken ct)
    {
        await db.Tenants
            .Where(t => t.Id == tenant)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.PermissionVersion, t => t.PermissionVersion + 1)
                .SetProperty(t => t.UpdatedAt, DateTimeOffset.UtcNow), ct);
        await tx.CommitAsync(ct);
    }

    public async Task<ITenantTransaction> BeginTransactionAsync(CancellationToken ct)
    {
        var tx = await db.Database.BeginTransactionAsync(ct);
        return new EfTenantTransaction(tx);
    }

    public async Task ValidateDepartmentIdsAsync(Guid tenant, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return;
        var count = await db.Departments.AsNoTracking().CountAsync(d => d.TenantId == tenant && ids.Contains(d.Id) && d.Status, ct);
        if (count != ids.Length) throw new AppException(400, "Reference is inactive, missing or belongs to another tenant.");
    }

    public async Task ValidateRoleIdsAsync(Guid tenant, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return;
        var count = await db.Roles.AsNoTracking().CountAsync(r => r.TenantId == tenant && ids.Contains(r.Id) && r.Status, ct);
        if (count != ids.Length) throw new AppException(400, "Reference is inactive, missing or belongs to another tenant.");
    }

    public async Task ValidatePostIdsAsync(Guid tenant, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return;
        var count = await db.Posts.AsNoTracking().CountAsync(p => p.TenantId == tenant && ids.Contains(p.Id) && p.Status, ct);
        if (count != ids.Length) throw new AppException(400, "Reference is inactive, missing or belongs to another tenant.");
    }

    public async Task ValidateOrganizationIdsAsync(Guid tenant, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return;
        var count = await db.Organizations.AsNoTracking().CountAsync(o => o.TenantId == tenant && ids.Contains(o.Id) && o.Status, ct);
        if (count != ids.Length) throw new AppException(400, "Reference is inactive, missing or belongs to another tenant.");
    }

    public async Task ValidateUserIdsAsync(Guid tenant, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return;
        var count = await db.Users.AsNoTracking().CountAsync(u => u.TenantId == tenant && ids.Contains(u.Id) && u.Status, ct);
        if (count != ids.Length) throw new AppException(400, "Reference is inactive, missing or belongs to another tenant.");
    }

    public async Task ValidateMenuIdsAsync(Guid tenant, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return;
        var count = await db.Menus.AsNoTracking().CountAsync(m => m.TenantId == tenant && ids.Contains(m.Id) && m.Status, ct);
        if (count != ids.Length) throw new AppException(400, "Reference is inactive, missing or belongs to another tenant.");
    }
}
