using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Modules.Marketing.Services;
using Aether.Modules.Member.Auth;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Order.Dtos;
using Aether.Modules.Order.Repositories;
using Microsoft.Extensions.Caching.Memory;

namespace Aether.Modules.Order.Services;

public interface IOrderService
{
    Task<OrderConfirmResponse> ConfirmAsync(string cartIds, bool isNew, CancellationToken ct);
    Task<OrderComputedResponse> ComputedAsync(string key, OrderComputedRequest req, CancellationToken ct);
    Task<OrderCreateResponse> CreateAsync(string key, OrderCreateRequest req, CancellationToken ct);
    Task<OrderPayResponse> PayAsync(OrderPayRequest req, CancellationToken ct, string? clientIp = null);
    Task<OrderDataResponse> GetOrderDataAsync(CancellationToken ct);
    Task<Page<OrderListItemDto>> GetOrderListAsync(int type, int page, int size, CancellationToken ct);
    Task<OrderDetailDto?> GetOrderDetailAsync(string orderId, CancellationToken ct);
    Task<OrderExpressDto> GetOrderExpressAsync(string orderId, CancellationToken ct);
    Task CancelOrderAsync(Guid id, CancellationToken ct);
    Task DeleteOrderAsync(Guid id, CancellationToken ct);
    Task TakeOrderAsync(Guid id, CancellationToken ct);
    Task CommentOrderAsync(OrderCommentRequest req, CancellationToken ct);
    Task<OrderProductReplyInfoDto> GetOrderProductForReplyAsync(GetOrderProductRequest req, CancellationToken ct);
    Task<OrderAgainResponse> OrderAgainAsync(OrderAgainRequest req, CancellationToken ct);
    List<string> GetRefundReasons();
    Task ApplyRefundAsync(OrderRefundRequest req, CancellationToken ct);
    Task<OrderRefundVerifyResponse> VerifyRefundAsync(OrderRefundVerifyRequest req, CancellationToken ct);
    Task<(Guid TenantId, string PayType)?> GetOrderPayContextByNoAsync(string orderNo, CancellationToken ct);
    Task ConfirmWechatPaidAsync(string orderNo, string channel, string transactionId, int totalFeeFen, CancellationToken ct);
}

