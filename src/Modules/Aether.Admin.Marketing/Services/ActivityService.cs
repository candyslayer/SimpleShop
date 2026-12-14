using System.Text.Json;
using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Marketing.Dtos;
using Aether.Modules.Marketing.Entities;
using Aether.Modules.Member.Auth;
using Aether.Modules.Member.Entities;
using Aether.Modules.Product.Services;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Marketing.Services;

public interface IActivityService
{
    // Front Seckill
    Task<SeckillIndexDto> GetSeckillIndexAsync(CancellationToken ct);
    Task<List<SeckillTimeSlotDto>> GetSeckillHeaderAsync(CancellationToken ct);
    Task<Page<SeckillItemDto>> GetSeckillListAsync(Guid timeId, int page, int size, CancellationToken ct);
    Task<SeckillDetailDto> GetSeckillDetailAsync(Guid id, CancellationToken ct);
    Task<Guid> BuySeckillAsync(Guid seckillId, int cartNum, string? productAttrUnique, CancellationToken ct);

    // Front Combination
    Task<CombinationIndexDto> GetCombinationIndexAsync(CancellationToken ct);
    Task<Page<CombinationItemDto>> GetCombinationListAsync(int page, int size, CancellationToken ct);
    Task<CombinationDetailDto> GetCombinationDetailAsync(Guid id, CancellationToken ct);
    Task<CombinationPinkDetailDto> GetCombinationPinkAsync(Guid pinkId, CancellationToken ct);
    Task RemovePinkAsync(CombinationRemoveRequest req, CancellationToken ct);
    Task<Guid> BuyCombinationAsync(Guid combinationId, Guid? pinkId, int cartNum, string? productAttrUnique, CancellationToken ct);

    // Front Bargain
    Task<BargainIndexDto> GetBargainIndexAsync(CancellationToken ct);
    Task<Page<BargainItemDto>> GetBargainListAsync(int page, int size, CancellationToken ct);
    Task<BargainDetailDto> GetBargainDetailAsync(Guid id, CancellationToken ct);
    Task<BargainUserDto?> GetBargainUserAsync(Guid bargainId, Guid? bargainUserId, CancellationToken ct);
    Task<BargainActionResultDto> StartBargainAsync(BargainActionRequest req, CancellationToken ct);
    Task<BargainActionResultDto> HelpBargainAsync(BargainActionRequest req, CancellationToken ct);
    Task<Page<BargainRecordDto>> GetBargainRecordAsync(int page, int size, CancellationToken ct);
    Task<Guid> BuyBargainAsync(Guid bargainId, Guid? bargainUserId, string? productAttrUnique, CancellationToken ct);

    // Admin
    Task<Page<SeckillTimeSlotDto>> AdminGetSeckillSlotsAsync(int page, int size, CancellationToken ct);
    Task<Guid> AdminSaveSeckillSlotAsync(AdminSeckillMangerSaveRequest req, CancellationToken ct);
    Task AdminDeleteSeckillSlotAsync(Guid id, CancellationToken ct);
    Task<Page<SeckillItemDto>> AdminGetSeckillListAsync(Guid? timeId, bool? status, int page, int size, CancellationToken ct);
    Task<Guid> AdminSaveSeckillAsync(AdminSeckillSaveRequest req, CancellationToken ct);
    Task AdminDeleteSeckillAsync(Guid id, CancellationToken ct);

    Task<Page<CombinationItemDto>> AdminGetCombinationListAsync(bool? isShow, int page, int size, CancellationToken ct);
    Task<Page<PinkRecordDto>> AdminGetPinkListAsync(int? status, int page, int size, CancellationToken ct);
    Task<Guid> AdminSaveCombinationAsync(AdminCombinationSaveRequest req, CancellationToken ct);
    Task AdminDeleteCombinationAsync(Guid id, CancellationToken ct);

    Task<Page<BargainItemDto>> AdminGetBargainListAsync(bool? status, int page, int size, CancellationToken ct);
    Task<Guid> AdminSaveBargainAsync(AdminBargainSaveRequest req, CancellationToken ct);
    Task AdminDeleteBargainAsync(Guid id, CancellationToken ct);
}

