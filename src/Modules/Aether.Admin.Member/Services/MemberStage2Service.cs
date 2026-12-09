using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Entities;
using Aether.Security.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aether.Modules.Member.Services;

public interface IMemberStage2Service
{
    // Finance
    Task<Page<AdminRechargeLogDto>> GetRechargeLogListAsync(string? keywords, bool? paid, int page, int size, CancellationToken ct);
    Task DeleteRechargeLogAsync(Guid id, CancellationToken ct);
    Task<AdminBalanceStatsDto> GetRechargeBalanceStatsAsync(CancellationToken ct);
    Task<Page<AdminExtractApplyDto>> GetExtractApplyListAsync(int? status, string? keywords, int page, int size, CancellationToken ct);
    Task UpdateExtractApplyAsync(AdminExtractUpdateRequest req, CancellationToken ct);
    Task<AdminBalanceStatsDto> GetExtractBalanceStatsAsync(CancellationToken ct);
    Task<Page<AdminUserBillDto>> GetFundsMonitorListAsync(string? keywords, int? pm, int page, int size, CancellationToken ct);
    Task<Page<BrokerageRecordDto>> GetFundsMonitorBrokerageAsync(Guid uid, int page, int size, CancellationToken ct);

    // Spread / Retail
    Task<Page<AdminUserListItemDto>> GetRetailUserListAsync(string? keywords, int page, int size, CancellationToken ct);
    Task<AdminRetailStatisticsDto> GetRetailStatisticsAsync(CancellationToken ct);
    AdminRetailConfigDto GetRetailConfig();
    AdminRetailConfigDto SetRetailConfig(AdminRetailConfigDto req);
    Task<Page<AdminUserListItemDto>> GetRetailSpreadUsersAsync(AdminRetailUserQueryRequest req, CancellationToken ct);
    Task<Page<AdminRetailOrderDto>> GetRetailSpreadOrdersAsync(AdminRetailUserQueryRequest req, CancellationToken ct);
    Task SaveSpreadRelationAsync(Guid uid, Guid spreadUid, CancellationToken ct);
    Task CleanSpreadRelationAsync(Guid id, CancellationToken ct);

    // System User Level & Task
    Task<Page<AdminSystemUserLevelDetailDto>> GetSystemLevelListAsync(string? name, bool? isShow, int page, int size, CancellationToken ct);
    Task<AdminSystemUserLevelDetailDto> GetSystemLevelInfoAsync(Guid id, CancellationToken ct);
    Task<AdminSystemUserLevelDetailDto> SaveSystemLevelAsync(AdminSystemUserLevelRequest req, CancellationToken ct);
    Task DeleteSystemLevelAsync(Guid id, CancellationToken ct);
    Task SetSystemLevelUseAsync(Guid id, bool isShow, CancellationToken ct);
    Task<Page<AdminUserTaskDto>> GetTaskListAsync(int? levelId, string? name, int page, int size, CancellationToken ct);
    Task<AdminUserTaskDto> GetTaskInfoAsync(Guid id, CancellationToken ct);
    Task<AdminUserTaskDto> SaveTaskAsync(AdminUserTaskRequest req, CancellationToken ct);
    Task DeleteTaskAsync(Guid id, CancellationToken ct);
}

