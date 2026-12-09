using Aether.Modules.Member.Auth;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Member.Endpoints;

public static class MemberExtraEndpoints
{
    public static IEndpointRouteBuilder MapMemberExtraEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Sign
        var sign = app.MapGroup("/api/front/user/sign").WithTags("ShopSign");

        sign.MapGet("/config", (IMemberExtraService service) =>
            Ok(service.GetSignConfig()))
            .AllowAnonymous();

        sign.MapGet("/get", async (IMemberExtraService service, CancellationToken ct) =>
            Ok(await service.GetSignSummaryAsync(ct)))
            .RequireShopAuth();

        sign.MapPost("/user", async (UserSignInfoRequest request, IMemberExtraService service, CancellationToken ct) =>
            Ok(await service.GetSignUserInfoAsync(request, ct)))
            .RequireShopAuth();

        sign.MapGet("/integral", async (IMemberExtraService service, CancellationToken ct) =>
            Ok(await service.DoSignAsync(ct)))
            .RequireShopAuth();

        sign.MapGet("/list", async (IMemberExtraService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetSignListAsync(page, size, ct)))
            .RequireShopAuth();

        sign.MapGet("/month", async (IMemberExtraService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetSignMonthListAsync(page, size, ct)))
            .RequireShopAuth();

        // 2. Recharge
        var recharge = app.MapGroup("/api/front/recharge").WithTags("ShopRecharge");

        recharge.MapGet("/index", (IMemberExtraService service) =>
            Ok(service.GetRechargeIndex()))
            .AllowAnonymous();

        recharge.MapPost("/routine", async (UserRechargeRequest request, IMemberExtraService service, CancellationToken ct) =>
            Ok(await service.RechargeAsync(request, "routine", ct)))
            .RequireShopAuth();

        recharge.MapPost("/wechat", async (UserRechargeRequest request, IMemberExtraService service, CancellationToken ct) =>
            Ok(await service.RechargeAsync(request, "wechat", ct)))
            .RequireShopAuth();

        recharge.MapPost("/transferIn", async (decimal price, IMemberExtraService service, CancellationToken ct) =>
            Ok(await service.TransferBrokerageToBalanceAsync(price, ct)))
            .RequireShopAuth();

        // 3. Spread / Brokerage / Extract
        var spread = app.MapGroup("/api/front").WithTags("ShopSpread");

        spread.MapGet("/commission", async (IMemberExtraService service, CancellationToken ct) =>
            Ok(await service.GetCommissionSummaryAsync(ct)))
            .RequireShopAuth();

        spread.MapGet("/brokerage_rank", async (IMemberExtraService service, CancellationToken ct, string type = "week", int page = 1, int size = 20) =>
            Ok(await service.GetBrokerageRankAsync(type, page, size, ct)))
            .AllowAnonymous();

        spread.MapGet("/rank", async (IMemberExtraService service, CancellationToken ct, string type = "week", int page = 1, int size = 20) =>
            Ok(await service.GetSpreadRankAsync(type, page, size, ct)))
            .AllowAnonymous();

        spread.MapGet("/user/brokerageRankNumber", async (IMemberExtraService service, CancellationToken ct, string type = "week") =>
            Ok(await service.GetBrokerageRankNumberAsync(type, ct)))
            .RequireShopAuth();

        spread.MapGet("/extract/bank", (IMemberExtraService service) =>
            Ok(service.GetExtractBankConfig()))
            .RequireShopAuth();

        spread.MapPost("/extract/cash", async (ExtractCashRequest request, IMemberExtraService service, CancellationToken ct) =>
        {
            await service.ApplyExtractCashAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        spread.MapGet("/spread/commission/{type:int}", async (int type, IMemberExtraService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetSpreadCommissionAsync(type, page, size, ct)))
            .RequireShopAuth();

        spread.MapGet("/spread/count/{type:int}", async (int type, IMemberExtraService service, CancellationToken ct) =>
            Ok(await service.GetSpreadCountAsync(type, ct)))
            .RequireShopAuth();

        spread.MapGet("/spread/order", async (IMemberExtraService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetSpreadOrderAsync(page, size, ct)))
            .RequireShopAuth();

        spread.MapGet("/spread/people", async (
            IMemberExtraService service, CancellationToken ct,
            int grade = 0, string? keyword = null, string? sortKey = null, bool isAsc = false, int page = 1, int size = 20) =>
            Ok(await service.GetSpreadPeopleAsync(grade, keyword, sortKey, isAsc, page, size, ct)))
            .RequireShopAuth();

        spread.MapGet("/user/spread/banner", (IMemberExtraService service) =>
            Ok(service.GetSpreadBanners()))
            .RequireShopAuth();

        return app;
    }
}
