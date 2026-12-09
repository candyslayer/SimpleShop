using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Security.Models;
using Aether.System.Authorization;
using Aether.System.DTOs;
using Aether.System.Entities;
using Aether.System.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IUserRepository
{
    Task<Page<UserDto>> UsersAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct);
    Task<UserDto> SaveUserAsync(AuthorizationSnapshot actor, Guid? id, UserRequest request, string? hash, CancellationToken ct);
    Task DeleteUserAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct);
    Task<bool> HasUsersInDepartmentAsync(Guid tenantId, Guid deptId, CancellationToken ct);
}

public sealed class UserRepository(SystemDb db, ITenantRepository tenants) : IUserRepository
{
    public async Task<Page<UserDto>> UsersAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct)
    {
        var hasSearch = !string.IsNullOrWhiteSpace(search);
        var searchLower = hasSearch ? search!.ToLowerInvariant() : "";

        var query = db.Users.AsNoTracking().ApplyUserDataPermission(actor);
        if (hasSearch)
        {
            query = query.Where(u => u.Username.ToLower().Contains(searchLower) || u.Nickname.ToLower().Contains(searchLower));
        }

        var total = await query.CountAsync(ct);

        var pagedUsers = await query
            .OrderBy(u => u.CreatedAt)
            .ThenBy(u => u.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(u => new
            {
                u.Id,
                u.Username,
                u.Nickname,
                u.DeptId,
                u.Email,
                u.Mobile,
                u.Status,
                u.Version
            })
            .ToListAsync(ct);

        if (pagedUsers.Count == 0)
        {
            return new Page<UserDto>([], total, page, size);
        }

        var userIds = pagedUsers.Select(u => u.Id).ToList();
        var userRoles = await db.UserRoles.AsNoTracking()
            .Where(ur => ur.TenantId == actor.TenantId && userIds.Contains(ur.UserId))
            .ToListAsync(ct);
        var userPosts = await db.UserPosts.AsNoTracking()
            .Where(up => up.TenantId == actor.TenantId && userIds.Contains(up.UserId))
            .ToListAsync(ct);

        var roleMap = userRoles.GroupBy(ur => ur.UserId).ToDictionary(g => g.Key, g => g.Select(x => x.RoleId).ToArray());
        var postMap = userPosts.GroupBy(up => up.UserId).ToDictionary(g => g.Key, g => g.Select(x => x.PostId).ToArray());

        var items = pagedUsers.Select(u => new UserDto(
            u.Id,
            u.Username,
            u.Nickname,
            u.DeptId,
            u.Email,
            u.Mobile,
            u.Status,
            u.Version,
            roleMap.TryGetValue(u.Id, out var rIds) ? rIds : [],
            postMap.TryGetValue(u.Id, out var pIds) ? pIds : []
        )).ToList();

        return new Page<UserDto>(items, total, page, size);
    }

    public async Task<UserDto> SaveUserAsync(AuthorizationSnapshot actor, Guid? id, UserRequest r, string? hash, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(actor.TenantId, ct);
        await tenants.ValidateDepartmentIdsAsync(actor.TenantId, [r.DeptId], ct);
        await tenants.ValidateRoleIdsAsync(actor.TenantId, r.RoleIds, ct);
        await tenants.ValidatePostIdsAsync(actor.TenantId, r.PostIds, ct);

        var userId = id ?? Guid.NewGuid();
        if (id is not null)
        {
            var origUser = await db.Users.AsNoTracking()
                .Where(u => u.TenantId == actor.TenantId && u.Id == userId)
                .Select(u => new
                {
                    u.Id,
                    u.Username,
                    u.Nickname,
                    u.DeptId,
                    u.Email,
                    u.Mobile,
                    u.Status,
                    u.Version
                })
                .SingleOrDefaultAsync(ct) ?? throw new AppException(404, "User not found.");

            var origRoleIds = await db.UserRoles.AsNoTracking()
                .Where(ur => ur.TenantId == actor.TenantId && ur.UserId == userId)
                .Select(ur => ur.RoleId)
                .ToArrayAsync(ct);

            if (!DataPermissionService.CanAccessUser(actor, userId, origUser.DeptId))
                throw new AppException(403, "User is outside your data scope.");
            if (origUser.DeptId != r.DeptId)
                DataPermissionService.DemandDepartment(actor, r.DeptId);
            if (!actor.IsAdministrator && !origRoleIds.Order().SequenceEqual(r.RoleIds.Order()))
                throw new AppException(403, "Only administrators can bind roles.");

            var protectedUser = await db.UserRoles.AsNoTracking()
                .Where(ur => ur.TenantId == actor.TenantId && ur.UserId == userId)
                .Join(db.Roles.AsNoTracking().Where(role => role.TenantId == actor.TenantId && role.Type == RoleType.System),
                      ur => ur.RoleId,
                      role => role.Id,
                      (ur, role) => ur)
                .AnyAsync(ct);

            if (protectedUser && !actor.IsAdministrator)
                throw new AppException(403, "Only administrators can modify a system administrator.");
            if (protectedUser && (!r.Status || !origRoleIds.Order().SequenceEqual(r.RoleIds.Order())))
                throw new AppException(409, "System administrator membership cannot be removed or disabled.");
        }
        else
        {
            DataPermissionService.DemandDepartment(actor, r.DeptId);
            if (!actor.IsAdministrator && r.RoleIds.Length != 0)
                throw new AppException(403, "Only administrators can bind roles.");
        }

        if (id is null)
        {
            var newUser = new User
            {
                Id = userId,
                TenantId = actor.TenantId,
                DeptId = r.DeptId,
                Username = r.Username,
                PasswordHash = hash ?? "",
                Nickname = r.Nickname,
                Email = r.Email,
                Mobile = r.Mobile,
                Status = r.Status,
                SecurityStamp = Guid.NewGuid(),
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow,
                Version = 1
            };
            await db.Users.AddAsync(newUser, ct);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            int affected;
            if (hash != null)
            {
                var newStamp = Guid.NewGuid();
                affected = await db.Users
                    .Where(u => u.TenantId == actor.TenantId && u.Id == userId && u.Version == r.Version)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(u => u.DeptId, r.DeptId)
                        .SetProperty(u => u.Username, r.Username)
                        .SetProperty(u => u.PasswordHash, hash)
                        .SetProperty(u => u.Nickname, r.Nickname)
                        .SetProperty(u => u.Email, r.Email)
                        .SetProperty(u => u.Mobile, r.Mobile)
                        .SetProperty(u => u.Status, r.Status)
                        .SetProperty(u => u.SecurityStamp, newStamp)
                        .SetProperty(u => u.Version, u => u.Version + 1)
                        .SetProperty(u => u.UpdatedAt, DateTimeOffset.UtcNow), ct);
            }
            else
            {
                affected = await db.Users
                    .Where(u => u.TenantId == actor.TenantId && u.Id == userId && u.Version == r.Version)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(u => u.DeptId, r.DeptId)
                        .SetProperty(u => u.Username, r.Username)
                        .SetProperty(u => u.Nickname, r.Nickname)
                        .SetProperty(u => u.Email, r.Email)
                        .SetProperty(u => u.Mobile, r.Mobile)
                        .SetProperty(u => u.Status, r.Status)
                        .SetProperty(u => u.Version, u => u.Version + 1)
                        .SetProperty(u => u.UpdatedAt, DateTimeOffset.UtcNow), ct);
            }

            if (affected == 0) throw new AppException(409, "Resource changed or does not exist; reload and retry.");
        }

        await db.UserRoles.Where(ur => ur.TenantId == actor.TenantId && ur.UserId == userId).ExecuteDeleteAsync(ct);
        await db.UserPosts.Where(up => up.TenantId == actor.TenantId && up.UserId == userId).ExecuteDeleteAsync(ct);

        if (r.RoleIds.Length > 0)
        {
            await db.UserRoles.AddRangeAsync(r.RoleIds.Select(rid => new UserRole { TenantId = actor.TenantId, UserId = userId, RoleId = rid }), ct);
        }
        if (r.PostIds.Length > 0)
        {
            await db.UserPosts.AddRangeAsync(r.PostIds.Select(pid => new UserPost { TenantId = actor.TenantId, UserId = userId, PostId = pid }), ct);
        }
        await db.SaveChangesAsync(ct);

        await tenants.CommitTenantAsync(actor.TenantId, tx, ct);
        return new UserDto(userId, r.Username, r.Nickname, r.DeptId, r.Email, r.Mobile, r.Status, id is null ? 1 : r.Version + 1, r.RoleIds, r.PostIds);
    }

    public async Task DeleteUserAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
    {
        if (id == actor.UserId) throw new AppException(409, "Cannot delete the signed-in user.");
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(actor.TenantId, ct);

        var user = await db.Users.AsNoTracking()
            .Where(u => u.TenantId == actor.TenantId && u.Id == id)
            .Select(u => new { u.Id, u.DeptId })
            .SingleOrDefaultAsync(ct) ?? throw new AppException(404, "User not found.");

        if (!DataPermissionService.CanAccessUser(actor, id, user.DeptId))
            throw new AppException(403, "User is outside your data scope.");

        var protectedUser = await db.UserRoles.AsNoTracking()
            .Where(ur => ur.TenantId == actor.TenantId && ur.UserId == id)
            .Join(db.Roles.AsNoTracking().Where(role => role.TenantId == actor.TenantId && role.Type == RoleType.System),
                  ur => ur.RoleId,
                  role => role.Id,
                  (ur, role) => ur)
                .AnyAsync(ct);

        if (protectedUser) throw new AppException(409, "System administrator cannot be deleted.");

        await db.Users.Where(u => u.TenantId == actor.TenantId && u.Id == id).ExecuteDeleteAsync(ct);
        await tenants.CommitTenantAsync(actor.TenantId, tx, ct);
    }

    public Task<bool> HasUsersInDepartmentAsync(Guid tenantId, Guid deptId, CancellationToken ct)
    {
        return db.Users.AsNoTracking().AnyAsync(u => u.TenantId == tenantId && u.DeptId == deptId, ct);
    }
}
