using Aether.Common.DTOs;
using Aether.Modules.Member.Auth;
using Aether.Modules.Order.Dtos;
using Aether.Modules.Order.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Order.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/front/order").WithTags("ShopOrder");

        group.MapPost("/confirm", async (string cartIds, IOrderService service, CancellationToken ct, bool isNew = false) =>
            Ok(await service.ConfirmAsync(cartIds, isNew, ct)))
            .RequireShopAuth();

        group.MapPost("/computed/{key}", async (string key, OrderComputedRequest request, IOrderService service, CancellationToken ct) =>
            Ok(await service.ComputedAsync(key, request, ct)))
            .RequireShopAuth();

        group.MapPost("/create/{key}", async (string key, OrderCreateRequest request, IOrderService service, CancellationToken ct) =>
            Ok(await service.CreateAsync(key, request, ct)))
            .RequireShopAuth();

        group.MapPost("/pay", async (OrderPayRequest request, IOrderService service, HttpContext http, CancellationToken ct) =>
        {
            var clientIp = http.Connection.RemoteIpAddress?.ToString();
            return Ok(await service.PayAsync(request, ct, clientIp));
        }).RequireShopAuth();

        group.MapGet("/data", async (IOrderService service, CancellationToken ct) =>
            Ok(await service.GetOrderDataAsync(ct)))
            .RequireShopAuth();

        group.MapGet("/list", async (IOrderService service, CancellationToken ct, int type = 0, int page = 1, int size = 20) =>
            Ok(await service.GetOrderListAsync(type, page, size, ct)))
            .RequireShopAuth();

        group.MapGet("/detail/{orderId}", async Task<Results<Ok<ApiResponse<OrderDetailDto>>, NotFound>> (string orderId, IOrderService service, CancellationToken ct) =>
        {
            var detail = await service.GetOrderDetailAsync(orderId, ct);
            return detail is not null
                ? TypedResults.Ok(new ApiResponse<OrderDetailDto>(0, "OK", detail))
                : TypedResults.NotFound();
        }).RequireShopAuth();

        group.MapGet("/express/{orderId}", async (string orderId, IOrderService service, CancellationToken ct) =>
            Ok(await service.GetOrderExpressAsync(orderId, ct)))
            .RequireShopAuth();

        group.MapPost("/cancel", async (Guid id, IOrderService service, CancellationToken ct) =>
        {
            await service.CancelOrderAsync(id, ct);
            return Done();
        }).RequireShopAuth();

        group.MapPost("/del", async (Guid id, IOrderService service, CancellationToken ct) =>
        {
            await service.DeleteOrderAsync(id, ct);
            return Done();
        }).RequireShopAuth();

        group.MapPost("/take", async (Guid id, IOrderService service, CancellationToken ct) =>
        {
            await service.TakeOrderAsync(id, ct);
            return Done();
        }).RequireShopAuth();

        group.MapPost("/comment", async (OrderCommentRequest request, IOrderService service, CancellationToken ct) =>
        {
            await service.CommentOrderAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        group.MapPost("/product", async (GetOrderProductRequest request, IOrderService service, CancellationToken ct) =>
            Ok(await service.GetOrderProductForReplyAsync(request, ct)))
            .RequireShopAuth();

        group.MapPost("/again", async (OrderAgainRequest request, IOrderService service, CancellationToken ct) =>
            Ok(await service.OrderAgainAsync(request, ct)))
            .RequireShopAuth();

        group.MapGet("/refund/reason", (IOrderService service) =>
            Ok(service.GetRefundReasons()))
            .AllowAnonymous();

        group.MapPost("/refund", async (OrderRefundRequest request, IOrderService service, CancellationToken ct) =>
        {
            await service.ApplyRefundAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        group.MapPost("/refund/verify", async (OrderRefundVerifyRequest request, IOrderService service, CancellationToken ct) =>
            Ok(await service.VerifyRefundAsync(request, ct)))
            .RequireShopAuth();

        return app;
    }
}
