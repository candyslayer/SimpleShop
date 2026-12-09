using Aether.Framework.Permissions;
using Aether.Modules.Order.Dtos;
using Aether.Modules.Order.Permissions;
using Aether.Modules.Order.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Order.Endpoints;

public static class OrderAdminEndpoints
{
    public static IEndpointRouteBuilder MapOrderAdminEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Order
        var order = app.MapGroup("/api/admin/store/order").WithTags("AdminOrder").RequireAuthorization();

        order.MapGet("/list", async (IOrderAdminService service, CancellationToken ct, string? orderId = null, Guid? uid = null, int? status = null, bool? isDel = null, int page = 1, int size = 20) =>
            Ok(await service.GetOrderListAsync(orderId, uid, status, isDel, page, size, ct)))
            .RequirePermission(OrderAdminPermissions.OrderQuery);

        order.MapGet("/info", async (Guid id, IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetOrderInfoAsync(id, ct)))
            .RequirePermission(OrderAdminPermissions.OrderQuery);

        order.MapPost("/update", async (Guid id, AdminOrderUpdateRequest request, IOrderAdminService service, CancellationToken ct) =>
        {
            await service.UpdateOrderAsync(id, request, ct);
            return Done();
        }).RequirePermission(OrderAdminPermissions.OrderManage);

        order.MapGet("/delete", async (Guid id, IOrderAdminService service, CancellationToken ct) =>
        {
            await service.DeleteOrderAsync(id, ct);
            return Done();
        }).RequirePermission(OrderAdminPermissions.OrderManage);

        order.MapGet("/send", async (Guid id, string type, IOrderAdminService service, CancellationToken ct, string? expressCode = null, string? expressId = null) =>
        {
            await service.SendOrderAsync(id, type, expressCode, expressId, ct);
            return Done();
        }).RequirePermission(OrderAdminPermissions.OrderManage);

        order.MapPost("/mark", async (Guid id, string mark, IOrderAdminService service, CancellationToken ct) =>
        {
            await service.MarkOrderAsync(id, mark, ct);
            return Done();
        }).RequirePermission(OrderAdminPermissions.OrderManage);

        order.MapGet("/getLogisticsInfo", async (Guid id, IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetLogisticsInfoAsync(id, ct)))
            .RequirePermission(OrderAdminPermissions.OrderQuery);

        order.MapGet("/refund", async (Guid orderId, decimal amount, IOrderAdminService service, CancellationToken ct, int type = 1) =>
        {
            await service.RefundOrderAsync(orderId, amount, type, ct);
            return Done();
        }).RequirePermission(OrderAdminPermissions.OrderManage);

        order.MapGet("/refund/refuse", async (Guid id, string reason, IOrderAdminService service, CancellationToken ct) =>
        {
            await service.RefuseRefundAsync(id, reason, ct);
            return Done();
        }).RequirePermission(OrderAdminPermissions.OrderManage);

        // 2. Order Status
        var statusGroup = app.MapGroup("/api/admin/store/order/status").WithTags("AdminOrderStatus").RequireAuthorization();

        statusGroup.MapGet("/list", async (IOrderAdminService service, CancellationToken ct, Guid? oid = null, string? changeType = null, int page = 1, int size = 20) =>
            Ok(await service.GetStatusListAsync(oid, changeType, page, size, ct)))
            .RequirePermission(OrderAdminPermissions.OrderQuery);

        statusGroup.MapGet("/info", async (Guid id, IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetStatusInfoAsync(id, ct)))
            .RequirePermission(OrderAdminPermissions.OrderQuery);

        statusGroup.MapPost("/save", async (Guid oid, string changeType, string changeMessage, IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.SaveStatusAsync(null, oid, changeType, changeMessage, ct)))
            .RequirePermission(OrderAdminPermissions.OrderManage);

        statusGroup.MapPost("/update", async (Guid id, Guid oid, string changeType, string changeMessage, IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.SaveStatusAsync(id, oid, changeType, changeMessage, ct)))
            .RequirePermission(OrderAdminPermissions.OrderManage);

        statusGroup.MapDelete("/delete", async (Guid id, IOrderAdminService service, CancellationToken ct) =>
        {
            await service.DeleteStatusAsync(id, ct);
            return Done();
        }).RequirePermission(OrderAdminPermissions.OrderManage);

        // 3. Home Statistics
        var stats = app.MapGroup("/api/admin/statistics/home").WithTags("AdminStatistics").RequireAuthorization();

        stats.MapGet("/sales", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetSalesMetricAsync(ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/order", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetOrderMetricAsync(ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/user", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetUserMetricAsync(ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/views", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetViewsMetricAsync(ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/chart/order", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetOrderChartAsync(30, ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/chart/order/week", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetOrderChartAsync(7, ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/chart/order/month", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetOrderChartAsync(30, ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/chart/order/year", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetOrderChartAsync(365, ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/chart/user", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetUserChartAsync(ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        stats.MapGet("/chart/user/buy", async (IOrderAdminService service, CancellationToken ct) =>
            Ok(await service.GetUserBuyChartAsync(ct)))
            .RequirePermission(OrderAdminPermissions.StatisticsQuery);

        return app;
    }
}
