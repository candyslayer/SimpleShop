using Aether.Framework.Permissions;
using Aether.Modules.Marketing.Dtos;
using Aether.Modules.Marketing.Permissions;
using Aether.Modules.Marketing.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Marketing.Endpoints;

public static class MarketingAdminEndpoints
{
    public static IEndpointRouteBuilder MapMarketingAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/marketing/coupon").WithTags("AdminCoupon").RequireAuthorization();

        group.MapGet("/list", async (IMarketingAdminService service, CancellationToken ct, string? name = null, int? type = null, int? useType = null, bool? status = null, int page = 1, int size = 20) =>
            Ok(await service.GetCouponListAsync(name, type, useType, status, page, size, ct)))
            .RequirePermission(MarketingAdminPermissions.CouponQuery);

        group.MapPost("/info", async (Guid id, IMarketingAdminService service, CancellationToken ct) =>
            Ok(await service.GetCouponInfoAsync(id, ct)))
            .RequirePermission(MarketingAdminPermissions.CouponQuery);

        group.MapPost("/save", async (AdminCouponSaveRequest request, IMarketingAdminService service, CancellationToken ct) =>
            Ok(await service.SaveCouponAsync(request, ct)))
            .RequirePermission(MarketingAdminPermissions.CouponManage);

        group.MapPost("/update/status", async (Guid id, bool status, IMarketingAdminService service, CancellationToken ct) =>
        {
            await service.UpdateCouponStatusAsync(id, status, ct);
            return Done();
        }).RequirePermission(MarketingAdminPermissions.CouponManage);

        group.MapGet("/user/list", async (IMarketingAdminService service, CancellationToken ct, Guid? couponId = null, Guid? uid = null, string? name = null, int? status = null, int page = 1, int size = 20) =>
            Ok(await service.GetCouponUserListAsync(couponId, uid, name, status, page, size, ct)))
            .RequirePermission(MarketingAdminPermissions.CouponQuery);

        group.MapPost("/user/receive", async (Guid couponId, Guid uid, IMarketingAdminService service, CancellationToken ct) =>
        {
            await service.SendCouponToUserAsync(couponId, uid, ct);
            return Done();
        }).RequirePermission(MarketingAdminPermissions.CouponManage);

        return app;
    }
}