public sealed class ActivityService(
    AppDbContext db,
    IShopCurrentUser currentUser,
    IShopTenantResolver tenantResolver,
    IProductService productService) : IActivityService
{
    private static List<string> ParseImages(string? json, string fallback)
    {
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    var list = new List<string>();
                    foreach (var el in doc.RootElement.EnumerateArray())
                    {
                        var s = el.GetString();
                        if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                    }
                    if (list.Count > 0) return list;
                }
            }
            catch { }
        }
        return string.IsNullOrWhiteSpace(fallback) ? [] : [fallback];
    }

    private static int ComputeSlotStatus(int startHour, int endHour, int currentHour)
    {
        if (currentHour >= startHour && currentHour < endHour) return 1; // 抢购中
        if (currentHour < startHour) return 2; // 即将开始
        return 0; // 已结束
    }

    // --- Front Seckill ---

    public async Task<SeckillIndexDto> GetSeckillIndexAsync(CancellationToken ct)
    {
        var slots = await GetSeckillHeaderAsync(ct);
        var current = slots.FirstOrDefault(s => s.Status == 1) ?? slots.FirstOrDefault();
        if (current is null) return new SeckillIndexDto(null, []);
        var page = await GetSeckillListAsync(current.Id, 1, 10, ct);
        return new SeckillIndexDto(current, page.Items);
    }

    public async Task<List<SeckillTimeSlotDto>> GetSeckillHeaderAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var hour = DateTimeOffset.Now.Hour;
        var rows = await db.Set<StoreSeckillManger>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status && !x.IsDel)
            .OrderBy(x => x.Sort).ThenBy(x => x.StartTime)
            .ToListAsync(ct);

        return rows.Select(x => new SeckillTimeSlotDto(
            x.Id, x.Name, x.StartTime, x.EndTime, x.Img,
            ComputeSlotStatus(x.StartTime, x.EndTime, hour),
            $"{x.StartTime:D2}:00 - {x.EndTime:D2}:00")).ToList();
    }

    public async Task<Page<SeckillItemDto>> GetSeckillListAsync(Guid timeId, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var now = DateTimeOffset.UtcNow;
        var q = db.Set<StoreSeckill>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.TimeId == timeId && x.Status && !x.IsDel && x.StopTime >= now);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new SeckillItemDto(
                x.Id, x.ProductId, x.TimeId, x.Title, x.Info, x.Image,
                x.Price, x.OtPrice, x.Stock, x.Sales, x.Quota, x.Num,
                x.StartTime, x.StopTime, x.Status))
            .ToListAsync(ct);
        return new Page<SeckillItemDto>(items, total, page, size);
    }

    public async Task<SeckillDetailDto> GetSeckillDetailAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var item = await db.Set<StoreSeckill>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id && !x.IsDel, ct)
            ?? throw new AppException(404, "秒杀商品不存在");
        var dto = new SeckillItemDto(
            item.Id, item.ProductId, item.TimeId, item.Title, item.Info, item.Image,
            item.Price, item.OtPrice, item.Stock, item.Sales, item.Quota, item.Num,
            item.StartTime, item.StopTime, item.Status);
        return new SeckillDetailDto(dto, ParseImages(item.Images, item.Image), item.Description);
    }

    public async Task<Guid> BuySeckillAsync(Guid seckillId, int cartNum, string? productAttrUnique, CancellationToken ct)
    {
        if (cartNum < 1)
            throw new AppException(400, "商品数量必须大于 0");
        var tenantId = tenantResolver.ResolveTenantId();
        var now = DateTimeOffset.UtcNow;
        var seckill = await db.Set<StoreSeckill>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == seckillId
                                      && x.Status && !x.IsDel
                                      && x.StartTime <= now && x.StopTime >= now, ct)
            ?? throw new AppException(400, "秒杀活动不存在、未开始或已结束");
        if (seckill.Stock < cartNum)
            throw new AppException(400, "秒杀商品库存不足");
        if (seckill.Num > 0 && cartNum > seckill.Num)
            throw new AppException(400, $"单次限购 {seckill.Num} 件");
        if (seckill.Quota > 0 && cartNum > seckill.Quota)
            throw new AppException(400, $"每人限购 {seckill.Quota} 件");

        if (seckill.TimeId != Guid.Empty)
        {
            var slot = await db.Set<StoreSeckillManger>()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == seckill.TimeId && x.Status && !x.IsDel, ct)
                ?? throw new AppException(400, "秒杀时段未开启");
            var hour = DateTimeOffset.Now.Hour;
            if (hour < slot.StartTime || hour >= slot.EndTime)
                throw new AppException(400, $"当前不在秒杀时段 ({slot.StartTime:D2}:00 - {slot.EndTime:D2}:00) 内");
        }

        var cart = await productService.SaveCartAsync(
            seckill.ProductId, cartNum, productAttrUnique, true, seckillId, ct);
        return cart.CartId;
    }

    // --- Front Combination ---

    public async Task<CombinationIndexDto> GetCombinationIndexAsync(CancellationToken ct)
    {
        var page = await GetCombinationListAsync(1, 10, ct);
        var tenantId = tenantResolver.ResolveTenantId();
        var totalPeople = await db.Set<StorePink>().AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.Status == 2, ct);
        return new CombinationIndexDto(page.Items, totalPeople);
    }

    public async Task<Page<CombinationItemDto>> GetCombinationListAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var now = DateTimeOffset.UtcNow;
        var q = db.Set<StoreCombination>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.IsShow && !x.IsDel && x.StopTime >= now);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new CombinationItemDto(
                x.Id, x.ProductId, x.Title, x.Info, x.Image,
                x.Price, x.OtPrice, x.Stock, x.Sales, x.People, x.EffectiveTime,
                x.StartTime, x.StopTime, x.IsHost, x.IsShow))
            .ToListAsync(ct);
        return new Page<CombinationItemDto>(items, total, page, size);
    }

    public async Task<Page<PinkRecordDto>> AdminGetPinkListAsync(int? status, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var q = db.Set<StorePink>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.KId == Guid.Empty);
        if (status.HasValue) q = q.Where(x => x.Status == status.Value);
        var total = await q.CountAsync(ct);
        var leaders = await q.OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);
        var items = new List<PinkRecordDto>(leaders.Count);
        foreach (var p in leaders)
        {
            var joined = await db.Set<StorePink>().AsNoTracking()
                .CountAsync(x => x.TenantId == tenantId && (x.Id == p.Id || x.KId == p.Id) && x.Status != 3, ct);
            items.Add(new PinkRecordDto(p.Id, p.Cid, p.Uid, p.Nickname, p.Avatar, p.People, Math.Max(0, p.People - joined), p.StopTime, p.Status));
        }
        return new Page<PinkRecordDto>(items, total, page, size);
    }

    public async Task<CombinationDetailDto> GetCombinationDetailAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var item = await db.Set<StoreCombination>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id && !x.IsDel, ct)
            ?? throw new AppException(404, "拼团商品不存在");
        var dto = new CombinationItemDto(
            item.Id, item.ProductId, item.Title, item.Info, item.Image,
            item.Price, item.OtPrice, item.Stock, item.Sales, item.People, item.EffectiveTime,
            item.StartTime, item.StopTime, item.IsHost, item.IsShow);

        var pinks = await db.Set<StorePink>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Cid == id && x.KId == Guid.Empty && x.Status == 1)
            .OrderByDescending(x => x.CreatedAt).Take(10)
            .ToListAsync(ct);

        var pinkDtos = new List<PinkRecordDto>();
        foreach (var p in pinks)
        {
            var joined = await db.Set<StorePink>().AsNoTracking()
                .CountAsync(x => x.TenantId == tenantId && (x.Id == p.Id || x.KId == p.Id) && x.Status != 3, ct);
            pinkDtos.Add(new PinkRecordDto(p.Id, p.Cid, p.Uid, p.Nickname, p.Avatar, p.People, Math.Max(0, p.People - joined), p.StopTime, p.Status));
        }

        return new CombinationDetailDto(dto, ParseImages(item.Images, item.Image), item.Description, pinkDtos);
    }

    public async Task<CombinationPinkDetailDto> GetCombinationPinkAsync(Guid pinkId, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var leader = await db.Set<StorePink>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == pinkId, ct)
            ?? throw new AppException(404, "拼团记录不存在");
        var comb = await db.Set<StoreCombination>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == leader.Cid, ct)
            ?? throw new AppException(404, "拼团商品不存在");

        var members = await db.Set<StorePink>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && (x.Id == leader.Id || x.KId == leader.Id) && x.Status != 3)
            .OrderBy(x => x.CreatedAt)
            .ToListAsync(ct);

        var lack = Math.Max(0, leader.People - members.Count);
        var leaderDto = new PinkRecordDto(leader.Id, leader.Cid, leader.Uid, leader.Nickname, leader.Avatar, leader.People, lack, leader.StopTime, leader.Status);
        var memberDtos = members.Select(m => new PinkRecordDto(m.Id, m.Cid, m.Uid, m.Nickname, m.Avatar, m.People, lack, m.StopTime, m.Status)).ToList();
        var combDto = new CombinationItemDto(
            comb.Id, comb.ProductId, comb.Title, comb.Info, comb.Image,
            comb.Price, comb.OtPrice, comb.Stock, comb.Sales, comb.People, comb.EffectiveTime,
            comb.StartTime, comb.StopTime, comb.IsHost, comb.IsShow);
        return new CombinationPinkDetailDto(combDto, leaderDto, memberDtos);
    }

    public async Task RemovePinkAsync(CombinationRemoveRequest req, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var affected = await db.Set<StorePink>()
            .Where(x => x.TenantId == actor.TenantId && x.Id == req.PinkId && x.Uid == actor.UserId && x.Status == 1)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, 3), ct);
        if (affected == 0) throw new AppException(404, "拼团记录不存在或不可取消");
    }

    public async Task<Guid> BuyCombinationAsync(Guid combinationId, Guid? pinkId, int cartNum, string? productAttrUnique, CancellationToken ct)
    {
        if (cartNum < 1) throw new AppException(400, "商品数量必须大于 0");
        var actor = currentUser.Identity;
        var now = DateTimeOffset.UtcNow;
        var comb = await db.Set<StoreCombination>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == combinationId
                                      && x.IsShow && !x.IsDel && x.StartTime <= now && x.StopTime >= now, ct)
            ?? throw new AppException(400, "拼团活动不存在、未开始或已结束");
        if (comb.Stock < cartNum)
            throw new AppException(400, "拼团商品库存不足");

        var cartType = $"combination:{comb.Id}";
        if (pinkId.HasValue && pinkId.Value != Guid.Empty)
        {
            var leader = await db.Set<StorePink>()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == pinkId.Value
                                          && x.Cid == comb.Id && x.KId == Guid.Empty && x.Status == 1, ct)
                ?? throw new AppException(400, "该拼团不存在或已结束");
            if (leader.StopTime < now)
                throw new AppException(400, "该拼团已过期");
            var alreadyIn = await db.Set<StorePink>().AsNoTracking()
                .AnyAsync(x => x.TenantId == actor.TenantId && (x.Id == leader.Id || x.KId == leader.Id) && x.Uid == actor.UserId && x.Status != 3, ct);
            if (alreadyIn)
                throw new AppException(400, "您已参与该拼团");
            var joined = await db.Set<StorePink>().AsNoTracking()
                .CountAsync(x => x.TenantId == actor.TenantId && (x.Id == leader.Id || x.KId == leader.Id) && x.Status != 3, ct);
            if (joined >= leader.People)
                throw new AppException(400, "该拼团已满员");
            cartType = $"combination:{comb.Id}:{leader.Id}";
        }

        var cart = await productService.SaveCartAsync(comb.ProductId, cartNum, productAttrUnique, true, null, ct, cartType);
        return cart.CartId;
    }

    // --- Front Bargain ---

    public async Task<BargainIndexDto> GetBargainIndexAsync(CancellationToken ct)
    {
        var page = await GetBargainListAsync(1, 10, ct);
        var tenantId = tenantResolver.ResolveTenantId();
        var totalUsers = await db.Set<StoreBargainUser>().AsNoTracking()
            .CountAsync(x => x.TenantId == tenantId && x.Status == 3, ct);
        return new BargainIndexDto(page.Items, totalUsers);
    }

    public async Task<Page<BargainItemDto>> GetBargainListAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var now = DateTimeOffset.UtcNow;
        var q = db.Set<StoreBargain>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status && !x.IsDel && x.StopTime >= now);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new BargainItemDto(
                x.Id, x.ProductId, x.Title, x.Info, x.Image,
                x.Price, x.MinPrice, x.BargainNum, x.Stock, x.Sales,
                x.StartTime, x.StopTime, x.Status))
            .ToListAsync(ct);
        return new Page<BargainItemDto>(items, total, page, size);
    }

    public async Task<BargainDetailDto> GetBargainDetailAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var item = await db.Set<StoreBargain>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id && !x.IsDel, ct)
            ?? throw new AppException(404, "砍价商品不存在");
        var dto = new BargainItemDto(
            item.Id, item.ProductId, item.Title, item.Info, item.Image,
            item.Price, item.MinPrice, item.BargainNum, item.Stock, item.Sales,
            item.StartTime, item.StopTime, item.Status);
        BargainUserDto? userBargain = currentUser.IsAuthenticated
            ? await GetBargainUserAsync(id, null, ct)
            : null;
        return new BargainDetailDto(dto, ParseImages(item.Images, item.Image), item.Rule, item.Description, userBargain);
    }

    public async Task<BargainUserDto?> GetBargainUserAsync(Guid bargainId, Guid? bargainUserId, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        StoreBargainUser? bu = null;
        if (bargainUserId.HasValue && bargainUserId.Value != Guid.Empty)
        {
            bu = await db.Set<StoreBargainUser>().AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == bargainUserId.Value, ct);
        }
        else if (currentUser.IsAuthenticated)
        {
            var uid = currentUser.Identity.UserId;
            bu = await db.Set<StoreBargainUser>().AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.BargainId == bargainId && x.Uid == uid)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(ct);
        }
        if (bu is null) return null;

        var helps = await db.Set<StoreBargainUserHelp>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.BargainUserId == bu.Id)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new BargainHelpDto(x.Id, x.Uid, x.Nickname, x.Avatar, x.Price, x.CreatedAt))
            .ToListAsync(ct);

        var remain = Math.Max(bu.BargainPriceMin, bu.BargainPrice - bu.Price);
        return new BargainUserDto(bu.Id, bu.BargainId, bu.Uid, bu.BargainPrice, bu.BargainPriceMin, bu.Price, remain, bu.Status, helps);
    }

    public async Task<BargainActionResultDto> StartBargainAsync(BargainActionRequest req, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var now = DateTimeOffset.UtcNow;
        var bargain = await db.Set<StoreBargain>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == req.BargainId
                                      && x.Status && !x.IsDel && x.StartTime <= now && x.StopTime >= now, ct)
            ?? throw new AppException(404, "砍价活动不存在或已结束");
        if (bargain.Stock < 1) throw new AppException(400, "砍价商品库存不足");

        var existing = await db.Set<StoreBargainUser>()
            .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.BargainId == req.BargainId && x.Uid == actor.UserId && x.Status == 1, ct);
        if (existing is not null)
        {
            var rem = Math.Max(existing.BargainPriceMin, existing.BargainPrice - existing.Price);
            return new BargainActionResultDto(existing.Id, 0, rem, existing.Status);
        }

        var bu = new StoreBargainUser
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            BargainId = bargain.Id,
            Uid = actor.UserId,
            BargainPrice = bargain.Price,
            BargainPriceMin = bargain.MinPrice,
            Price = 0,
            Status = 1
        };
        db.Set<StoreBargainUser>().Add(bu);
        await db.SaveChangesAsync(ct);
        return new BargainActionResultDto(bu.Id, 0, bargain.Price, bu.Status);
    }

    public async Task<BargainActionResultDto> HelpBargainAsync(BargainActionRequest req, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        if (!req.BargainUserId.HasValue || req.BargainUserId.Value == Guid.Empty)
            throw new AppException(400, "缺少发起砍价记录ID");

        var bu = await db.Set<StoreBargainUser>()
            .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == req.BargainUserId.Value, ct)
            ?? throw new AppException(404, "砍价记录不存在");
        if (bu.Status != 1) throw new AppException(400, "该砍价已结束");

        var alreadyHelped = await db.Set<StoreBargainUserHelp>()
            .AnyAsync(x => x.TenantId == actor.TenantId && x.BargainUserId == bu.Id && x.Uid == actor.UserId, ct);
        if (alreadyHelped) throw new AppException(400, "您已经帮砍过了");

        var now = DateTimeOffset.UtcNow;
        var bargain = await db.Set<StoreBargain>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == bu.BargainId && x.Status && !x.IsDel && x.StopTime >= now, ct)
            ?? throw new AppException(404, "砍价活动不存在或已结束");

        var maxCutTotal = Math.Max(0, bu.BargainPrice - bu.BargainPriceMin);
        var remainingCut = Math.Max(0, maxCutTotal - bu.Price);
        if (remainingCut <= 0)
        {
            bu.Status = 3;
            await db.SaveChangesAsync(ct);
            return new BargainActionResultDto(bu.Id, 0, bu.BargainPriceMin, bu.Status);
        }

        var minStep = Math.Max(0.01m, bargain.BargainMinPrice);
        var maxStep = Math.Max(minStep, bargain.BargainMaxPrice);
        var cut = Math.Round((decimal)Random.Shared.NextDouble() * (maxStep - minStep) + minStep, 2);
        if (cut > remainingCut) cut = remainingCut;

        bu.Price += cut;
        if (bu.Price >= maxCutTotal) bu.Status = 3;

        var helper = await db.Set<ShopUser>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == actor.UserId, ct);
        db.Set<StoreBargainUserHelp>().Add(new StoreBargainUserHelp
        {
            Id = Guid.NewGuid(),
            TenantId = actor.TenantId,
            BargainId = bu.BargainId,
            BargainUserId = bu.Id,
            Uid = actor.UserId,
            Nickname = helper?.Nickname ?? "好友助力",
            Avatar = helper?.Avatar ?? "",
            Price = cut
        });
        await db.SaveChangesAsync(ct);

        var remainPrice = Math.Max(bu.BargainPriceMin, bu.BargainPrice - bu.Price);
        return new BargainActionResultDto(bu.Id, cut, remainPrice, bu.Status);
    }

    public async Task<Guid> BuyBargainAsync(Guid bargainId, Guid? bargainUserId, string? productAttrUnique, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var now = DateTimeOffset.UtcNow;
        var bargain = await db.Set<StoreBargain>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == bargainId
                                      && x.Status && !x.IsDel && x.StartTime <= now && x.StopTime >= now, ct)
            ?? throw new AppException(400, "砍价活动不存在或已结束");
        if (bargain.Stock < 1) throw new AppException(400, "砍价商品库存不足");

        StoreBargainUser? bu = null;
        if (bargainUserId.HasValue && bargainUserId.Value != Guid.Empty)
        {
            bu = await db.Set<StoreBargainUser>().AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == actor.TenantId && x.Id == bargainUserId.Value && x.BargainId == bargainId, ct);
        }
        else
        {
            bu = await db.Set<StoreBargainUser>().AsNoTracking()
                .Where(x => x.TenantId == actor.TenantId && x.BargainId == bargainId && x.Uid == actor.UserId && x.Status != 2)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(ct);
        }
        if (bu is null || bu.Uid != actor.UserId || bu.Status == 2)
            throw new AppException(400, "请先发起砍价");

        var cart = await productService.SaveCartAsync(
            bargain.ProductId, 1, productAttrUnique, true, null, ct, $"bargain:{bargain.Id}:{bu.Id}");
        return cart.CartId;
    }

    public async Task<Page<BargainRecordDto>> GetBargainRecordAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        var q = db.Set<StoreBargainUser>().AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId && x.Uid == actor.UserId);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var bIds = rows.Select(r => r.BargainId).Distinct().ToArray();
        var map = await db.Set<StoreBargain>().AsNoTracking()
            .Where(b => b.TenantId == actor.TenantId && bIds.Contains(b.Id))
            .ToDictionaryAsync(b => b.Id, ct);

        var items = rows.Select(r =>
        {
            map.TryGetValue(r.BargainId, out var b);
            return new BargainRecordDto(
                r.Id, r.BargainId, b?.Title ?? "", b?.Image ?? "",
                r.BargainPrice, r.BargainPriceMin, r.Price, r.Status, r.CreatedAt);
        }).ToList();
        return new Page<BargainRecordDto>(items, total, page, size);
    }

    // --- Admin ---

    public async Task<Page<SeckillTimeSlotDto>> AdminGetSeckillSlotsAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var q = db.Set<StoreSeckillManger>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDel);
        var total = await q.CountAsync(ct);
        var rows = await q.OrderBy(x => x.Sort).ThenBy(x => x.StartTime).Skip((page - 1) * size).Take(size).ToListAsync(ct);
        var items = rows.Select(x => new SeckillTimeSlotDto(
            x.Id, x.Name, x.StartTime, x.EndTime, x.Img, x.Status ? 1 : 0, $"{x.StartTime:D2}:00 - {x.EndTime:D2}:00")).ToList();
        return new Page<SeckillTimeSlotDto>(items, total, page, size);
    }

    public async Task<Guid> AdminSaveSeckillSlotAsync(AdminSeckillMangerSaveRequest req, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            var e = await db.Set<StoreSeckillManger>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "秒杀时段不存在");
            e.Name = req.Name;
            e.StartTime = req.StartTime;
            e.EndTime = req.EndTime;
            e.Img = req.Img ?? "";
            e.SilderImgs = req.SilderImgs ?? "";
            e.Sort = req.Sort;
            e.Status = req.Status;
            await db.SaveChangesAsync(ct);
            return e.Id;
        }
        var created = new StoreSeckillManger
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = req.Name,
            StartTime = req.StartTime,
            EndTime = req.EndTime,
            Img = req.Img ?? "",
            SilderImgs = req.SilderImgs ?? "",
            Sort = req.Sort,
            Status = req.Status
        };
        db.Set<StoreSeckillManger>().Add(created);
        await db.SaveChangesAsync(ct);
        return created.Id;
    }

    public async Task AdminDeleteSeckillSlotAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        await db.Set<StoreSeckillManger>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true), ct);
    }

    public async Task<Page<SeckillItemDto>> AdminGetSeckillListAsync(Guid? timeId, bool? status, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var q = db.Set<StoreSeckill>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDel);
        if (timeId.HasValue) q = q.Where(x => x.TimeId == timeId.Value);
        if (status.HasValue) q = q.Where(x => x.Status == status.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new SeckillItemDto(
                x.Id, x.ProductId, x.TimeId, x.Title, x.Info, x.Image,
                x.Price, x.OtPrice, x.Stock, x.Sales, x.Quota, x.Num,
                x.StartTime, x.StopTime, x.Status))
            .ToListAsync(ct);
        return new Page<SeckillItemDto>(items, total, page, size);
    }

    public async Task<Guid> AdminSaveSeckillAsync(AdminSeckillSaveRequest req, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            var e = await db.Set<StoreSeckill>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "秒杀商品不存在");
            e.ProductId = req.ProductId;
            e.TimeId = req.TimeId;
            e.Title = req.Title;
            e.Info = req.Info ?? "";
            e.Image = req.Image;
            e.Images = req.Images ?? "[]";
            e.Price = req.Price;
            e.OtPrice = req.OtPrice;
            e.Cost = req.Cost;
            e.Stock = req.Stock;
            e.Quota = req.Quota;
            e.Num = req.Num;
            e.StartTime = req.StartTime;
            e.StopTime = req.StopTime;
            e.Status = req.Status;
            e.Sort = req.Sort;
            e.Description = req.Description ?? "";
            await db.SaveChangesAsync(ct);
            return e.Id;
        }
        var created = new StoreSeckill
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = req.ProductId,
            TimeId = req.TimeId,
            Title = req.Title,
            Info = req.Info ?? "",
            Image = req.Image,
            Images = req.Images ?? "[]",
            Price = req.Price,
            OtPrice = req.OtPrice,
            Cost = req.Cost,
            Stock = req.Stock,
            Quota = req.Quota,
            Num = req.Num,
            StartTime = req.StartTime,
            StopTime = req.StopTime,
            Status = req.Status,
            Sort = req.Sort,
            Description = req.Description ?? ""
        };
        db.Set<StoreSeckill>().Add(created);
        await db.SaveChangesAsync(ct);
        return created.Id;
    }

    public async Task AdminDeleteSeckillAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        await db.Set<StoreSeckill>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true), ct);
    }

    public async Task<Page<CombinationItemDto>> AdminGetCombinationListAsync(bool? isShow, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var q = db.Set<StoreCombination>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDel);
        if (isShow.HasValue) q = q.Where(x => x.IsShow == isShow.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new CombinationItemDto(
                x.Id, x.ProductId, x.Title, x.Info, x.Image,
                x.Price, x.OtPrice, x.Stock, x.Sales, x.People, x.EffectiveTime,
                x.StartTime, x.StopTime, x.IsHost, x.IsShow))
            .ToListAsync(ct);
        return new Page<CombinationItemDto>(items, total, page, size);
    }

    public async Task<Guid> AdminSaveCombinationAsync(AdminCombinationSaveRequest req, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            var e = await db.Set<StoreCombination>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "拼团商品不存在");
            e.ProductId = req.ProductId;
            e.Title = req.Title;
            e.Info = req.Info ?? "";
            e.Image = req.Image;
            e.Images = req.Images ?? "[]";
            e.Price = req.Price;
            e.OtPrice = req.OtPrice;
            e.Cost = req.Cost;
            e.Stock = req.Stock;
            e.People = req.People;
            e.EffectiveTime = req.EffectiveTime;
            e.StartTime = req.StartTime;
            e.StopTime = req.StopTime;
            e.IsHost = req.IsHost;
            e.IsShow = req.IsShow;
            e.Sort = req.Sort;
            e.Description = req.Description ?? "";
            await db.SaveChangesAsync(ct);
            return e.Id;
        }
        var created = new StoreCombination
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = req.ProductId,
            Title = req.Title,
            Info = req.Info ?? "",
            Image = req.Image,
            Images = req.Images ?? "[]",
            Price = req.Price,
            OtPrice = req.OtPrice,
            Cost = req.Cost,
            Stock = req.Stock,
            People = req.People,
            EffectiveTime = req.EffectiveTime,
            StartTime = req.StartTime,
            StopTime = req.StopTime,
            IsHost = req.IsHost,
            IsShow = req.IsShow,
            Sort = req.Sort,
            Description = req.Description ?? ""
        };
        db.Set<StoreCombination>().Add(created);
        await db.SaveChangesAsync(ct);
        return created.Id;
    }

    public async Task AdminDeleteCombinationAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        await db.Set<StoreCombination>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true), ct);
    }

    public async Task<Page<BargainItemDto>> AdminGetBargainListAsync(bool? status, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var q = db.Set<StoreBargain>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDel);
        if (status.HasValue) q = q.Where(x => x.Status == status.Value);
        var total = await q.CountAsync(ct);
        var items = await q.OrderBy(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new BargainItemDto(
                x.Id, x.ProductId, x.Title, x.Info, x.Image,
                x.Price, x.MinPrice, x.BargainNum, x.Stock, x.Sales,
                x.StartTime, x.StopTime, x.Status))
            .ToListAsync(ct);
        return new Page<BargainItemDto>(items, total, page, size);
    }

    public async Task<Guid> AdminSaveBargainAsync(AdminBargainSaveRequest req, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            var e = await db.Set<StoreBargain>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "砍价商品不存在");
            e.ProductId = req.ProductId;
            e.Title = req.Title;
            e.Info = req.Info ?? "";
            e.Image = req.Image;
            e.Images = req.Images ?? "[]";
            e.Price = req.Price;
            e.MinPrice = req.MinPrice;
            e.BargainMaxPrice = req.BargainMaxPrice;
            e.BargainMinPrice = req.BargainMinPrice;
            e.BargainNum = req.BargainNum;
            e.Stock = req.Stock;
            e.StartTime = req.StartTime;
            e.StopTime = req.StopTime;
            e.Status = req.Status;
            e.Sort = req.Sort;
            e.Rule = req.Rule ?? "";
            e.Description = req.Description ?? "";
            await db.SaveChangesAsync(ct);
            return e.Id;
        }
        var created = new StoreBargain
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            ProductId = req.ProductId,
            Title = req.Title,
            Info = req.Info ?? "",
            Image = req.Image,
            Images = req.Images ?? "[]",
            Price = req.Price,
            MinPrice = req.MinPrice,
            BargainMaxPrice = req.BargainMaxPrice,
            BargainMinPrice = req.BargainMinPrice,
            BargainNum = req.BargainNum,
            Stock = req.Stock,
            StartTime = req.StartTime,
            StopTime = req.StopTime,
            Status = req.Status,
            Sort = req.Sort,
            Rule = req.Rule ?? "",
            Description = req.Description ?? ""
        };
        db.Set<StoreBargain>().Add(created);
        await db.SaveChangesAsync(ct);
        return created.Id;
    }

    public async Task AdminDeleteBargainAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        await db.Set<StoreBargain>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true), ct);
    }
}
