using Aether.Framework.Permissions;
using Aether.Modules.Marketing.Dtos;
using Aether.Modules.Marketing.Permissions;
using Aether.Modules.Marketing.Services;
using Aether.Modules.Member.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Marketing.Endpoints;

public static class ActivityEndpoints
{
    public static IEndpointRouteBuilder MapActivityEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Front Seckill
        var seckill = app.MapGroup("/api/front/seckill").WithTags("ShopSeckill");
        seckill.MapGet("/index", async (IActivityService s, CancellationToken ct) =>
            Ok(await s.GetSeckillIndexAsync(ct))).AllowAnonymous();
        seckill.MapGet("/header", async (IActivityService s, CancellationToken ct) =>
            Ok(await s.GetSeckillHeaderAsync(ct))).AllowAnonymous();
        seckill.MapGet("/list/{timeId:guid}", async (Guid timeId, IActivityService s, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await s.GetSeckillListAsync(timeId, page, size, ct))).AllowAnonymous();
        seckill.MapGet("/detail/{id:guid}", async (Guid id, IActivityService s, CancellationToken ct) =>
            Ok(await s.GetSeckillDetailAsync(id, ct))).AllowAnonymous();
        seckill.MapPost("/buy", async (Guid seckillId, IActivityService s, CancellationToken ct, int cartNum = 1, string? productAttrUnique = null) =>
            Ok(await s.BuySeckillAsync(seckillId, cartNum, productAttrUnique, ct))).RequireShopAuth();

        // 2. Front Combination
        var comb = app.MapGroup("/api/front/combination").WithTags("ShopCombination");
        comb.MapGet("/index", async (IActivityService s, CancellationToken ct) =>
            Ok(await s.GetCombinationIndexAsync(ct))).AllowAnonymous();
        comb.MapGet("/header", async (IActivityService s, CancellationToken ct) =>
            Ok(await s.GetCombinationIndexAsync(ct))).AllowAnonymous();
        comb.MapGet("/list", async (IActivityService s, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await s.GetCombinationListAsync(page, size, ct))).AllowAnonymous();
        comb.MapGet("/detail/{id:guid}", async (Guid id, IActivityService s, CancellationToken ct) =>
            Ok(await s.GetCombinationDetailAsync(id, ct))).AllowAnonymous();
        comb.MapGet("/pink/{pinkId:guid}", async (Guid pinkId, IActivityService s, CancellationToken ct) =>
            Ok(await s.GetCombinationPinkAsync(pinkId, ct))).AllowAnonymous();
        comb.MapPost("/remove", async (CombinationRemoveRequest req, IActivityService s, CancellationToken ct) =>
        {
            await s.RemovePinkAsync(req, ct);
            return Done();
        }).RequireShopAuth();
        comb.MapPost("/buy", async (Guid combinationId, IActivityService s, CancellationToken ct, Guid? pinkId = null, int cartNum = 1, string? productAttrUnique = null) =>
            Ok(await s.BuyCombinationAsync(combinationId, pinkId, cartNum, productAttrUnique, ct))).RequireShopAuth();

        // 3. Front Bargain
        var bargain = app.MapGroup("/api/front/bargain").WithTags("ShopBargain");
        bargain.MapGet("/index", async (IActivityService s, CancellationToken ct) =>
            Ok(await s.GetBargainIndexAsync(ct))).AllowAnonymous();
        bargain.MapGet("/header", async (IActivityService s, CancellationToken ct) =>
            Ok(await s.GetBargainIndexAsync(ct))).AllowAnonymous();
        bargain.MapGet("/list", async (IActivityService s, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await s.GetBargainListAsync(page, size, ct))).AllowAnonymous();
        bargain.MapGet("/detail/{id:guid}", async (Guid id, IActivityService s, CancellationToken ct) =>
            Ok(await s.GetBargainDetailAsync(id, ct))).AllowAnonymous();
        bargain.MapGet("/user", async (Guid bargainId, IActivityService s, CancellationToken ct, Guid? bargainUserId = null) =>
            Ok(await s.GetBargainUserAsync(bargainId, bargainUserId, ct))).AllowAnonymous();
        bargain.MapPost("/start", async (BargainActionRequest req, IActivityService s, CancellationToken ct) =>
            Ok(await s.StartBargainAsync(req, ct))).RequireShopAuth();
        bargain.MapPost("/help", async (BargainActionRequest req, IActivityService s, CancellationToken ct) =>
            Ok(await s.HelpBargainAsync(req, ct))).RequireShopAuth();
        bargain.MapGet("/record", async (IActivityService s, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await s.GetBargainRecordAsync(page, size, ct))).RequireShopAuth();
        bargain.MapPost("/buy", async (Guid bargainId, IActivityService s, CancellationToken ct, Guid? bargainUserId = null, string? productAttrUnique = null) =>
            Ok(await s.BuyBargainAsync(bargainId, bargainUserId, productAttrUnique, ct))).RequireShopAuth();

