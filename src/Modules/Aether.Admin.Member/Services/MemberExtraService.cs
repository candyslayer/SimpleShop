using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Member.Auth;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Member.Services;

public interface IMemberExtraService
{
    // Sign
    List<SignConfigItemDto> GetSignConfig();
    Task<SignSummaryDto> GetSignSummaryAsync(CancellationToken ct);
    Task<SignSummaryDto> GetSignUserInfoAsync(UserSignInfoRequest req, CancellationToken ct);
    Task<SignResultDto> DoSignAsync(CancellationToken ct);
    Task<Page<SignRecordDto>> GetSignListAsync(int page, int size, CancellationToken ct);
    Task<Page<SignMonthDto>> GetSignMonthListAsync(int page, int size, CancellationToken ct);

    // Recharge
    RechargeIndexResponse GetRechargeIndex();
    Task<UserRechargeResponse> RechargeAsync(UserRechargeRequest req, string defaultChannel, CancellationToken ct);
    Task<bool> TransferBrokerageToBalanceAsync(decimal price, CancellationToken ct);

    // Spread / Brokerage / Extract
    Task<CommissionSummaryDto> GetCommissionSummaryAsync(CancellationToken ct);
    Task<Page<RankUserDto>> GetBrokerageRankAsync(string type, int page, int size, CancellationToken ct);
    Task<Page<RankUserDto>> GetSpreadRankAsync(string type, int page, int size, CancellationToken ct);
    Task<RankNumberResponse> GetBrokerageRankNumberAsync(string type, CancellationToken ct);
    ExtractBankConfigResponse GetExtractBankConfig();
    Task ApplyExtractCashAsync(ExtractCashRequest req, CancellationToken ct);
    Task<Page<BrokerageRecordDto>> GetSpreadCommissionAsync(int type, int page, int size, CancellationToken ct);
    Task<SpreadCountResponse> GetSpreadCountAsync(int type, CancellationToken ct);
    Task<Page<SpreadOrderItemDto>> GetSpreadOrderAsync(int page, int size, CancellationToken ct);
    Task<Page<SpreadPeopleDto>> GetSpreadPeopleAsync(int grade, string? keyword, string? sortKey, bool isAsc, int page, int size, CancellationToken ct);
    List<SpreadBannerDto> GetSpreadBanners();
}

public sealed class MemberExtraService(AppDbContext db, IShopCurrentUser currentUser, IShopTenantResolver tenantResolver) : IMemberExtraService
{
    public List<SignConfigItemDto> GetSignConfig() =>
    [
        new(1, 10), new(2, 15), new(3, 20), new(4, 25), new(5, 30), new(6, 40), new(7, 50)
    ];

