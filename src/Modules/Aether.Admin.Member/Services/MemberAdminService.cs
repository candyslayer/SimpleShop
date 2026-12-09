using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Entities;
using Aether.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Member.Services;

public interface IMemberAdminService
{
    // Users
    Task<Page<AdminUserListItemDto>> GetUserListAsync(string? keywords, int? status, int? level, string? groupId, string? labelId, bool? isPromoter, int page, int size, CancellationToken ct);
    Task<AdminUserListItemDto> GetUserInfoAsync(Guid id, CancellationToken ct);
    Task UpdateUserAsync(Guid id, AdminUserUpdateRequest req, CancellationToken ct);
    Task DeleteUserAsync(Guid id, CancellationToken ct);
    Task SetUserGroupAsync(Guid id, string groupId, CancellationToken ct);
    Task SetUserTagAsync(Guid id, string tagId, CancellationToken ct);
    Task OperateUserFundsAsync(Guid uid, int integralType, int integralValue, int moneyType, decimal moneyValue, CancellationToken ct);
    Task<Page<AdminUserBillDto>> GetUserDetailByConditionAsync(Guid userId, int type, int page, int size, CancellationToken ct);
    Task<AdminUserTopDetailDto> GetUserTopDetailAsync(Guid userId, CancellationToken ct);

    // Groups
    Task<Page<AdminUserGroupDto>> GetGroupListAsync(int page, int size, CancellationToken ct);
    Task<AdminUserGroupDto> GetGroupInfoAsync(Guid id, CancellationToken ct);
    Task<AdminUserGroupDto> SaveGroupAsync(Guid? id, AdminUserGroupRequest req, CancellationToken ct);
    Task DeleteGroupAsync(Guid id, CancellationToken ct);

    // Tags
    Task<Page<AdminUserTagDto>> GetTagListAsync(int page, int size, CancellationToken ct);
    Task<AdminUserTagDto> GetTagInfoAsync(Guid id, CancellationToken ct);
    Task<AdminUserTagDto> SaveTagAsync(Guid? id, AdminUserTagRequest req, CancellationToken ct);
    Task DeleteTagAsync(Guid id, CancellationToken ct);

    // Levels
    Task<Page<ShopUserLevelDto>> GetLevelListAsync(int page, int size, CancellationToken ct);
    Task SetUserLevelAsync(Guid userId, int levelId, CancellationToken ct);
    Task CleanUserLevelAsync(Guid userId, CancellationToken ct);

    // Bills
    Task<Page<AdminUserBillDto>> GetBillListAsync(int page, int size, CancellationToken ct);
    Task<AdminUserBillDto> GetBillInfoAsync(Guid id, CancellationToken ct);
    Task<AdminUserBillDto> SaveBillAsync(Guid? id, Guid uid, string title, string category, string type, int pm, decimal number, decimal balance, string? linkId, string? mark, int status, CancellationToken ct);
    Task DeleteBillAsync(Guid id, CancellationToken ct);
}

public sealed class MemberAdminService(AppDbContext db, ICurrentUser currentUser) : IMemberAdminService
{
    public async Task<Page<AdminUserListItemDto>> GetUserListAsync(string? keywords, int? status, int? level, string? groupId, string? labelId, bool? isPromoter, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUser>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsLogoff);

