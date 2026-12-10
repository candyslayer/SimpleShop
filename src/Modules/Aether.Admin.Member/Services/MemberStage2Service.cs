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
    Task<Page<AdminRetailUserDto>> GetRetailUserListAsync(string? keywords, string? dateLimit, int page, int size, CancellationToken ct);
    Task<AdminRetailStatisticsDto> GetRetailStatisticsAsync(string? keywords, string? dateLimit, CancellationToken ct);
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

    private static (DateTimeOffset? Start, DateTimeOffset? End) ResolveDateRange(string? dateLimit)
    {
        if (string.IsNullOrWhiteSpace(dateLimit)) return (null, null);
        var todayUtc = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        switch (dateLimit.Trim().ToLowerInvariant())
        {
            case "today":
                return (todayUtc, todayUtc.AddDays(1));
            case "yesterday":
                return (todayUtc.AddDays(-1), todayUtc);
            case "lately7":
                return (todayUtc.AddDays(-6), todayUtc.AddDays(1));
            case "lately30":
                return (todayUtc.AddDays(-29), todayUtc.AddDays(1));
            case "month":
                var monthStart = new DateTimeOffset(todayUtc.Year, todayUtc.Month, 1, 0, 0, 0, TimeSpan.Zero);
                return (monthStart, monthStart.AddMonths(1));
            case "year":
                var yearStart = new DateTimeOffset(todayUtc.Year, 1, 1, 0, 0, 0, TimeSpan.Zero);
                return (yearStart, yearStart.AddYears(1));
            default:
                var parts = dateLimit.Split(" - ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (parts.Length == 2
                    && DateTime.TryParse(parts[0], out var startDt)
                    && DateTime.TryParse(parts[1], out var endDt))
                {
                    var s = new DateTimeOffset(startDt.Date, TimeSpan.Zero);
                    var e = new DateTimeOffset(endDt.Date.AddDays(1), TimeSpan.Zero);
                    return (s, e);
                }
                return (null, null);
        }
    }

    public async Task<Page<AdminRetailUserDto>> GetRetailUserListAsync(string? keywords, string? dateLimit, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var (start, end) = ResolveDateRange(dateLimit);

        var query = db.Set<ShopUser>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsLogoff && (x.IsPromoter || x.SpreadCount > 0));
        if (!string.IsNullOrWhiteSpace(keywords))
        {
            query = query.Where(x => x.Nickname.Contains(keywords) || x.Phone.Contains(keywords) || x.RealName.Contains(keywords));
        }
        if (start.HasValue) query = query.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) query = query.Where(x => x.CreatedAt < end.Value);

        var total = await query.LongCountAsync(ct);
        var users = await query
            .OrderByDescending(x => x.SpreadCount)
            .ThenByDescending(x => x.BrokeragePrice)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        if (users.Count == 0)
            return new Page<AdminRetailUserDto>([], total, page, size);

        var userIds = users.Select(x => x.Id).ToList();
        var spreadUids = users.Where(x => x.SpreadUid.HasValue).Select(x => x.SpreadUid!.Value).Distinct().ToList();

        var superiorNames = spreadUids.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Set<ShopUser>().AsNoTracking()
                .Where(x => x.TenantId == tenantId && spreadUids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => string.IsNullOrWhiteSpace(x.Nickname) ? x.Account : x.Nickname, ct);

        var brokQuery = db.Set<ShopUserBrokerageRecord>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && userIds.Contains(x.UserId));
        if (start.HasValue) brokQuery = brokQuery.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) brokQuery = brokQuery.Where(x => x.CreatedAt < end.Value);

        var brokRecords = await brokQuery
            .Select(x => new { x.UserId, x.LinkType, x.Type, x.Status, x.Price })
            .ToListAsync(ct);

        var extractQuery = db.Set<ShopUserExtract>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && userIds.Contains(x.UserId) && x.Status == 1);
        if (start.HasValue) extractQuery = extractQuery.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) extractQuery = extractQuery.Where(x => x.CreatedAt < end.Value);

        var extractRecords = await extractQuery
            .Select(x => new { x.UserId, x.ExtractPrice })
            .ToListAsync(ct);

        var items = users.Select(u =>
        {
            var uBrok = brokRecords.Where(b => b.UserId == u.Id).ToList();
            var orderCount = uBrok.Count(b => b.LinkType == "order" && b.Type == 1);
            var orderPrice = uBrok.Where(b => b.LinkType == "order" && b.Type == 1).Sum(b => b.Price);
            var freezeBrokerage = uBrok.Where(b => b.Status == 2 && b.Type == 1).Sum(b => b.Price);
            var uExt = extractRecords.Where(e => e.UserId == u.Id).ToList();
            var extPrice = uExt.Sum(e => e.ExtractPrice);
            var extCount = uExt.Count;
            string? superiorName = u.SpreadUid.HasValue && superiorNames.TryGetValue(u.SpreadUid.Value, out var sn) ? sn : null;

            return new AdminRetailUserDto(
                u.Id, u.Account, u.Nickname, u.Avatar, u.Phone, u.RealName,
                u.BrokeragePrice, freezeBrokerage, u.SpreadCount,
                orderCount, orderPrice, extPrice, extCount,
                u.SpreadUid, superiorName, u.SpreadTime, u.IsPromoter, u.CreatedAt);
        }).ToList();

        return new Page<AdminRetailUserDto>(items, total, page, size);
    }

    public async Task<AdminRetailStatisticsDto> GetRetailStatisticsAsync(string? keywords, string? dateLimit, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var (start, end) = ResolveDateRange(dateLimit);

        var userQuery = db.Set<ShopUser>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsLogoff && (x.IsPromoter || x.SpreadCount > 0));
        if (!string.IsNullOrWhiteSpace(keywords))
        {
            userQuery = userQuery.Where(x => x.Nickname.Contains(keywords) || x.Phone.Contains(keywords) || x.RealName.Contains(keywords));
        }

        List<Guid>? matchedUserIds = null;
        if (!string.IsNullOrWhiteSpace(keywords))
        {
            matchedUserIds = await userQuery.Select(x => x.Id).ToListAsync(ct);
        }

        if (start.HasValue) userQuery = userQuery.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) userQuery = userQuery.Where(x => x.CreatedAt < end.Value);
        var users = await userQuery.CountAsync(ct);

        var brokQuery = db.Set<ShopUserBrokerageRecord>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (matchedUserIds is not null) brokQuery = brokQuery.Where(x => matchedUserIds.Contains(x.UserId));
        if (start.HasValue) brokQuery = brokQuery.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) brokQuery = brokQuery.Where(x => x.CreatedAt < end.Value);

        var orders = await brokQuery.CountAsync(x => x.LinkType == "order", ct);
        var totalBrok = await brokQuery.Where(x => x.Type == 1).SumAsync(x => (decimal?)x.Price, ct) ?? 0m;

        var extractQuery = db.Set<ShopUserExtract>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Status == 1);
        if (matchedUserIds is not null) extractQuery = extractQuery.Where(x => matchedUserIds.Contains(x.UserId));
        if (start.HasValue) extractQuery = extractQuery.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) extractQuery = extractQuery.Where(x => x.CreatedAt < end.Value);

        var extractBrok = await extractQuery.SumAsync(x => (decimal?)x.ExtractPrice, ct) ?? 0m;
        return new AdminRetailStatisticsDto(users, orders, totalBrok, extractBrok);
    }

    public AdminRetailConfigDto GetRetailConfig()
    {
        var key = $"shop:retail:config:{currentUser.Snapshot.TenantId}";
        return cache.TryGetValue<AdminRetailConfigDto>(key, out var cfg) && cfg is not null
            ? cfg
            : new AdminRetailConfigDto(true, 1, 10, 5, 1, 0m, 0, 10m, "中国银行\n中国农业银行\n中国工商银行\n中国建设银行\n招商银行");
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
        var (start, end) = ResolveDateRange(req.DateLimit);

        var firstLevelIds = await db.Set<ShopUser>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.SpreadUid == req.UserId && !x.IsLogoff)
            .Select(x => x.Id)
            .ToListAsync(ct);

        IQueryable<ShopUser> query;
        if (req.Type == 1)
        {
            query = db.Set<ShopUser>().AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.SpreadUid == req.UserId && !x.IsLogoff);
        }
        else if (req.Type == 2)
        {
            query = firstLevelIds.Count == 0
                ? db.Set<ShopUser>().AsNoTracking().Where(x => false)
                : db.Set<ShopUser>().AsNoTracking()
                    .Where(x => x.TenantId == tenantId && x.SpreadUid.HasValue && firstLevelIds.Contains(x.SpreadUid.Value) && !x.IsLogoff);
        }
        else
        {
            query = db.Set<ShopUser>().AsNoTracking()
                .Where(x => x.TenantId == tenantId && !x.IsLogoff &&
                    (x.SpreadUid == req.UserId || (x.SpreadUid.HasValue && firstLevelIds.Contains(x.SpreadUid.Value))));
        }

        if (!string.IsNullOrWhiteSpace(req.Keywords))
        {
            query = query.Where(x => x.Nickname.Contains(req.Keywords) || x.Phone.Contains(req.Keywords));
        }
        if (start.HasValue) query = query.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) query = query.Where(x => x.CreatedAt < end.Value);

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
        var (start, end) = ResolveDateRange(req.DateLimit);

        var query = db.Set<ShopUserBrokerageRecord>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == req.UserId && x.LinkType == "order");
        if (req.Type == 1) query = query.Where(x => x.Title.Contains("一级") || !x.Title.Contains("二级"));
        else if (req.Type == 2) query = query.Where(x => x.Title.Contains("二级"));
        if (!string.IsNullOrWhiteSpace(req.Keywords))
        {
            query = query.Where(x => x.LinkId.Contains(req.Keywords) || x.Title.Contains(req.Keywords));
        }
        if (start.HasValue) query = query.Where(x => x.CreatedAt >= start.Value);
        if (end.HasValue) query = query.Where(x => x.CreatedAt < end.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((req.Page - 1) * req.Size).Take(req.Size)
            .Select(x => new AdminRetailOrderDto(x.Id, x.LinkId, x.Title, x.Price, x.Balance, x.Status, x.Mark, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminRetailOrderDto>(items, total, req.Page, req.Size);
    }

    public async Task SaveSpreadRelationAsync(Guid uid, Guid spreadUid, CancellationToken ct)
    {
        if (uid == spreadUid) throw new AppException(400, "上级推广人不能是自己");
        var tenantId = currentUser.Snapshot.TenantId;

        var user = await db.Set<ShopUser>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == uid, ct)
            ?? throw new AppException(404, "会员不存在");
        var superior = await db.Set<ShopUser>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == spreadUid && !x.IsLogoff, ct)
            ?? throw new AppException(404, "上级推广人不存在");

        var oldSpreadUid = user.SpreadUid;
        user.SpreadUid = spreadUid;
        user.SpreadTime = DateTimeOffset.UtcNow;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        if (!superior.IsPromoter)
        {
            superior.IsPromoter = true;
            superior.UpdatedAt = DateTimeOffset.UtcNow;
        }
        await db.SaveChangesAsync(ct);

        await SyncSpreadCountAsync(tenantId, spreadUid, ct);
        if (oldSpreadUid.HasValue && oldSpreadUid.Value != spreadUid)
        {
            await SyncSpreadCountAsync(tenantId, oldSpreadUid.Value, ct);
        }
    }

    public async Task CleanSpreadRelationAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var user = await db.Set<ShopUser>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct)
            ?? throw new AppException(404, "会员不存在");

        var oldSpreadUid = user.SpreadUid;
        user.SpreadUid = null;
        user.SpreadTime = null;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        if (oldSpreadUid.HasValue)
        {
            await SyncSpreadCountAsync(tenantId, oldSpreadUid.Value, ct);
        }
    }

    private async Task SyncSpreadCountAsync(Guid tenantId, Guid superiorId, CancellationToken ct)
    {
        var count = await db.Set<ShopUser>().AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.SpreadUid == superiorId && !x.IsLogoff, ct);
        await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == superiorId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.SpreadCount, count)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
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
