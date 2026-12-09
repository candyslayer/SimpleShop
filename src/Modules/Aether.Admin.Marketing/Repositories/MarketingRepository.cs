using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Data.Context;
using Aether.Modules.Marketing.Dtos;
using Aether.Modules.Marketing.Entities;
using Aether.Modules.Product.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Marketing.Repositories;

public interface IMarketingRepository
{
    Task<Page<CouponDto>> GetCouponsPageAsync(Guid tenantId, Guid? userId, int type, Guid? productId, int page, int size, CancellationToken ct);
    Task<Page<CouponUserDto>> GetUserCouponsPageAsync(Guid tenantId, Guid userId, int? status, int page, int size, CancellationToken ct);
    Task<List<CouponUserDto>> GetAvailableOrderCouponsAsync(Guid tenantId, Guid userId, Guid[] cartIds, CancellationToken ct);
    Task ReceiveCouponsAsync(Guid tenantId, Guid userId, Guid[] couponIds, CancellationToken ct);
}

public sealed class MarketingRepository(AppDbContext db) : IMarketingRepository
{
    public async Task<Page<CouponDto>> GetCouponsPageAsync(Guid tenantId, Guid? userId, int type, Guid? productId, int page, int size, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var query = db.Set<StoreCoupon>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status && !x.IsDel && x.Type == 1
                        && x.ReceiveStartTime <= now && (x.ReceiveEndTime == null || x.ReceiveEndTime >= now));

        if (type > 0)
            query = query.Where(x => x.UseType == type);

        if (productId.HasValue && productId.Value != Guid.Empty)
        {
            var pidStr = productId.Value.ToString();
            query = query.Where(x => x.UseType == 1 || x.PrimaryKey.Contains(pidStr));
        }

        var total = await query.LongCountAsync(ct);
        var rows = await query
            .OrderByDescending(x => x.Sort)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        HashSet<Guid> receivedIds = [];
        if (userId.HasValue)
        {
            var couponIds = rows.Select(x => x.Id).ToArray();
            var owned = await db.Set<StoreCouponUser>()
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.UserId == userId.Value && couponIds.Contains(x.CouponId))
                .Select(x => x.CouponId)
                .ToListAsync(ct);
            receivedIds = owned.ToHashSet();
        }

        var items = rows.Select(x => new CouponDto(
            x.Id, x.Name, x.Money, x.MinPrice, x.UseType, x.IsLimited, x.LastTotal,
            x.UseStartTime, x.UseEndTime, x.Day, receivedIds.Contains(x.Id))).ToList();

        return new Page<CouponDto>(items, total, page, size);
    }

    public async Task<Page<CouponUserDto>> GetUserCouponsPageAsync(Guid tenantId, Guid userId, int? status, int page, int size, CancellationToken ct)
    {
        var query = db.Set<StoreCouponUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId);

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new CouponUserDto(x.Id, x.CouponId, x.Name, x.Money, x.MinPrice, x.Status, x.UseType, x.StartTime, x.EndTime))
            .ToListAsync(ct);
        return new Page<CouponUserDto>(items, total, page, size);
    }

    public async Task<List<CouponUserDto>> GetAvailableOrderCouponsAsync(Guid tenantId, Guid userId, Guid[] cartIds, CancellationToken ct)
    {
        var cartItems = await (from c in db.Set<StoreCart>().AsNoTracking()
                               join p in db.Set<StoreProduct>().AsNoTracking() on c.ProductId equals p.Id
                               where c.TenantId == tenantId && c.UserId == userId && cartIds.Contains(c.Id)
                               select new { c.ProductId, c.CartNum, p.Price, p.CategoryId })
            .ToListAsync(ct);

        var totalAmount = cartItems.Sum(x => x.Price * x.CartNum);
        var productIds = cartItems.Select(x => x.ProductId.ToString()).ToHashSet();
        var categoryIds = cartItems.Select(x => x.CategoryId.ToString()).ToHashSet();
        var now = DateTimeOffset.UtcNow;

        var coupons = await db.Set<StoreCouponUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Status == 0
                        && (x.StartTime == null || x.StartTime <= now)
                        && (x.EndTime == null || x.EndTime >= now)
                        && x.MinPrice <= totalAmount)
            .OrderByDescending(x => x.Money)
            .ToListAsync(ct);

        return coupons
            .Where(c => c.UseType == 1
                        || (c.UseType == 2 && c.PrimaryKey.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(productIds.Contains))
                        || (c.UseType == 3 && c.PrimaryKey.Split(',', StringSplitOptions.RemoveEmptyEntries).Any(categoryIds.Contains)))
            .Select(x => new CouponUserDto(x.Id, x.CouponId, x.Name, x.Money, x.MinPrice, x.Status, x.UseType, x.StartTime, x.EndTime))
            .ToList();
    }

    public async Task ReceiveCouponsAsync(Guid tenantId, Guid userId, Guid[] couponIds, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = DateTimeOffset.UtcNow;

        var coupons = await db.Set<StoreCoupon>()
            .Where(x => x.TenantId == tenantId && couponIds.Contains(x.Id) && x.Status && !x.IsDel)
            .ToListAsync(ct);

        if (coupons.Count == 0)
            throw new AppException(404, "优惠券不存在");

        var existingIds = await db.Set<StoreCouponUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && couponIds.Contains(x.CouponId))
            .Select(x => x.CouponId)
            .ToListAsync(ct);

        foreach (var coupon in coupons)
        {
            if (existingIds.Contains(coupon.Id))
                continue;

            if (coupon.IsLimited)
            {
                if (coupon.LastTotal <= 0)
                    throw new AppException(400, $"优惠券「{coupon.Name}」已被领完");

                var updated = await db.Set<StoreCoupon>()
                    .Where(x => x.Id == coupon.Id && x.LastTotal > 0)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.LastTotal, x => x.LastTotal - 1)
                        .SetProperty(x => x.UpdatedAt, now), ct);
                if (updated == 0)
                    throw new AppException(400, $"优惠券「{coupon.Name}」已被领完");
            }

            var start = coupon.IsFixedTime ? coupon.UseStartTime ?? now : now;
            var end = coupon.IsFixedTime ? coupon.UseEndTime : (coupon.Day > 0 ? now.AddDays(coupon.Day) : null);

            db.Set<StoreCouponUser>().Add(new StoreCouponUser
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                CouponId = coupon.Id,
                UserId = userId,
                Name = coupon.Name,
                Money = coupon.Money,
                MinPrice = coupon.MinPrice,
                Type = "get",
                Status = 0,
                StartTime = start,
                EndTime = end,
                UseType = coupon.UseType,
                PrimaryKey = coupon.PrimaryKey,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