        // 4. Admin Seckill / Combination / Bargain
        var admSeckill = app.MapGroup("/api/admin/store/seckill").WithTags("AdminSeckill").RequireAuthorization();
        admSeckill.MapGet("/manger/list", async (IActivityService s, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await s.AdminGetSeckillSlotsAsync(page, size, ct))).RequirePermission(MarketingAdminPermissions.CouponQuery);
        admSeckill.MapPost("/manger/save", async (AdminSeckillMangerSaveRequest req, IActivityService s, CancellationToken ct) =>
            Ok(await s.AdminSaveSeckillSlotAsync(req, ct))).RequirePermission(MarketingAdminPermissions.CouponManage);
        admSeckill.MapGet("/manger/delete", async (Guid id, IActivityService s, CancellationToken ct) =>
            { await s.AdminDeleteSeckillSlotAsync(id, ct); return Done(); }).RequirePermission(MarketingAdminPermissions.CouponManage);
        admSeckill.MapGet("/list", async (IActivityService s, CancellationToken ct, Guid? timeId = null, bool? status = null, int page = 1, int size = 20) =>
            Ok(await s.AdminGetSeckillListAsync(timeId, status, page, size, ct))).RequirePermission(MarketingAdminPermissions.CouponQuery);
        admSeckill.MapPost("/save", async (AdminSeckillSaveRequest req, IActivityService s, CancellationToken ct) =>
            Ok(await s.AdminSaveSeckillAsync(req, ct))).RequirePermission(MarketingAdminPermissions.CouponManage);
        admSeckill.MapGet("/delete", async (Guid id, IActivityService s, CancellationToken ct) =>
            { await s.AdminDeleteSeckillAsync(id, ct); return Done(); }).RequirePermission(MarketingAdminPermissions.CouponManage);

        var admComb = app.MapGroup("/api/admin/store/combination").WithTags("AdminCombination").RequireAuthorization();
        admComb.MapGet("/list", async (IActivityService s, CancellationToken ct, bool? isShow = null, int page = 1, int size = 20) =>
            Ok(await s.AdminGetCombinationListAsync(isShow, page, size, ct))).RequirePermission(MarketingAdminPermissions.CouponQuery);
        admComb.MapGet("/pink/list", async (IActivityService s, CancellationToken ct, int? status = null, int page = 1, int size = 20) =>
            Ok(await s.AdminGetPinkListAsync(status, page, size, ct))).RequirePermission(MarketingAdminPermissions.CouponQuery);
        admComb.MapPost("/save", async (AdminCombinationSaveRequest req, IActivityService s, CancellationToken ct) =>
            Ok(await s.AdminSaveCombinationAsync(req, ct))).RequirePermission(MarketingAdminPermissions.CouponManage);
        admComb.MapGet("/delete", async (Guid id, IActivityService s, CancellationToken ct) =>
            { await s.AdminDeleteCombinationAsync(id, ct); return Done(); }).RequirePermission(MarketingAdminPermissions.CouponManage);

        var admBargain = app.MapGroup("/api/admin/store/bargain").WithTags("AdminBargain").RequireAuthorization();
        admBargain.MapGet("/list", async (IActivityService s, CancellationToken ct, bool? status = null, int page = 1, int size = 20) =>
            Ok(await s.AdminGetBargainListAsync(status, page, size, ct))).RequirePermission(MarketingAdminPermissions.CouponQuery);
        admBargain.MapPost("/save", async (AdminBargainSaveRequest req, IActivityService s, CancellationToken ct) =>
            Ok(await s.AdminSaveBargainAsync(req, ct))).RequirePermission(MarketingAdminPermissions.CouponManage);
        admBargain.MapGet("/delete", async (Guid id, IActivityService s, CancellationToken ct) =>
            { await s.AdminDeleteBargainAsync(id, ct); return Done(); }).RequirePermission(MarketingAdminPermissions.CouponManage);

        return app;
    }
}