    public async Task<SignSummaryDto> GetSignSummaryAsync(CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var yesterday = today.AddDays(-1);

        var user = await db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.Id == actor.UserId)
            .Select(x => new { x.SignNum, x.Integral })
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "用户不存在");

        var sumSignDay = await db.Set<ShopUserSign>()
            .AsNoTracking()
            .CountAsync(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId, ct);

        var isDaySign = await db.Set<ShopUserSign>()
            .AsNoTracking()
            .AnyAsync(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.SignDate == today, ct);

        var isYesterdaySign = await db.Set<ShopUserSign>()
            .AsNoTracking()
            .AnyAsync(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.SignDate == yesterday, ct);

        return new SignSummaryDto(sumSignDay, isDaySign, isYesterdaySign, user.SignNum, user.Integral);
    }

    public Task<SignSummaryDto> GetSignUserInfoAsync(UserSignInfoRequest req, CancellationToken ct)
        => GetSignSummaryAsync(ct);

    public async Task<SignResultDto> DoSignAsync(CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var yesterday = today.AddDays(-1);
        var now = DateTimeOffset.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var alreadySigned = await db.Set<ShopUserSign>()
            .AnyAsync(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.SignDate == today, ct);
        if (alreadySigned) throw new AppException(400, "今日已签到");

        var user = await db.Set<ShopUser>()
            .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == actor.UserId, ct)
            ?? throw new AppException(404, "用户不存在");

        var signedYesterday = await db.Set<ShopUserSign>()
            .AnyAsync(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.SignDate == yesterday, ct);

        var newSignNum = signedYesterday ? user.SignNum + 1 : 1;
        var rewardIntegral = Math.Min(50, 10 + ((newSignNum - 1) % 7) * 5);
        var newBalance = user.Integral + rewardIntegral;
        var title = $"连续签到第 {newSignNum} 天";

        user.SignNum = newSignNum;
        user.Integral = newBalance;
        user.UpdatedAt = now;

        db.Set<ShopUserSign>().Add(new ShopUserSign
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            UserId = actor.UserId,
            Title = title,
            Number = rewardIntegral,
            Balance = newBalance,
            SignDate = today,
            CreatedAt = now,
            UpdatedAt = now
        });

        db.Set<ShopUserIntegralRecord>().Add(new ShopUserIntegralRecord
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            UserId = actor.UserId,
            LinkId = today.ToString("yyyy-MM-dd"),
            LinkType = "sign",
            Type = 1,
            Title = "签到奖励积分",
            Integral = rewardIntegral,
            Balance = newBalance,
            Mark = title,
            Status = 1,
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new SignResultDto(rewardIntegral, newSignNum, title);
    }

    public async Task<Page<SignRecordDto>> GetSignListAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        var query = db.Set<ShopUserSign>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.SignDate)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new SignRecordDto(x.Id, x.Title, x.Number, x.Balance, x.SignDate, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<SignRecordDto>(items, total, page, size);
    }

    public async Task<Page<SignMonthDto>> GetSignMonthListAsync(int page, int size, CancellationToken ct)
    {
        var pageData = await GetSignListAsync(page, size, ct);
        var grouped = pageData.Items
            .GroupBy(x => x.SignDate.ToString("yyyy-MM"))
            .Select(g => new SignMonthDto(g.Key, g.ToList()))
            .ToList();
        return new Page<SignMonthDto>(grouped, pageData.Total, page, size);
    }

    public RechargeIndexResponse GetRechargeIndex() => new(
        RechargeQuota:
        [
            new(Guid.Parse("20000000-0000-0000-0000-000000000001"), 50m, 5m),
            new(Guid.Parse("20000000-0000-0000-0000-000000000002"), 100m, 12m),
            new(Guid.Parse("20000000-0000-0000-0000-000000000003"), 200m, 30m),
            new(Guid.Parse("20000000-0000-0000-0000-000000000004"), 500m, 80m)
        ],
        RechargeAttention:
        [
            "充值后账户余额可用于商城消费",
            "充值金额不可提现，如有疑问请联系客服"
        ]);

    public async Task<UserRechargeResponse> RechargeAsync(UserRechargeRequest req, string defaultChannel, CancellationToken ct)
    {
        if (req.Price <= 0) throw new AppException(400, "充值金额必须大于 0");
        var actor = currentUser.Identity;
        var now = DateTimeOffset.UtcNow;

        var givePrice = req.Price >= 500m ? 80m : req.Price >= 200m ? 30m : req.Price >= 100m ? 12m : req.Price >= 50m ? 5m : 0m;
        var orderId = $"REC{now:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}";
        var totalAdd = req.Price + givePrice;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        db.Set<ShopUserRecharge>().Add(new ShopUserRecharge
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            UserId = actor.UserId,
            OrderId = orderId,
            Price = req.Price,
            GivePrice = givePrice,
            RechargeType = req.From ?? defaultChannel,
            Paid = true,
            PayTime = now,
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.Set<ShopUser>()
            .Where(x => x.TenantId == actor.TenantId && x.Id == actor.UserId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.NowMoney, x => x.NowMoney + totalAdd)
                .SetProperty(x => x.UpdatedAt, now), ct);

        var balance = await db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.Id == actor.UserId)
            .Select(x => x.NowMoney)
            .FirstAsync(ct);

        db.Set<ShopUserBill>().Add(new ShopUserBill
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            UserId = actor.UserId,
            LinkId = orderId,
            Pm = 1,
            Title = "余额充值",
            Category = "now_money",
            Type = "recharge",
            Number = totalAdd,
            Balance = balance,
            Mark = $"Mock充值 {req.Price} 元，赠送 {givePrice} 元",
            Status = 1,
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new UserRechargeResponse(orderId, req.Price, givePrice, true, "Mock充值成功");
    }

    public async Task<bool> TransferBrokerageToBalanceAsync(decimal price, CancellationToken ct)
    {
        if (price <= 0) throw new AppException(400, "转入金额必须大于 0");
        var actor = currentUser.Identity;
        var now = DateTimeOffset.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var updated = await db.Set<ShopUser>()
            .Where(x => x.TenantId == actor.TenantId && x.Id == actor.UserId && x.BrokeragePrice >= price)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.BrokeragePrice, x => x.BrokeragePrice - price)
                .SetProperty(x => x.NowMoney, x => x.NowMoney + price)
                .SetProperty(x => x.UpdatedAt, now), ct);
        if (updated == 0) throw new AppException(400, "可提现佣金不足");

        var user = await db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.Id == actor.UserId)
            .Select(x => new { x.NowMoney, x.BrokeragePrice })
            .FirstAsync(ct);

        db.Set<ShopUserBrokerageRecord>().Add(new ShopUserBrokerageRecord
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            UserId = actor.UserId,
            LinkId = Guid.NewGuid().ToString("N"),
            LinkType = "transfer",
            Type = 2,
            Title = "佣金转入余额",
            Price = price,
            Balance = user.BrokeragePrice,
            Mark = $"转入余额 {price} 元",
            Status = 1,
            CreatedAt = now,
            UpdatedAt = now
        });

        db.Set<ShopUserBill>().Add(new ShopUserBill
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            UserId = actor.UserId,
            LinkId = Guid.NewGuid().ToString("N"),
            Pm = 1,
            Title = "佣金转入余额",
            Category = "now_money",
            Type = "transfer_in",
            Number = price,
            Balance = user.NowMoney,
            Mark = $"佣金转入 {price} 元",
            Status = 1,
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<CommissionSummaryDto> GetCommissionSummaryAsync(CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var todayStart = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        var yesterdayStart = todayStart.AddDays(-1);

        var yesterdaySum = await db.Set<ShopUserBrokerageRecord>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.Type == 1 && x.CreatedAt >= yesterdayStart && x.CreatedAt < todayStart)
            .SumAsync(x => (decimal?)x.Price, ct) ?? 0m;

        var extractSum = await db.Set<ShopUserExtract>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.Status == 1)
            .SumAsync(x => (decimal?)x.ExtractPrice, ct) ?? 0m;

        var current = await db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.Id == actor.UserId)
            .Select(x => x.BrokeragePrice)
            .FirstOrDefaultAsync(ct);

        return new CommissionSummaryDto(yesterdaySum, extractSum, current);
    }

    public async Task<Page<RankUserDto>> GetBrokerageRankAsync(string type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var query = db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsLogoff && x.Status == 1);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.BrokeragePrice)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new RankUserDto(x.Id, x.Nickname, x.Avatar, x.SpreadCount, x.BrokeragePrice))
            .ToListAsync(ct);
        return new Page<RankUserDto>(items, total, page, size);
    }

    public async Task<Page<RankUserDto>> GetSpreadRankAsync(string type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var query = db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsLogoff && x.Status == 1);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.SpreadCount)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new RankUserDto(x.Id, x.Nickname, x.Avatar, x.SpreadCount, x.BrokeragePrice))
            .ToListAsync(ct);
        return new Page<RankUserDto>(items, total, page, size);
    }

    public async Task<RankNumberResponse> GetBrokerageRankNumberAsync(string type, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var myBrokerage = await db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.Id == actor.UserId)
            .Select(x => x.BrokeragePrice)
            .FirstOrDefaultAsync(ct);

        var ahead = await db.Set<ShopUser>()
            .AsNoTracking()
            .CountAsync(x => x.TenantId == actor.TenantId && !x.IsLogoff && x.BrokeragePrice > myBrokerage, ct);

        return new RankNumberResponse(ahead + 1);
    }

    public ExtractBankConfigResponse GetExtractBankConfig() => new(
        ExtractBank: ["工商银行", "建设银行", "招商银行", "农业银行", "中国银行"],
        MinPrice: 10m,
        BrokenCommission: 0m);

    public async Task ApplyExtractCashAsync(ExtractCashRequest req, CancellationToken ct)
    {
        if (req.Money < 10m) throw new AppException(400, "最低提现金额为 10 元");
        Validation.Text(req.ExtractType, 32, "extractType");

        var actor = currentUser.Identity;
        var now = DateTimeOffset.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var updated = await db.Set<ShopUser>()
            .Where(x => x.TenantId == actor.TenantId && x.Id == actor.UserId && x.BrokeragePrice >= req.Money)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.BrokeragePrice, x => x.BrokeragePrice - req.Money)
                .SetProperty(x => x.UpdatedAt, now), ct);
        if (updated == 0) throw new AppException(400, "可提现佣金不足");

        var balance = await db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.Id == actor.UserId)
            .Select(x => x.BrokeragePrice)
            .FirstAsync(ct);

        var extract = new ShopUserExtract
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            UserId = actor.UserId,
            RealName = req.Name ?? actor.IdentityNameOrAccount(),
            ExtractType = req.ExtractType,
            BankCode = req.Cardum ?? string.Empty,
            BankName = req.Bankname ?? string.Empty,
            AlipayCode = req.AlipayCode ?? string.Empty,
            Wechat = req.Wechat ?? string.Empty,
            ExtractPrice = req.Money,
            Balance = balance,
            Status = 0,
            Mark = $"申请提现 {req.Money} 元",
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Set<ShopUserExtract>().Add(extract);

        db.Set<ShopUserBrokerageRecord>().Add(new ShopUserBrokerageRecord
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            UserId = actor.UserId,
            LinkId = extract.Id.ToString(),
            LinkType = "extract",
            Type = 2,
            Title = "提现申请",
            Price = req.Money,
            Balance = balance,
            Mark = $"申请提现 {req.Money} 元",
            Status = 1,
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task<Page<BrokerageRecordDto>> GetSpreadCommissionAsync(int type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        var query = db.Set<ShopUserBrokerageRecord>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId);

        if (type is 1 or 2)
            query = query.Where(x => x.Type == type);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new BrokerageRecordDto(x.Id, x.Title, x.Type, x.Price, x.Balance, x.Mark, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<BrokerageRecordDto>(items, total, page, size);
    }

    public async Task<SpreadCountResponse> GetSpreadCountAsync(int type, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        if (type == 1)
        {
            var extract = await db.Set<ShopUserExtract>()
                .AsNoTracking()
                .Where(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.Status == 1)
                .SumAsync(x => (decimal?)x.ExtractPrice, ct) ?? 0m;
            return new SpreadCountResponse(extract);
        }

        var commission = await db.Set<ShopUserBrokerageRecord>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.Type == 1)
            .SumAsync(x => (decimal?)x.Price, ct) ?? 0m;
        return new SpreadCountResponse(commission);
    }

    public async Task<Page<SpreadOrderItemDto>> GetSpreadOrderAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        var query = db.Set<ShopUserBrokerageRecord>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.UserId == actor.UserId && x.LinkType == "order");

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new SpreadOrderItemDto(x.LinkId, actor.Nickname, string.Empty, x.Price, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<SpreadOrderItemDto>(items, total, page, size);
    }

    public async Task<Page<SpreadPeopleDto>> GetSpreadPeopleAsync(int grade, string? keyword, string? sortKey, bool isAsc, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;

        var firstLevelIds = await db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.SpreadUid == actor.UserId && !x.IsLogoff)
            .Select(x => x.Id)
            .ToListAsync(ct);

        var query = grade == 1
            ? db.Set<ShopUser>().AsNoTracking().Where(x => x.TenantId == actor.TenantId && x.SpreadUid.HasValue && firstLevelIds.Contains(x.SpreadUid.Value) && !x.IsLogoff)
            : db.Set<ShopUser>().AsNoTracking().Where(x => x.TenantId == actor.TenantId && x.SpreadUid == actor.UserId && !x.IsLogoff);

        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(x => x.Nickname.Contains(keyword) || x.Phone.Contains(keyword));

        var total = await query.LongCountAsync(ct);
        IOrderedQueryable<ShopUser> ordered = sortKey switch
        {
            "childCount" => isAsc ? query.OrderBy(x => x.SpreadCount) : query.OrderByDescending(x => x.SpreadCount),
            "orderCount" => isAsc ? query.OrderBy(x => x.PayCount) : query.OrderByDescending(x => x.PayCount),
            _ => isAsc ? query.OrderBy(x => x.CreatedAt) : query.OrderByDescending(x => x.CreatedAt)
        };

        var items = await ordered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new SpreadPeopleDto(x.Id, x.Nickname, x.Avatar, x.CreatedAt, x.SpreadCount, x.PayCount, 0m))
            .ToListAsync(ct);
        return new Page<SpreadPeopleDto>(items, total, page, size);
    }

    public List<SpreadBannerDto> GetSpreadBanners() =>
    [
        new(Guid.Parse("30000000-0000-0000-0000-000000000001"), "邀请好友赚佣金", "/assets/spread_banner1.png")
    ];
}

internal static class ShopUserIdentityExtensions
{
    public static string IdentityNameOrAccount(this ShopUserIdentity id)
        => !string.IsNullOrWhiteSpace(id.Nickname) ? id.Nickname : id.Account;
}
