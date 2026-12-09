using Aether.Modules.Marketing.Dtos;
using Aether.Modules.Marketing.Services;
using Aether.Modules.Member.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Marketing.Endpoints;

public static class MarketingEndpoints
{
    public static IEndpointRouteBuilder MapMarketingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/front").WithTags("ShopCoupon");

        group.MapGet("/coupons", async (IMarketingService service, CancellationToken ct, int type = 0, Guid? productId = null, int page = 1, int size = 20) =>
            Ok(await service.GetCouponsPageAsync(type, productId, page, size, ct)))
            .AllowAnonymous();

        group.MapGet("/coupons/order", async (string cartId, IMarketingService service, CancellationToken ct) =>
            Ok(await service.GetAvailableOrderCouponsAsync(cartId, ct)))
            .RequireShopAuth();

        group.MapGet("/coupon/list", async (IMarketingService service, CancellationToken ct, int? status = null, int page = 1, int size = 20) =>
            Ok(await service.GetUserCouponsPageAsync(status, page, size, ct)))
            .RequireShopAuth();

        group.MapPost("/coupon/receive", async (CouponReceiveRequest request, IMarketingService service, CancellationToken ct) =>
        {
            await service.ReceiveCouponsAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        group.MapPost("/coupon/receive/batch", async (CouponReceiveRequest request, IMarketingService service, CancellationToken ct) =>
        {
            await service.ReceiveCouponsAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        return app;
    }
}