        if (!string.IsNullOrWhiteSpace(keywords))
            query = query.Where(x => x.Nickname.Contains(keywords) || x.Phone.Contains(keywords) || x.Account.Contains(keywords));
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        if (level.HasValue) query = query.Where(x => x.Level == level.Value);
        if (!string.IsNullOrWhiteSpace(groupId)) query = query.Where(x => x.GroupId.Contains(groupId));
        if (!string.IsNullOrWhiteSpace(labelId)) query = query.Where(x => x.TagId.Contains(labelId));
        if (isPromoter.HasValue) query = query.Where(x => x.IsPromoter == isPromoter.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminUserListItemDto(
                x.Id, x.Account, x.Nickname, x.Avatar, x.Phone, x.RealName,
                x.NowMoney, x.BrokeragePrice, x.Integral, x.Experience, x.Level,
                x.GroupId, x.TagId, x.Status, x.IsPromoter, x.PayCount, x.SpreadCount,
                x.CreatedAt, x.LastLoginTime))
            .ToListAsync(ct);
        return new Page<AdminUserListItemDto>(items, total, page, size);
    }

    public async Task<AdminUserListItemDto> GetUserInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopUser>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Id == id && !x.IsLogoff)
            .Select(x => new AdminUserListItemDto(
                x.Id, x.Account, x.Nickname, x.Avatar, x.Phone, x.RealName,
                x.NowMoney, x.BrokeragePrice, x.Integral, x.Experience, x.Level,
                x.GroupId, x.TagId, x.Status, x.IsPromoter, x.PayCount, x.SpreadCount,
                x.CreatedAt, x.LastLoginTime))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "会员不存在");
    }

    public async Task UpdateUserAsync(Guid id, AdminUserUpdateRequest req, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var user = await db.Set<ShopUser>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id && !x.IsLogoff, ct)
            ?? throw new AppException(404, "会员不存在");

        if (req.RealName is not null) user.RealName = req.RealName;
        if (req.Phone is not null) user.Phone = req.Phone;
        if (req.Birthday is not null) user.Birthday = req.Birthday;
        if (req.CardId is not null) user.CardId = req.CardId;
        if (req.Mark is not null) user.Mark = req.Mark;
        if (req.Status.HasValue) user.Status = req.Status.Value;
        if (req.IsPromoter.HasValue) user.IsPromoter = req.IsPromoter.Value;
        if (req.Addres is not null) user.Addres = req.Addres;
        if (req.Level.HasValue) user.Level = req.Level.Value;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteUserAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsLogoff, true).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "会员不存在");
    }

    public async Task SetUserGroupAsync(Guid id, string groupId, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.GroupId, groupId).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "会员不存在");
    }

    public async Task SetUserTagAsync(Guid id, string tagId, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TagId, tagId).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "会员不存在");
    }

    public async Task OperateUserFundsAsync(Guid uid, int integralType, int integralValue, int moneyType, decimal moneyValue, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var user = await db.Set<ShopUser>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == uid && !x.IsLogoff, ct)
            ?? throw new AppException(404, "会员不存在");

        if (integralValue > 0)
        {
            var delta = integralType == 1 ? integralValue : -integralValue;
            if (user.Integral + delta < 0) throw new AppException(400, "积分不足");
            user.Integral += delta;
            db.Set<ShopUserIntegralRecord>().Add(new ShopUserIntegralRecord
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                UserId = uid,
                LinkId = "admin",
                LinkType = "system",
                Type = integralType == 1 ? 1 : 2,
                Title = integralType == 1 ? "后台增加积分" : "后台扣减积分",
                Integral = integralValue,
                Balance = user.Integral,
                Mark = "管理员操作",
                Status = 1,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        if (moneyValue > 0)
        {
            var delta = moneyType == 1 ? moneyValue : -moneyValue;
            if (user.NowMoney + delta < 0) throw new AppException(400, "余额不足");
            user.NowMoney += delta;
            db.Set<ShopUserBill>().Add(new ShopUserBill
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                UserId = uid,
                LinkId = "admin",
                Pm = moneyType == 1 ? 1 : 0,
                Title = moneyType == 1 ? "后台增加余额" : "后台扣减余额",
                Category = "now_money",
                Type = "system_add",
                Number = moneyValue,
                Balance = user.NowMoney,
                Mark = "管理员操作",
                Status = 1,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        user.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<Page<AdminUserBillDto>> GetUserDetailByConditionAsync(Guid userId, int type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserBill>().AsNoTracking().Where(x => x.TenantId == tenantId && x.UserId == userId);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminUserBillDto(x.Id, x.UserId, x.LinkId, x.Pm, x.Title, x.Category, x.Type, x.Number, x.Balance, x.Mark, x.Status, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminUserBillDto>(items, total, page, size);
    }

    public async Task<AdminUserTopDetailDto> GetUserTopDetailAsync(Guid userId, CancellationToken ct)
    {
        var user = await GetUserInfoAsync(userId, ct);
        return new AdminUserTopDetailDto(user, user.NowMoney, user.Integral, 0, 0m, user.PayCount, 0m);
    }

    public async Task<Page<AdminUserGroupDto>> GetGroupListAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserGroup>().AsNoTracking().Where(x => x.TenantId == tenantId);
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminUserGroupDto(x.Id, x.GroupName)).ToListAsync(ct);
        return new Page<AdminUserGroupDto>(items, total, page, size);
    }

    public async Task<AdminUserGroupDto> GetGroupInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopUserGroup>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminUserGroupDto(x.Id, x.GroupName)).FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, "分组不存在");
    }

    public async Task<AdminUserGroupDto> SaveGroupAsync(Guid? id, AdminUserGroupRequest req, CancellationToken ct)
    {
        Validation.Text(req.GroupName, 64, "groupName");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopUserGroup entity;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopUserGroup>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id.Value, ct)
                ?? throw new AppException(404, "分组不存在");
            entity.GroupName = req.GroupName;
            entity.UpdatedAt = now;
        }
        else
        {
            entity = new ShopUserGroup { Id = Guid.NewGuid(), TenantId = tenantId, GroupName = req.GroupName, CreatedAt = now, UpdatedAt = now };
            db.Set<ShopUserGroup>().Add(entity);
        }
        await db.SaveChangesAsync(ct);
        return new AdminUserGroupDto(entity.Id, entity.GroupName);
    }

    public async Task DeleteGroupAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUserGroup>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "分组不存在");
    }

    public async Task<Page<AdminUserTagDto>> GetTagListAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserTag>().AsNoTracking().Where(x => x.TenantId == tenantId);
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminUserTagDto(x.Id, x.Name)).ToListAsync(ct);
        return new Page<AdminUserTagDto>(items, total, page, size);
    }

    public async Task<AdminUserTagDto> GetTagInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopUserTag>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminUserTagDto(x.Id, x.Name)).FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, "标签不存在");
    }

    public async Task<AdminUserTagDto> SaveTagAsync(Guid? id, AdminUserTagRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 64, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopUserTag entity;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopUserTag>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id.Value, ct)
                ?? throw new AppException(404, "标签不存在");
            entity.Name = req.Name;
            entity.UpdatedAt = now;
        }
        else
        {
            entity = new ShopUserTag { Id = Guid.NewGuid(), TenantId = tenantId, Name = req.Name, CreatedAt = now, UpdatedAt = now };
            db.Set<ShopUserTag>().Add(entity);
        }
        await db.SaveChangesAsync(ct);
        return new AdminUserTagDto(entity.Id, entity.Name);
    }

    public async Task DeleteTagAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUserTag>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "标签不存在");
    }

    public async Task<Page<ShopUserLevelDto>> GetLevelListAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserLevel>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDel);
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(x => x.Grade).Skip((page - 1) * size).Take(size)
            .Select(x => new ShopUserLevelDto(x.Id, x.Name, x.Experience, x.Grade, x.Discount, x.Icon))
            .ToListAsync(ct);
        return new Page<ShopUserLevelDto>(items, total, page, size);
    }

    public async Task SetUserLevelAsync(Guid userId, int levelId, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Level, levelId).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "会员不存在");
    }

    public Task CleanUserLevelAsync(Guid userId, CancellationToken ct)
        => SetUserLevelAsync(userId, 0, ct);

    public async Task<Page<AdminUserBillDto>> GetBillListAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserBill>().AsNoTracking().Where(x => x.TenantId == tenantId);
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminUserBillDto(x.Id, x.UserId, x.LinkId, x.Pm, x.Title, x.Category, x.Type, x.Number, x.Balance, x.Mark, x.Status, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminUserBillDto>(items, total, page, size);
    }

    public async Task<AdminUserBillDto> GetBillInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopUserBill>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminUserBillDto(x.Id, x.UserId, x.LinkId, x.Pm, x.Title, x.Category, x.Type, x.Number, x.Balance, x.Mark, x.Status, x.CreatedAt))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "账单不存在");
    }

    public async Task<AdminUserBillDto> SaveBillAsync(Guid? id, Guid uid, string title, string category, string type, int pm, decimal number, decimal balance, string? linkId, string? mark, int status, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopUserBill entity;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopUserBill>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id.Value, ct)
                ?? throw new AppException(404, "账单不存在");
        }
        else
        {
            entity = new ShopUserBill { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopUserBill>().Add(entity);
        }
        entity.UserId = uid;
        entity.Title = title;
        entity.Category = category;
        entity.Type = type;
        entity.Pm = pm;
        entity.Number = number;
        entity.Balance = balance;
        entity.LinkId = linkId ?? string.Empty;
        entity.Mark = mark ?? string.Empty;
        entity.Status = status;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new AdminUserBillDto(entity.Id, entity.UserId, entity.LinkId, entity.Pm, entity.Title, entity.Category, entity.Type, entity.Number, entity.Balance, entity.Mark, entity.Status, entity.CreatedAt);
    }

    public async Task DeleteBillAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUserBill>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "账单不存在");
    }
}
