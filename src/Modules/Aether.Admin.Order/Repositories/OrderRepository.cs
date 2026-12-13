using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Data.Context;
using Aether.Modules.Marketing.Entities;
using Aether.Modules.Member.Entities;
using Aether.Modules.Order.Dtos;
using Aether.Modules.Order.Entities;
using Aether.Modules.Product.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Order.Repositories;

public interface IOrderRepository
{
    Task<List<OrderConfirmItemDto>> LoadCartItemsForOrderAsync(Guid tenantId, Guid userId, Guid[] cartIds, CancellationToken ct);
    Task<ShopUser?> GetUserAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<ShopUserAddress?> GetAddressAsync(Guid tenantId, Guid userId, Guid? addressId, CancellationToken ct);
    Task<StoreCouponUser?> GetUsableCouponAsync(Guid tenantId, Guid userId, Guid couponUserId, CancellationToken ct);
    Task<OrderCreateResponse> CreateOrderAsync(
        Guid tenantId, Guid userId, Guid[] cartIds, OrderCreateRequest req,
        List<OrderConfirmItemDto> items, ShopUserAddress? addr, decimal proTotal, decimal freight,
        decimal couponFee, decimal deductionFee, decimal payPrice, int usedIntegral, CancellationToken ct);
    Task<OrderPayResponse> PayOrderAsync(Guid tenantId, Guid userId, OrderPayRequest req, CancellationToken ct);
    Task<StoreOrder?> GetOrderForPayAsync(Guid tenantId, Guid userId, string orderIdOrNo, CancellationToken ct);
    Task<(Guid TenantId, string PayType)?> GetOrderPayContextByNoAsync(string orderNo, CancellationToken ct);
    Task ConfirmWechatPaidAsync(string orderNo, string channel, string transactionId, int totalFeeFen, CancellationToken ct);
    Task<OrderDataResponse> GetOrderDataAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<Page<OrderListItemDto>> GetOrderListAsync(Guid tenantId, Guid userId, int type, int page, int size, CancellationToken ct);
    Task<OrderDetailDto?> GetOrderDetailAsync(Guid tenantId, Guid userId, string orderIdOrNo, CancellationToken ct);
    Task<OrderExpressDto> GetOrderExpressAsync(Guid tenantId, Guid userId, string orderIdOrNo, CancellationToken ct);
    Task CancelOrderAsync(Guid tenantId, Guid userId, Guid orderId, CancellationToken ct);
    Task DeleteOrderAsync(Guid tenantId, Guid userId, Guid orderId, CancellationToken ct);
    Task TakeOrderAsync(Guid tenantId, Guid userId, Guid orderId, CancellationToken ct);
    Task CommentOrderAsync(Guid tenantId, Guid userId, OrderCommentRequest req, CancellationToken ct);
    Task<OrderProductReplyInfoDto> GetOrderProductForReplyAsync(Guid tenantId, Guid userId, GetOrderProductRequest req, CancellationToken ct);
    Task<OrderAgainResponse> OrderAgainAsync(Guid tenantId, Guid userId, string orderNoOrId, CancellationToken ct);
    Task ApplyRefundAsync(Guid tenantId, Guid userId, OrderRefundRequest req, CancellationToken ct);
    Task<OrderRefundVerifyResponse> VerifyRefundAsync(Guid tenantId, Guid userId, string orderNoOrId, CancellationToken ct);
}

public sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    public async Task<List<OrderConfirmItemDto>> LoadCartItemsForOrderAsync(Guid tenantId, Guid userId, Guid[] cartIds, CancellationToken ct)
    {
        var rows = await (from c in db.Set<StoreCart>().AsNoTracking()
                          join p in db.Set<StoreProduct>().AsNoTracking() on c.ProductId equals p.Id
                          where c.TenantId == tenantId && c.UserId == userId && cartIds.Contains(c.Id) && c.Status && p.IsShow && !p.IsDel
                          select new { Cart = c, Product = p })
            .ToListAsync(ct);

        if (rows.Count == 0) throw new AppException(400, "未找到有效的购物车商品");

        var pids = rows.Select(x => x.Product.Id).Distinct().ToArray();
        var skus = await db.Set<StoreProductAttrValue>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && pids.Contains(x.ProductId) && !x.IsDel)
            .ToListAsync(ct);

        var seckillIds = rows
            .Where(x => x.Cart.Type.StartsWith("seckill:", StringComparison.Ordinal))
            .Select(x => Guid.TryParse(x.Cart.Type["seckill:".Length..], out var id) ? id : Guid.Empty)
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToArray();
        var seckills = seckillIds.Length > 0
            ? await db.Set<StoreSeckill>().AsNoTracking()
                .Where(x => x.TenantId == tenantId && seckillIds.Contains(x.Id) && x.Status && !x.IsDel)
                .ToListAsync(ct)
            : [];

        var combIds = rows
            .Where(x => x.Cart.Type.StartsWith("combination:", StringComparison.Ordinal))
            .Select(x =>
            {
                var parts = x.Cart.Type["combination:".Length..].Split(':', StringSplitOptions.RemoveEmptyEntries);
                return parts.Length > 0 && Guid.TryParse(parts[0], out var id) ? id : Guid.Empty;
            })
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToArray();
        var combinations = combIds.Length > 0
            ? await db.Set<StoreCombination>().AsNoTracking()
                .Where(x => x.TenantId == tenantId && combIds.Contains(x.Id) && x.IsShow && !x.IsDel)
                .ToListAsync(ct)
            : [];

        var bargainIds = rows
            .Where(x => x.Cart.Type.StartsWith("bargain:", StringComparison.Ordinal))
            .Select(x =>
            {
                var parts = x.Cart.Type["bargain:".Length..].Split(':', StringSplitOptions.RemoveEmptyEntries);
                return parts.Length > 0 && Guid.TryParse(parts[0], out var id) ? id : Guid.Empty;
            })
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToArray();
        var bargains = bargainIds.Length > 0
            ? await db.Set<StoreBargain>().AsNoTracking()
                .Where(x => x.TenantId == tenantId && bargainIds.Contains(x.Id) && x.Status && !x.IsDel)
                .ToListAsync(ct)
            : [];
        var bargainUsers = bargainIds.Length > 0
            ? await db.Set<StoreBargainUser>().AsNoTracking()
                .Where(x => x.TenantId == tenantId && x.Uid == userId && bargainIds.Contains(x.BargainId) && x.Status != 2)
                .ToListAsync(ct)
            : [];

        var now = DateTimeOffset.UtcNow;
        return rows.Select(x =>
        {
            var sku = skus.FirstOrDefault(s => s.ProductId == x.Product.Id && s.Unique == x.Cart.ProductAttrUnique);
            string? actTitle = null;
            string? actImage = null;
            decimal? actPrice = null;
            int? actStock = null;

            if (x.Cart.Type.StartsWith("seckill:", StringComparison.Ordinal))
            {
                var seckill = Guid.TryParse(x.Cart.Type["seckill:".Length..], out var seckillId)
                    ? seckills.FirstOrDefault(s => s.Id == seckillId)
                    : null;
                if (seckill is null)
                    throw new AppException(400, "秒杀活动已失效或已下架");
                if (seckill.StartTime > now || seckill.StopTime < now)
                    throw new AppException(400, "秒杀活动未开始或已结束");
                if (seckill.Stock < x.Cart.CartNum)
                    throw new AppException(400, $"秒杀商品「{seckill.Title}」库存不足");
                actTitle = seckill.Title;
                actImage = seckill.Image;
                actPrice = seckill.Price;
                actStock = seckill.Stock;
            }
            else if (x.Cart.Type.StartsWith("combination:", StringComparison.Ordinal))
            {
                var parts = x.Cart.Type["combination:".Length..].Split(':', StringSplitOptions.RemoveEmptyEntries);
                var comb = parts.Length > 0 && Guid.TryParse(parts[0], out var cid)
                    ? combinations.FirstOrDefault(c => c.Id == cid)
                    : null;
                if (comb is null)
                    throw new AppException(400, "拼团活动已失效或已下架");
                if (comb.StartTime > now || comb.StopTime < now)
                    throw new AppException(400, "拼团活动未开始或已结束");
                if (comb.Stock < x.Cart.CartNum)
                    throw new AppException(400, $"拼团商品「{comb.Title}」库存不足");
                actTitle = comb.Title;
                actImage = comb.Image;
                actPrice = comb.Price;
                actStock = comb.Stock;
            }
            else if (x.Cart.Type.StartsWith("bargain:", StringComparison.Ordinal))
            {
                var parts = x.Cart.Type["bargain:".Length..].Split(':', StringSplitOptions.RemoveEmptyEntries);
                var bargain = parts.Length > 0 && Guid.TryParse(parts[0], out var bid)
                    ? bargains.FirstOrDefault(b => b.Id == bid)
                    : null;
                var bu = parts.Length > 1 && Guid.TryParse(parts[1], out var buid)
                    ? bargainUsers.FirstOrDefault(u => u.Id == buid)
                    : null;
                if (bargain is null || bu is null)
                    throw new AppException(400, "砍价活动已失效或未发起砍价");
                if (bargain.StartTime > now || bargain.StopTime < now)
                    throw new AppException(400, "砍价活动未开始或已结束");
                if (bargain.Stock < x.Cart.CartNum)
                    throw new AppException(400, $"砍价商品「{bargain.Title}」库存不足");
                actTitle = bargain.Title;
                actImage = bargain.Image;
                actPrice = Math.Max(bu.BargainPriceMin, bu.BargainPrice - bu.Price);
                actStock = bargain.Stock;
            }

            var stock = actStock ?? sku?.Stock ?? x.Product.Stock;
            if (stock < x.Cart.CartNum)
                throw new AppException(400, $"商品「{x.Product.StoreName}」库存不足");

            return new OrderConfirmItemDto(
                x.Cart.Id,
                x.Product.Id,
                actTitle ?? x.Product.StoreName,
                !string.IsNullOrEmpty(actImage) ? actImage : (sku is not null && !string.IsNullOrEmpty(sku.Image) ? sku.Image : x.Product.Image),
                sku?.Suk ?? "默认规格",
                x.Cart.ProductAttrUnique,
                actPrice ?? sku?.Price ?? x.Product.Price,
                x.Product.VipPrice,
                x.Product.Postage,
                x.Product.IsPostage,
                x.Product.GiveIntegral,
                x.Cart.CartNum);
        }).ToList();
    }

    public Task<ShopUser?> GetUserAsync(Guid tenantId, Guid userId, CancellationToken ct) =>
        db.Set<ShopUser>().AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == userId, ct);

    public Task<ShopUserAddress?> GetAddressAsync(Guid tenantId, Guid userId, Guid? addressId, CancellationToken ct)
    {
        var query = db.Set<ShopUserAddress>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && !x.IsDel);
        return addressId.HasValue && addressId.Value != Guid.Empty
            ? query.FirstOrDefaultAsync(x => x.Id == addressId.Value, ct)
            : query.OrderByDescending(x => x.IsDefault).FirstOrDefaultAsync(ct);
    }

    public Task<StoreCouponUser?> GetUsableCouponAsync(Guid tenantId, Guid userId, Guid couponUserId, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        return db.Set<StoreCouponUser>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.Id == couponUserId && x.Status == 0
                                      && (x.StartTime == null || x.StartTime <= now)
                                      && (x.EndTime == null || x.EndTime >= now), ct);
    }

    public async Task<OrderCreateResponse> CreateOrderAsync(
        Guid tenantId, Guid userId, Guid[] cartIds, OrderCreateRequest req,
        List<OrderConfirmItemDto> items, ShopUserAddress? addr, decimal proTotal, decimal freight,
        decimal couponFee, decimal deductionFee, decimal payPrice, int usedIntegral, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = DateTimeOffset.UtcNow;

        var orderNo = $"ORD{now:yyyyMMddHHmmss}{Random.Shared.Next(1000, 9999)}";
        var orderId = Guid.NewGuid();
        var cartsById = await db.Set<StoreCart>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && cartIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);
        var buyer = await db.Set<ShopUser>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == userId, ct);

        foreach (var item in items)
        {
            var prodUpdated = await db.Set<StoreProduct>()
                .Where(x => x.TenantId == tenantId && x.Id == item.ProductId && x.Stock >= item.PayNum)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Stock, x => x.Stock - item.PayNum)
                    .SetProperty(x => x.Sales, x => x.Sales + item.PayNum)
                    .SetProperty(x => x.UpdatedAt, now), ct);
            if (prodUpdated == 0)
                throw new AppException(400, $"商品「{item.ProductName}」库存不足");

            if (!string.IsNullOrEmpty(item.Unique))
            {
                await db.Set<StoreProductAttrValue>()
                    .Where(x => x.TenantId == tenantId && x.ProductId == item.ProductId && x.Unique == item.Unique && x.Stock >= item.PayNum)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.Stock, x => x.Stock - item.PayNum)
                        .SetProperty(x => x.Sales, x => x.Sales + item.PayNum), ct);
            }

            if (!cartsById.TryGetValue(item.CartId, out var cart)) continue;

            if (cart.Type.StartsWith("seckill:", StringComparison.Ordinal)
                && Guid.TryParse(cart.Type["seckill:".Length..], out var seckillId))
            {
                var seckillUpdated = await db.Set<StoreSeckill>()
                    .Where(x => x.TenantId == tenantId && x.Id == seckillId && x.ProductId == item.ProductId
                                && x.Status && !x.IsDel && x.Stock >= item.PayNum)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.Stock, x => x.Stock - item.PayNum)
                        .SetProperty(x => x.Sales, x => x.Sales + item.PayNum)
                        .SetProperty(x => x.UpdatedAt, now), ct);
                if (seckillUpdated == 0)
                    throw new AppException(400, $"秒杀商品「{item.ProductName}」库存不足");
            }
            else if (cart.Type.StartsWith("combination:", StringComparison.Ordinal))
            {
                var parts = cart.Type["combination:".Length..].Split(':', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 0 && Guid.TryParse(parts[0], out var combId))
                {
                    var comb = await db.Set<StoreCombination>().AsNoTracking()
                        .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == combId && x.IsShow && !x.IsDel, ct)
                        ?? throw new AppException(400, "拼团活动不存在");
                    var combUpdated = await db.Set<StoreCombination>()
                        .Where(x => x.TenantId == tenantId && x.Id == combId && x.Stock >= item.PayNum)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(x => x.Stock, x => x.Stock - item.PayNum)
                            .SetProperty(x => x.Sales, x => x.Sales + item.PayNum)
                            .SetProperty(x => x.UpdatedAt, now), ct);
                    if (combUpdated == 0)
                        throw new AppException(400, $"拼团商品「{item.ProductName}」库存不足");

                    var kId = parts.Length > 1 && Guid.TryParse(parts[1], out var parsedKId) ? parsedKId : Guid.Empty;
                    var pink = new StorePink
                    {
                        Id = Guid.NewGuid(),
                        TenantId = tenantId,
                        Cid = combId,
                        Uid = userId,
                        Nickname = buyer?.Nickname ?? "会员",
                        Avatar = buyer?.Avatar ?? string.Empty,
                        OrderId = orderNo,
                        TotalNum = item.PayNum,
                        TotalPrice = item.Price * item.PayNum,
                        People = comb.People,
                        KId = kId,
                        StartTime = now,
                        StopTime = now.AddHours(Math.Max(1, comb.EffectiveTime)),
                        Status = kId == Guid.Empty && comb.People <= 1 ? 2 : 1,
                        CreatedAt = now,
                        UpdatedAt = now
                    };
                    db.Set<StorePink>().Add(pink);
                    await db.SaveChangesAsync(ct);

                    if (kId != Guid.Empty)
                    {
                        var joinedCount = await db.Set<StorePink>()
                            .CountAsync(x => x.TenantId == tenantId && (x.Id == kId || x.KId == kId) && x.Status != 3, ct);
                        if (joinedCount >= comb.People)
                        {
                            await db.Set<StorePink>()
                                .Where(x => x.TenantId == tenantId && (x.Id == kId || x.KId == kId) && x.Status == 1)
                                .ExecuteUpdateAsync(s => s
                                    .SetProperty(x => x.Status, 2)
                                    .SetProperty(x => x.UpdatedAt, now), ct);
                        }
                    }
                }
            }
            else if (cart.Type.StartsWith("bargain:", StringComparison.Ordinal))
            {
                var parts = cart.Type["bargain:".Length..].Split(':', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length > 1 && Guid.TryParse(parts[0], out var bargainId) && Guid.TryParse(parts[1], out var bargainUserId))
                {
                    var bargainUpdated = await db.Set<StoreBargain>()
                        .Where(x => x.TenantId == tenantId && x.Id == bargainId && x.Status && !x.IsDel && x.Stock >= item.PayNum)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(x => x.Stock, x => x.Stock - item.PayNum)
                            .SetProperty(x => x.Sales, x => x.Sales + item.PayNum)
                            .SetProperty(x => x.UpdatedAt, now), ct);
                    if (bargainUpdated == 0)
                        throw new AppException(400, $"砍价商品「{item.ProductName}」库存不足");

                    await db.Set<StoreBargainUser>()
                        .Where(x => x.TenantId == tenantId && x.Id == bargainUserId && x.Uid == userId)
                        .ExecuteUpdateAsync(s => s
                            .SetProperty(x => x.Status, 3)
                            .SetProperty(x => x.UpdatedAt, now), ct);
                }
            }
        }

        if (req.CouponId.HasValue && req.CouponId.Value != Guid.Empty && couponFee > 0)
        {
            var couponUpdated = await db.Set<StoreCouponUser>()
                .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == req.CouponId.Value && x.Status == 0)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Status, 1)
                    .SetProperty(x => x.UseTime, now)
                    .SetProperty(x => x.UpdatedAt, now), ct);
            if (couponUpdated == 0)
                throw new AppException(400, "优惠券不可用");
        }

        if (usedIntegral > 0)
        {
            var intUpdated = await db.Set<ShopUser>()
                .Where(x => x.TenantId == tenantId && x.Id == userId && x.Integral >= usedIntegral)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Integral, x => x.Integral - usedIntegral)
                    .SetProperty(x => x.UpdatedAt, now), ct);
            if (intUpdated == 0)
                throw new AppException(400, "积分不足");
        }

        var fullAddr = addr is not null ? $"{addr.Province}{addr.City}{addr.District}{addr.Detail}" : string.Empty;

        var order = new StoreOrder
        {
            Id = orderId,
            TenantId = tenantId,
            OrderNo = orderNo,
            UserId = userId,
            RealName = req.RealName ?? addr?.RealName ?? string.Empty,
            UserPhone = req.Phone ?? addr?.Phone ?? string.Empty,
            UserAddress = fullAddr,
            FreightPrice = freight,
            TotalNum = items.Sum(x => x.PayNum),
            TotalPrice = proTotal + freight,
            TotalPostage = freight,
            PayPrice = payPrice,
            PayPostage = freight,
            DeductionPrice = deductionFee,
            CouponId = req.CouponId,
            CouponPrice = couponFee,
            Paid = false,
            PayType = req.PayType ?? "weixin",
            Status = 0,
            GainIntegral = items.Sum(x => x.GiveIntegral * x.PayNum),
            UseIntegral = usedIntegral,
            Mark = req.Mark ?? string.Empty,
            ShippingType = req.ShippingType,
            VerifyCode = req.ShippingType == 2 ? Random.Shared.Next(100000, 999999).ToString() : string.Empty,
            ProTotalPrice = proTotal,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Set<StoreOrder>().Add(order);

        foreach (var item in items)
        {
            db.Set<StoreOrderInfo>().Add(new StoreOrderInfo
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OrderId = orderId,
                OrderNo = orderNo,
                ProductId = item.ProductId,
                Unique = item.Unique,
                ProductName = item.ProductName,
                Image = item.Image,
                Sku = item.Sku,
                Price = item.Price,
                PayNum = item.PayNum,
                GiveIntegral = item.GiveIntegral,
                VipPrice = item.VipPrice,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        db.Set<StoreOrderStatus>().Add(new StoreOrderStatus
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OrderId = orderId,
            ChangeType = "cache_key_create_order",
            ChangeMessage = "订单生成",
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.Set<StoreCart>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && cartIds.Contains(x.Id))
            .ExecuteDeleteAsync(ct);

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new OrderCreateResponse(orderId, orderNo);
    }

    public async Task<OrderPayResponse> PayOrderAsync(Guid tenantId, Guid userId, OrderPayRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var now = DateTimeOffset.UtcNow;

        var order = await FindOrderAsync(tenantId, userId, req.Uni, ct)
            ?? throw new AppException(404, "订单不存在");

        if (order.Paid) throw new AppException(400, "订单已支付");
        if (order.Status < 0) throw new AppException(400, "订单已取消");

        if (string.Equals(req.Paytype, "yue", StringComparison.OrdinalIgnoreCase) && order.PayPrice > 0)
        {
            var paidOk = await db.Set<ShopUser>()
                .Where(x => x.TenantId == tenantId && x.Id == userId && x.NowMoney >= order.PayPrice)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.NowMoney, x => x.NowMoney - order.PayPrice)
                    .SetProperty(x => x.PayCount, x => x.PayCount + 1)
                    .SetProperty(x => x.UpdatedAt, now), ct);
            if (paidOk == 0)
                throw new AppException(400, "余额不足");

            var userBalance = await db.Set<ShopUser>()
                .AsNoTracking()
                .Where(x => x.Id == userId)
                .Select(x => x.NowMoney)
                .FirstAsync(ct);

            db.Set<ShopUserBill>().Add(new ShopUserBill
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                UserId = userId,
                LinkId = order.OrderNo,
                Pm = 0,
                Title = "购买商品",
                Category = "now_money",
                Type = "pay_product",
                Number = order.PayPrice,
                Balance = userBalance,
                Mark = $"余额支付 {order.PayPrice} 元",
                Status = 1,
                CreatedAt = now,
                UpdatedAt = now
            });
        }

        await db.Set<StoreOrder>()
            .Where(x => x.Id == order.Id && !x.Paid)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Paid, true)
                .SetProperty(x => x.PayTime, now)
                .SetProperty(x => x.PayType, req.Paytype)
                .SetProperty(x => x.UpdatedAt, now), ct);

        db.Set<StoreOrderStatus>().Add(new StoreOrderStatus
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OrderId = order.Id,
            ChangeType = "pay_success",
            ChangeMessage = $"用户付款成功 ({req.Paytype})",
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new OrderPayResponse(true, req.Paytype, order.OrderNo, "支付成功", Paid: true);
    }

    public Task<StoreOrder?> GetOrderForPayAsync(Guid tenantId, Guid userId, string orderIdOrNo, CancellationToken ct)
        => FindOrderAsync(tenantId, userId, orderIdOrNo, ct);

    public async Task<(Guid TenantId, string PayType)?> GetOrderPayContextByNoAsync(string orderNo, CancellationToken ct)
    {
        var info = await db.Set<StoreOrder>()
            .AsNoTracking()
            .Where(x => x.OrderNo == orderNo && !x.IsDel)
            .Select(x => new { x.TenantId, x.PayType })
            .FirstOrDefaultAsync(ct);
        return info is null ? null : (info.TenantId, info.PayType);
    }

    public async Task ConfirmWechatPaidAsync(string orderNo, string channel, string transactionId, int totalFeeFen, CancellationToken ct)
    {
        var order = await db.Set<StoreOrder>()
            .AsNoTracking()
            .Where(x => x.OrderNo == orderNo && !x.IsDel)
            .FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, "订单不存在");

        if (order.Paid)
            return;

        if (order.Status < 0)
            throw new AppException(400, "订单已取消");

        var expectedFeeFen = (int)Math.Round(order.PayPrice * 100m, MidpointRounding.AwayFromZero);
        if (totalFeeFen != expectedFeeFen)
            throw new AppException(400, $"支付金额不匹配: 回调 {totalFeeFen} 分, 订单 {expectedFeeFen} 分");

        var now = DateTimeOffset.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var updated = await db.Set<StoreOrder>()
            .Where(x => x.Id == order.Id && !x.Paid)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Paid, true)
                .SetProperty(x => x.PayTime, now)
                .SetProperty(x => x.PayType, channel)
                .SetProperty(x => x.UpdatedAt, now), ct);

        if (updated > 0)
        {
            await db.Set<ShopUser>()
                .Where(x => x.TenantId == order.TenantId && x.Id == order.UserId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.PayCount, x => x.PayCount + 1)
                    .SetProperty(x => x.UpdatedAt, now), ct);

            var msg = string.IsNullOrWhiteSpace(transactionId)
                ? $"用户付款成功 ({channel})"
                : $"用户付款成功 ({channel}, 交易号:{transactionId})";

            db.Set<StoreOrderStatus>().Add(new StoreOrderStatus
            {
                Id = Guid.NewGuid(),
                TenantId = order.TenantId,
                OrderId = order.Id,
                ChangeType = "pay_success",
                ChangeMessage = msg,
                CreatedAt = now,
                UpdatedAt = now
            });

            await db.SaveChangesAsync(ct);
        }

        await tx.CommitAsync(ct);
    }

    public async Task<OrderDataResponse> GetOrderDataAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        var q = db.Set<StoreOrder>().AsNoTracking().Where(x => x.TenantId == tenantId && x.UserId == userId && !x.IsDel);
        var unPaid = await q.CountAsync(x => !x.Paid && x.Status == 0, ct);
        var unShipped = await q.CountAsync(x => x.Paid && x.Status == 0 && x.RefundStatus == 0, ct);
        var received = await q.CountAsync(x => x.Paid && x.Status == 1 && x.RefundStatus == 0, ct);
        var evaluated = await q.CountAsync(x => x.Paid && x.Status == 2 && x.RefundStatus == 0, ct);
        var complete = await q.CountAsync(x => x.Paid && x.Status == 3 && x.RefundStatus == 0, ct);
        var refund = await q.CountAsync(x => x.RefundStatus > 0, ct);
        return new OrderDataResponse(unPaid, unShipped, received, evaluated, complete, refund);
    }

    public async Task<Page<OrderListItemDto>> GetOrderListAsync(Guid tenantId, Guid userId, int type, int page, int size, CancellationToken ct)
    {
        var query = db.Set<StoreOrder>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && !x.IsDel);

        query = type switch
        {
            0 => query.Where(x => !x.Paid && x.Status == 0),
            1 => query.Where(x => x.Paid && x.Status == 0 && x.RefundStatus == 0),
            2 => query.Where(x => x.Paid && x.Status == 1 && x.RefundStatus == 0),
            3 => query.Where(x => x.Paid && x.Status == 2 && x.RefundStatus == 0),
            4 => query.Where(x => x.Paid && x.Status == 3 && x.RefundStatus == 0),
            -3 => query.Where(x => x.RefundStatus > 0),
            _ => query
        };

        var total = await query.LongCountAsync(ct);
        var orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        var orderIds = orders.Select(x => x.Id).ToArray();
        var infos = await db.Set<StoreOrderInfo>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && orderIds.Contains(x.OrderId))
            .ToListAsync(ct);

        var items = orders.Select(o => new OrderListItemDto(
            o.Id,
            o.OrderNo,
            o.PayPrice,
            o.TotalNum,
            o.Paid,
            o.Status,
            o.RefundStatus,
            FormatStatusMsg(o),
            o.CreatedAt,
            infos.Where(i => i.OrderId == o.Id)
                .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Image, i.Sku, i.Unique, i.Price, i.PayNum, i.IsReply))
                .ToList())).ToList();

        return new Page<OrderListItemDto>(items, total, page, size);
    }

    public async Task<OrderDetailDto?> GetOrderDetailAsync(Guid tenantId, Guid userId, string orderIdOrNo, CancellationToken ct)
    {
        var o = await FindOrderAsync(tenantId, userId, orderIdOrNo, ct);
        if (o is null) return null;

        var infos = await db.Set<StoreOrderInfo>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.OrderId == o.Id)
            .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Image, i.Sku, i.Unique, i.Price, i.PayNum, i.IsReply))
            .ToListAsync(ct);

        return new OrderDetailDto(
            o.Id, o.OrderNo, o.RealName, o.UserPhone, o.UserAddress, o.FreightPrice, o.TotalNum,
            o.ProTotalPrice, o.PayPrice, o.CouponPrice, o.DeductionPrice, o.Paid, o.PayTime, o.PayType,
            o.Status, o.RefundStatus, o.DeliveryName, o.DeliveryId, o.Mark, o.CreatedAt, infos);
    }

    public async Task<OrderExpressDto> GetOrderExpressAsync(Guid tenantId, Guid userId, string orderIdOrNo, CancellationToken ct)
    {
        var o = await FindOrderAsync(tenantId, userId, orderIdOrNo, ct)
            ?? throw new AppException(404, "订单不存在");

        var traces = new List<ExpressTraceDto>
        {
            new(DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"), "【Mock物流】快件已揽收，正在发往目的地"),
            new(o.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"), "商家已发货")
        };
        return new OrderExpressDto(o.OrderNo, o.DeliveryName ?? "顺丰速运", o.DeliveryId ?? "SF1000000001", traces);
    }

    public async Task CancelOrderAsync(Guid tenantId, Guid userId, Guid orderId, CancellationToken ct)
    {
        var o = await db.Set<StoreOrder>()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.Id == orderId && !x.IsDel, ct)
            ?? throw new AppException(404, "订单不存在");

        if (o.Paid) throw new AppException(400, "已支付订单请申请退款");

        o.Status = -1;
        o.IsDel = true;
        o.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteOrderAsync(Guid tenantId, Guid userId, Guid orderId, CancellationToken ct)
    {
        var affected = await db.Set<StoreOrder>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == orderId && !x.IsDel && (x.Status == 3 || x.Status == -1 || !x.Paid))
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsDel, true)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(400, "订单不存在或当前状态不可删除");
    }

    public async Task TakeOrderAsync(Guid tenantId, Guid userId, Guid orderId, CancellationToken ct)
    {
        var affected = await db.Set<StoreOrder>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == orderId && x.Paid && x.Status == 1)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, 2)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(400, "订单不存在或非待收货状态");
    }

    public async Task CommentOrderAsync(Guid tenantId, Guid userId, OrderCommentRequest req, CancellationToken ct)
    {
        var order = await db.Set<StoreOrder>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.Id == req.Oid && x.Paid, ct)
            ?? throw new AppException(404, "订单不存在");

        var user = await db.Set<ShopUser>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == userId, ct);

        var orderInfo = await db.Set<StoreOrderInfo>()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.OrderId == order.Id && x.ProductId == req.ProductId, ct)
            ?? throw new AppException(404, "订单商品不存在");

        if (orderInfo.IsReply) throw new AppException(400, "该商品已评价");

        var now = DateTimeOffset.UtcNow;
        db.Set<StoreProductReply>().Add(new StoreProductReply
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            OrderId = order.Id,
            Unique = req.Unique ?? orderInfo.Unique,
            ProductId = req.ProductId,
            ProductScore = Math.Clamp(req.ProductScore, 1, 5),
            ServiceScore = Math.Clamp(req.ServiceScore, 1, 5),
            Comment = req.Comment,
            Pics = req.Pics ?? "[]",
            Nickname = user?.Nickname ?? "匿名用户",
            Avatar = user?.Avatar ?? string.Empty,
            Sku = orderInfo.Sku,
            CreatedAt = now,
            UpdatedAt = now
        });

        orderInfo.IsReply = true;
        orderInfo.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        var hasPending = await db.Set<StoreOrderInfo>()
            .AnyAsync(x => x.TenantId == tenantId && x.OrderId == order.Id && !x.IsReply, ct);
        if (!hasPending)
        {
            await db.Set<StoreOrder>()
                .Where(x => x.Id == order.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, 3).SetProperty(x => x.UpdatedAt, now), ct);
        }
    }

    public async Task<OrderProductReplyInfoDto> GetOrderProductForReplyAsync(Guid tenantId, Guid userId, GetOrderProductRequest req, CancellationToken ct)
    {
        var info = await (from i in db.Set<StoreOrderInfo>().AsNoTracking()
                          join o in db.Set<StoreOrder>().AsNoTracking() on i.OrderId equals o.Id
                          where o.TenantId == tenantId && o.UserId == userId && o.Id == req.OrderId
                                && (string.IsNullOrEmpty(req.Uni) || i.Unique == req.Uni)
                          select new OrderProductReplyInfoDto(o.Id, i.ProductId, i.ProductName, i.Image, i.Sku, i.Unique, i.Price, i.PayNum))
            .FirstOrDefaultAsync(ct);

        return info ?? throw new AppException(404, "订单商品不存在");
    }

    public async Task<OrderAgainResponse> OrderAgainAsync(Guid tenantId, Guid userId, string orderNoOrId, CancellationToken ct)
    {
        var o = await FindOrderAsync(tenantId, userId, orderNoOrId, ct)
            ?? throw new AppException(404, "订单不存在");

        var infos = await db.Set<StoreOrderInfo>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.OrderId == o.Id)
            .ToListAsync(ct);

        var now = DateTimeOffset.UtcNow;
        var cartIds = new List<Guid>();
        foreach (var item in infos)
        {
            var cart = new StoreCart
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                UserId = userId,
                Type = "product",
                ProductId = item.ProductId,
                ProductAttrUnique = item.Unique,
                CartNum = item.PayNum,
                IsNew = true,
                Status = true,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Set<StoreCart>().Add(cart);
            cartIds.Add(cart.Id);
        }
        await db.SaveChangesAsync(ct);
        return new OrderAgainResponse(string.Join(",", cartIds));
    }

    public async Task ApplyRefundAsync(Guid tenantId, Guid userId, OrderRefundRequest req, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        var affected = await db.Set<StoreOrder>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == req.Id && x.Paid && x.RefundStatus == 0)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.RefundStatus, 1)
                .SetProperty(x => x.RefundReasonWap, req.Text)
                .SetProperty(x => x.RefundReasonWapExplain, req.RefundReasonWapExplain)
                .SetProperty(x => x.RefundReasonWapImg, req.RefundReasonWapImg)
                .SetProperty(x => x.RefundReasonTime, now)
                .SetProperty(x => x.UpdatedAt, now), ct);
        if (affected == 0) throw new AppException(400, "订单不存在或当前不可申请退款");
    }

    public async Task<OrderRefundVerifyResponse> VerifyRefundAsync(Guid tenantId, Guid userId, string orderNoOrId, CancellationToken ct)
    {
        var o = await FindOrderAsync(tenantId, userId, orderNoOrId, ct)
            ?? throw new AppException(404, "订单不存在");

        var infos = await db.Set<StoreOrderInfo>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.OrderId == o.Id)
            .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Image, i.Sku, i.Unique, i.Price, i.PayNum, i.IsReply))
            .ToListAsync(ct);

        return new OrderRefundVerifyResponse(o.OrderNo, o.PayPrice, infos);
    }

    private Task<StoreOrder?> FindOrderAsync(Guid tenantId, Guid userId, string orderIdOrNo, CancellationToken ct)
    {
        if (Guid.TryParse(orderIdOrNo, out var id))
        {
            return db.Set<StoreOrder>()
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.Id == id && !x.IsDel, ct);
        }

        return db.Set<StoreOrder>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.OrderNo == orderIdOrNo && !x.IsDel, ct);
    }

    private static string FormatStatusMsg(StoreOrder o)
    {
        if (o.RefundStatus == 1) return "退款申请中";
        if (o.RefundStatus == 2) return "已退款";
        if (!o.Paid) return "待付款";
        return o.Status switch
        {
            0 => "待发货",
            1 => "待收货",
            2 => "待评价",
            3 => "已完成",
            _ => "已取消"
        };
    }
}