public sealed class MemberStage2Service(AppDbContext db, ICurrentUser currentUser, IMemoryCache cache) : IMemberStage2Service
{
    public async Task<Page<AdminRechargeLogDto>> GetRechargeLogListAsync(string? keywords, bool? paid, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserRecharge>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.OrderId.Contains(keywords));
        if (paid.HasValue) query = query.Where(x => x.Paid == paid.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminRechargeLogDto(x.Id, x.UserId, x.OrderId, x.Price, x.GivePrice, x.RechargeType, x.Paid, x.PayTime, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminRechargeLogDto>(items, total, page, size);
    }

    public async Task DeleteRechargeLogAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUserRecharge>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "充值记录不存在");
    }

    public async Task<AdminBalanceStatsDto> GetRechargeBalanceStatsAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var today = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        var monthStart = new DateTimeOffset(today.Year, today.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var q = db.Set<ShopUserRecharge>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Paid);
        var total = await q.SumAsync(x => (decimal?)x.Price, ct) ?? 0m;
        var todaySum = await q.Where(x => x.CreatedAt >= today).SumAsync(x => (decimal?)x.Price, ct) ?? 0m;
        var monthSum = await q.Where(x => x.CreatedAt >= monthStart).SumAsync(x => (decimal?)x.Price, ct) ?? 0m;
        return new AdminBalanceStatsDto(total, todaySum, monthSum);
    }

    public async Task<Page<AdminExtractApplyDto>> GetExtractApplyListAsync(int? status, string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserExtract>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.RealName.Contains(keywords));

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminExtractApplyDto(x.Id, x.UserId, x.RealName, x.ExtractType, x.BankCode, x.BankName, x.AlipayCode, x.Wechat, x.ExtractPrice, x.Balance, x.Status, x.Mark, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminExtractApplyDto>(items, total, page, size);
    }

    public async Task UpdateExtractApplyAsync(AdminExtractUpdateRequest req, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var extract = await db.Set<ShopUserExtract>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id, ct)
            ?? throw new AppException(404, "提现申请不存在");
        if (extract.Status != 0) throw new AppException(400, "该提现申请已处理");

        extract.Status = req.Status;
        if (!string.IsNullOrWhiteSpace(req.FailMsg)) extract.Mark = req.FailMsg;
        extract.UpdatedAt = now;

        if (req.Status == -1)
        {
            await db.Set<ShopUser>().Where(x => x.TenantId == tenantId && x.Id == extract.UserId)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.BrokeragePrice, x => x.BrokeragePrice + extract.ExtractPrice).SetProperty(x => x.UpdatedAt, now), ct);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<AdminBalanceStatsDto> GetExtractBalanceStatsAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var today = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        var monthStart = new DateTimeOffset(today.Year, today.Month, 1, 0, 0, 0, TimeSpan.Zero);
        var q = db.Set<ShopUserExtract>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Status == 1);
        var total = await q.SumAsync(x => (decimal?)x.ExtractPrice, ct) ?? 0m;
        var todaySum = await q.Where(x => x.CreatedAt >= today).SumAsync(x => (decimal?)x.ExtractPrice, ct) ?? 0m;
        var monthSum = await q.Where(x => x.CreatedAt >= monthStart).SumAsync(x => (decimal?)x.ExtractPrice, ct) ?? 0m;
        return new AdminBalanceStatsDto(total, todaySum, monthSum);
    }

    public async Task<Page<AdminUserBillDto>> GetFundsMonitorListAsync(string? keywords, int? pm, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserBill>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Title.Contains(keywords) || x.Mark.Contains(keywords));
        if (pm.HasValue) query = query.Where(x => x.Pm == pm.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminUserBillDto(x.Id, x.UserId, x.LinkId, x.Pm, x.Title, x.Category, x.Type, x.Number, x.Balance, x.Mark, x.Status, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminUserBillDto>(items, total, page, size);
    }

    public async Task<Page<BrokerageRecordDto>> GetFundsMonitorBrokerageAsync(Guid uid, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserBrokerageRecord>().AsNoTracking().Where(x => x.TenantId == tenantId && x.UserId == uid);
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new BrokerageRecordDto(x.Id, x.Title, x.Type, x.Price, x.Balance, x.Mark, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<BrokerageRecordDto>(items, total, page, size);
    }

    public async Task<Page<AdminUserListItemDto>> GetRetailUserListAsync(string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUser>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsLogoff && x.IsPromoter);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Nickname.Contains(keywords) || x.Phone.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.SpreadCount).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminUserListItemDto(
                x.Id, x.Account, x.Nickname, x.Avatar, x.Phone, x.RealName,
                x.NowMoney, x.BrokeragePrice, x.Integral, x.Experience, x.Level,
                x.GroupId, x.TagId, x.Status, x.IsPromoter, x.PayCount, x.SpreadCount,
                x.CreatedAt, x.LastLoginTime))
            .ToListAsync(ct);
        return new Page<AdminUserListItemDto>(items, total, page, size);
    }

    public async Task<AdminRetailStatisticsDto> GetRetailStatisticsAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var users = await db.Set<ShopUser>().AsNoTracking().CountAsync(x => x.TenantId == tenantId && x.IsPromoter && !x.IsLogoff, ct);
        var orders = await db.Set<ShopUserBrokerageRecord>().AsNoTracking().CountAsync(x => x.TenantId == tenantId && x.LinkType == "order", ct);
        var totalBrok = await db.Set<ShopUserBrokerageRecord>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Type == 1).SumAsync(x => (decimal?)x.Price, ct) ?? 0m;
        var extractBrok = await db.Set<ShopUserExtract>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Status == 1).SumAsync(x => (decimal?)x.ExtractPrice, ct) ?? 0m;
        return new AdminRetailStatisticsDto(users, orders, totalBrok, extractBrok);
    }

    public AdminRetailConfigDto GetRetailConfig()
    {
        var key = $"shop:retail:config:{currentUser.Snapshot.TenantId}";
        return cache.TryGetValue<AdminRetailConfigDto>(key, out var cfg) && cfg is not null
            ? cfg
            : new AdminRetailConfigDto(true, 10, 5, 1, 10m);
    }

    public AdminRetailConfigDto SetRetailConfig(AdminRetailConfigDto req)
    {
        var key = $"shop:retail:config:{currentUser.Snapshot.TenantId}";
        cache.Set(key, req);
        return req;
    }

    public async Task<Page<AdminUserListItemDto>> GetRetailSpreadUsersAsync(AdminRetailUserQueryRequest req, CancellationToken ct)
    {
        Validation.Paging(req.Page, req.Size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUser>().AsNoTracking().Where(x => x.TenantId == tenantId && x.SpreadUid == req.UserId && !x.IsLogoff);
        if (!string.IsNullOrWhiteSpace(req.Keywords)) query = query.Where(x => x.Nickname.Contains(req.Keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((req.Page - 1) * req.Size).Take(req.Size)
            .Select(x => new AdminUserListItemDto(
                x.Id, x.Account, x.Nickname, x.Avatar, x.Phone, x.RealName,
                x.NowMoney, x.BrokeragePrice, x.Integral, x.Experience, x.Level,
                x.GroupId, x.TagId, x.Status, x.IsPromoter, x.PayCount, x.SpreadCount,
                x.CreatedAt, x.LastLoginTime))
            .ToListAsync(ct);
        return new Page<AdminUserListItemDto>(items, total, req.Page, req.Size);
    }

    public async Task<Page<AdminRetailOrderDto>> GetRetailSpreadOrdersAsync(AdminRetailUserQueryRequest req, CancellationToken ct)
    {
        Validation.Paging(req.Page, req.Size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserBrokerageRecord>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == req.UserId && x.LinkType == "order");
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((req.Page - 1) * req.Size).Take(req.Size)
            .Select(x => new AdminRetailOrderDto(x.Id, x.LinkId, x.Title, x.Price, x.Balance, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminRetailOrderDto>(items, total, req.Page, req.Size);
    }

    public async Task SaveSpreadRelationAsync(Guid uid, Guid spreadUid, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == uid)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.SpreadUid, spreadUid)
                .SetProperty(x => x.SpreadTime, DateTimeOffset.UtcNow)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "会员不存在");
    }

    public async Task CleanSpreadRelationAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.SpreadUid, (Guid?)null)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "会员不存在");
    }

    public async Task<Page<AdminSystemUserLevelDetailDto>> GetSystemLevelListAsync(string? name, bool? isShow, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserLevel>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDel);
        if (!string.IsNullOrWhiteSpace(name)) query = query.Where(x => x.Name.Contains(name));
        if (isShow.HasValue) query = query.Where(x => x.IsShow == isShow.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(x => x.Grade).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminSystemUserLevelDetailDto(x.Id, x.Name, x.Experience, x.IsShow, x.Grade, x.Discount, x.Icon))
            .ToListAsync(ct);
        return new Page<AdminSystemUserLevelDetailDto>(items, total, page, size);
    }

    public async Task<AdminSystemUserLevelDetailDto> GetSystemLevelInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopUserLevel>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id && !x.IsDel)
            .Select(x => new AdminSystemUserLevelDetailDto(x.Id, x.Name, x.Experience, x.IsShow, x.Grade, x.Discount, x.Icon))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "会员等级不存在");
    }

    public async Task<AdminSystemUserLevelDetailDto> SaveSystemLevelAsync(AdminSystemUserLevelRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 128, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopUserLevel entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopUserLevel>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "会员等级不存在");
        }
        else
        {
            entity = new ShopUserLevel { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopUserLevel>().Add(entity);
        }
        entity.Name = req.Name;
        entity.Experience = req.Experience;
        entity.IsShow = req.IsShow;
        entity.Grade = req.Grade;
        entity.Discount = req.Discount;
        entity.Icon = req.Icon;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new AdminSystemUserLevelDetailDto(entity.Id, entity.Name, entity.Experience, entity.IsShow, entity.Grade, entity.Discount, entity.Icon);
    }

    public async Task DeleteSystemLevelAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUserLevel>().Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "会员等级不存在");
    }

    public async Task SetSystemLevelUseAsync(Guid id, bool isShow, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUserLevel>().Where(x => x.TenantId == tenantId && x.Id == id && !x.IsDel)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsShow, isShow).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "会员等级不存在");
    }

    public async Task<Page<AdminUserTaskDto>> GetTaskListAsync(int? levelId, string? name, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopUserTask>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (levelId.HasValue) query = query.Where(x => x.LevelId == levelId.Value);
        if (!string.IsNullOrWhiteSpace(name)) query = query.Where(x => x.Name.Contains(name));

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(x => x.Sort).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminUserTaskDto(x.Id, x.LevelId, x.Name, x.TaskType, x.Number, x.Experience, x.IsShow, x.IsMust, x.Sort, x.Illustrate))
            .ToListAsync(ct);
        return new Page<AdminUserTaskDto>(items, total, page, size);
    }

    public async Task<AdminUserTaskDto> GetTaskInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopUserTask>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminUserTaskDto(x.Id, x.LevelId, x.Name, x.TaskType, x.Number, x.Experience, x.IsShow, x.IsMust, x.Sort, x.Illustrate))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "等级任务不存在");
    }

    public async Task<AdminUserTaskDto> SaveTaskAsync(AdminUserTaskRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 128, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopUserTask entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopUserTask>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "等级任务不存在");
        }
        else
        {
            entity = new ShopUserTask { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopUserTask>().Add(entity);
        }
        entity.LevelId = req.LevelId;
        entity.Name = req.Name;
        entity.TaskType = req.TaskType;
        entity.Number = req.Number;
        entity.Experience = req.Experience;
        entity.IsShow = req.IsShow;
        entity.IsMust = req.IsMust;
        entity.Sort = req.Sort;
        entity.Illustrate = req.Illustrate;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new AdminUserTaskDto(entity.Id, entity.LevelId, entity.Name, entity.TaskType, entity.Number, entity.Experience, entity.IsShow, entity.IsMust, entity.Sort, entity.Illustrate);
    }

    public async Task DeleteTaskAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopUserTask>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "等级任务不存在");
    }
}