public sealed class OrderService(
    IOrderRepository repo,
    IMarketingService marketingService,
    IShopCurrentUser currentUser,
    IMemoryCache memoryCache,
    IWechatPayConfigProvider wechatPayConfigProvider,
    IWechatPayGateway wechatPayGateway) : IOrderService
{
    private sealed record CachedPreOrder(Guid TenantId, Guid UserId, Guid[] CartIds, List<OrderConfirmItemDto> Items);

    public async Task<OrderConfirmResponse> ConfirmAsync(string cartIds, bool isNew, CancellationToken ct)
    {
        var ids = ParseCartIds(cartIds);
        var actor = currentUser.Identity;

        var items = await repo.LoadCartItemsForOrderAsync(actor.TenantId, actor.UserId, ids, ct);
        var user = await repo.GetUserAsync(actor.TenantId, actor.UserId, ct);
        var addr = await repo.GetAddressAsync(actor.TenantId, actor.UserId, null, ct);
        var coupons = await marketingService.GetAvailableOrderCouponsAsync(cartIds, ct);

        var proTotal = items.Sum(x => x.Price * x.PayNum);
        var freight = items.Any(x => !x.IsPostage) ? items.Where(x => !x.IsPostage).Max(x => x.Postage) : 0m;
        var payFee = proTotal + freight;

        var preOrderNo = Guid.NewGuid().ToString("N");
        memoryCache.Set($"shop:preorder:{preOrderNo}", new CachedPreOrder(actor.TenantId, actor.UserId, ids, items), TimeSpan.FromMinutes(30));

        UserAddressDto? addrDto = addr is null ? null : new UserAddressDto(
            addr.Id, addr.RealName, addr.Phone, addr.Province, addr.City, addr.CityId,
            addr.District, addr.Detail, addr.PostCode, addr.Longitude, addr.Latitude, addr.IsDefault);

        return new OrderConfirmResponse(preOrderNo, items, addrDto, coupons, proTotal, freight, payFee, user?.Integral ?? 0);
    }

    public async Task<OrderComputedResponse> ComputedAsync(string key, OrderComputedRequest req, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var preOrder = GetPreOrder(key, actor.TenantId, actor.UserId);
        return await ComputePriceInternalAsync(actor.TenantId, actor.UserId, preOrder.Items, req.CouponId, req.ShippingType, req.UseIntegral, ct);
    }

    public async Task<OrderCreateResponse> CreateAsync(string key, OrderCreateRequest req, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var preOrder = GetPreOrder(key, actor.TenantId, actor.UserId);

        var addr = req.ShippingType == 1
            ? await repo.GetAddressAsync(actor.TenantId, actor.UserId, req.AddressId, ct)
              ?? throw new AppException(400, "请选择收货地址")
            : null;

        var computed = await ComputePriceInternalAsync(actor.TenantId, actor.UserId, preOrder.Items, req.CouponId, req.ShippingType, req.UseIntegral, ct);

        var created = await repo.CreateOrderAsync(
            actor.TenantId, actor.UserId, preOrder.CartIds, req, preOrder.Items, addr,
            computed.ProTotalFee, computed.FreightFee, computed.CouponFee, computed.DeductionFee,
            computed.PayFee, computed.UsedIntegral, ct);

        memoryCache.Remove($"shop:preorder:{key}");
        return created;
    }

    public async Task<OrderPayResponse> PayAsync(OrderPayRequest req, CancellationToken ct, string? clientIp = null)
    {
        Validation.Text(req.Uni, 64, "uni");
        Validation.Text(req.Paytype, 32, "paytype");
        var actor = currentUser.Identity;

        if (string.Equals(req.Paytype, "yue", StringComparison.OrdinalIgnoreCase))
            return await repo.PayOrderAsync(actor.TenantId, actor.UserId, req, ct);

        if (!IsWechatPayType(req.Paytype))
            throw new AppException(400, $"不支持的支付方式: {req.Paytype}");

        var order = await repo.GetOrderForPayAsync(actor.TenantId, actor.UserId, req.Uni, ct)
            ?? throw new AppException(404, "订单不存在");

        if (order.Paid) throw new AppException(400, "订单已支付");
        if (order.Status < 0) throw new AppException(400, "订单已取消");

        if (order.PayPrice <= 0m)
            return await repo.PayOrderAsync(actor.TenantId, actor.UserId, req, ct);

        var tradeType = ResolveWechatTradeType(req.From, req.Paytype);
        var config = await wechatPayConfigProvider.GetConfigAsync(actor.TenantId, req.From, req.Paytype, ct);
        var unified = await wechatPayGateway.UnifiedOrderAsync(
            config,
            new WechatUnifiedOrderRequest(
                order.OrderNo,
                order.PayPrice,
                $"订单支付-{order.OrderNo}",
                tradeType,
                clientIp ?? "127.0.0.1",
                req.OpenId),
            ct);

        return new OrderPayResponse(
            Status: true,
            PayType: req.Paytype,
            OrderNo: order.OrderNo,
            Message: "请在微信中完成支付",
            Paid: false,
            PrepayId: unified.PrepayId,
            CodeUrl: unified.CodeUrl,
            MwebUrl: unified.MwebUrl,
            PayParams: unified.PayParams);
    }

    private static bool IsWechatPayType(string payType) =>
        payType.Equals("weixin", StringComparison.OrdinalIgnoreCase) ||
        payType.Equals("wechat", StringComparison.OrdinalIgnoreCase) ||
        payType.Equals("routine", StringComparison.OrdinalIgnoreCase) ||
        payType.Equals("h5", StringComparison.OrdinalIgnoreCase) ||
        payType.Equals("native", StringComparison.OrdinalIgnoreCase) ||
        payType.Equals("app", StringComparison.OrdinalIgnoreCase);

    private static string ResolveWechatTradeType(string? from, string payType)
    {
        var source = !string.IsNullOrWhiteSpace(from) ? from.Trim() : payType.Trim();
        if (source.Equals("routine", StringComparison.OrdinalIgnoreCase) ||
            source.Equals("mini", StringComparison.OrdinalIgnoreCase) ||
            source.Equals("mp", StringComparison.OrdinalIgnoreCase) ||
            source.Equals("wechat", StringComparison.OrdinalIgnoreCase) ||
            source.Equals("public", StringComparison.OrdinalIgnoreCase) ||
            source.Equals("official", StringComparison.OrdinalIgnoreCase))
        {
            return "JSAPI";
        }

        if (source.Equals("h5", StringComparison.OrdinalIgnoreCase) ||
            source.Equals("wap", StringComparison.OrdinalIgnoreCase))
        {
            return "MWEB";
        }

        if (source.Equals("app", StringComparison.OrdinalIgnoreCase))
        {
            return "APP";
        }

        return "NATIVE";
    }

    public Task<OrderDataResponse> GetOrderDataAsync(CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.GetOrderDataAsync(actor.TenantId, actor.UserId, ct);
    }

    public Task<Page<OrderListItemDto>> GetOrderListAsync(int type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        return repo.GetOrderListAsync(actor.TenantId, actor.UserId, type, page, size, ct);
    }

    public Task<OrderDetailDto?> GetOrderDetailAsync(string orderId, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.GetOrderDetailAsync(actor.TenantId, actor.UserId, orderId, ct);
    }

    public Task<OrderExpressDto> GetOrderExpressAsync(string orderId, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.GetOrderExpressAsync(actor.TenantId, actor.UserId, orderId, ct);
    }

    public Task CancelOrderAsync(Guid id, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.CancelOrderAsync(actor.TenantId, actor.UserId, id, ct);
    }

    public Task DeleteOrderAsync(Guid id, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.DeleteOrderAsync(actor.TenantId, actor.UserId, id, ct);
    }

    public Task TakeOrderAsync(Guid id, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.TakeOrderAsync(actor.TenantId, actor.UserId, id, ct);
    }

    public Task CommentOrderAsync(OrderCommentRequest req, CancellationToken ct)
    {
        Validation.Text(req.Comment, 512, "comment");
        var actor = currentUser.Identity;
        return repo.CommentOrderAsync(actor.TenantId, actor.UserId, req, ct);
    }

    public Task<OrderProductReplyInfoDto> GetOrderProductForReplyAsync(GetOrderProductRequest req, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.GetOrderProductForReplyAsync(actor.TenantId, actor.UserId, req, ct);
    }

    public Task<OrderAgainResponse> OrderAgainAsync(OrderAgainRequest req, CancellationToken ct)
    {
        Validation.Text(req.Nui, 64, "nui");
        var actor = currentUser.Identity;
        return repo.OrderAgainAsync(actor.TenantId, actor.UserId, req.Nui, ct);
    }

    public List<string> GetRefundReasons() =>
    [
        "收货地址填错了",
        "与描述不符",
        "信息填错了，重新拍",
        "收到商品损坏了",
        "未按预定时间发货",
        "其他原因"
    ];

    public Task ApplyRefundAsync(OrderRefundRequest req, CancellationToken ct)
    {
        Validation.Text(req.Text, 256, "text");
        var actor = currentUser.Identity;
        return repo.ApplyRefundAsync(actor.TenantId, actor.UserId, req, ct);
    }

    public Task<OrderRefundVerifyResponse> VerifyRefundAsync(OrderRefundVerifyRequest req, CancellationToken ct)
    {
        Validation.Text(req.Uni, 64, "uni");
        var actor = currentUser.Identity;
        return repo.VerifyRefundAsync(actor.TenantId, actor.UserId, req.Uni, ct);
    }

    private CachedPreOrder GetPreOrder(string key, Guid tenantId, Guid userId)
    {
        if (!memoryCache.TryGetValue<CachedPreOrder>($"shop:preorder:{key}", out var preOrder)
            || preOrder is null
            || preOrder.TenantId != tenantId
            || preOrder.UserId != userId)
        {
            throw new AppException(400, "预下单信息已过期，请重新确认订单");
        }
        return preOrder;
    }

    private async Task<OrderComputedResponse> ComputePriceInternalAsync(
        Guid tenantId, Guid userId, List<OrderConfirmItemDto> items, Guid? couponId, int shippingType, bool useIntegral, CancellationToken ct)
    {
        var proTotal = items.Sum(x => x.Price * x.PayNum);
        var freight = shippingType == 2
            ? 0m
            : (items.Any(x => !x.IsPostage) ? items.Where(x => !x.IsPostage).Max(x => x.Postage) : 0m);

        var couponFee = 0m;
        if (couponId.HasValue && couponId.Value != Guid.Empty)
        {
            var coupon = await repo.GetUsableCouponAsync(tenantId, userId, couponId.Value, ct)
                ?? throw new AppException(400, "优惠券不可用");
            if (proTotal < coupon.MinPrice)
                throw new AppException(400, $"未满足优惠券最低消费 {coupon.MinPrice} 元");
            couponFee = Math.Min(coupon.Money, proTotal);
        }

        var remaining = Math.Max(0m, proTotal - couponFee);
        var deductionFee = 0m;
        var usedIntegral = 0;
        if (useIntegral && remaining > 0)
        {
            var user = await repo.GetUserAsync(tenantId, userId, ct);
            var available = user?.Integral ?? 0;
            // 100 积分 = 1 元
            var maxIntegralByPrice = (int)Math.Floor(remaining * 100m);
            usedIntegral = Math.Min(available, maxIntegralByPrice);
            deductionFee = usedIntegral / 100m;
        }

        var payFee = Math.Max(0m, proTotal + freight - couponFee - deductionFee);
        return new OrderComputedResponse(proTotal, freight, couponFee, deductionFee, payFee, usedIntegral);
    }

    public Task<(Guid TenantId, string PayType)?> GetOrderPayContextByNoAsync(string orderNo, CancellationToken ct)
        => repo.GetOrderPayContextByNoAsync(orderNo, ct);

    public Task ConfirmWechatPaidAsync(string orderNo, string channel, string transactionId, int totalFeeFen, CancellationToken ct)
        => repo.ConfirmWechatPaidAsync(orderNo, channel, transactionId, totalFeeFen, ct);

    private static Guid[] ParseCartIds(string cartIds)
    {
        var ids = cartIds.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : throw new AppException(400, "无效的购物车 ID"))
            .ToArray();
        Validation.Ids(ids);
        return ids;
    }
}
