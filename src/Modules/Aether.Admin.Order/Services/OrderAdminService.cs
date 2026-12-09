using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Member.Entities;
using Aether.Modules.Order.Dtos;
using Aether.Modules.Order.Entities;
using Aether.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Order.Services;

public interface IOrderAdminService
{
    Task<Page<AdminOrderListItemDto>> GetOrderListAsync(string? orderNo, Guid? uid, int? status, bool? isDel, int page, int size, CancellationToken ct);
    Task<OrderDetailDto> GetOrderInfoAsync(Guid id, CancellationToken ct);
    Task UpdateOrderAsync(Guid id, AdminOrderUpdateRequest req, CancellationToken ct);
    Task DeleteOrderAsync(Guid id, CancellationToken ct);
    Task SendOrderAsync(Guid id, string type, string? expressCode, string? expressId, CancellationToken ct);
    Task MarkOrderAsync(Guid id, string mark, CancellationToken ct);
    Task<OrderExpressDto> GetLogisticsInfoAsync(Guid id, CancellationToken ct);
    Task RefundOrderAsync(Guid orderId, decimal amount, int type, CancellationToken ct);
    Task RefuseRefundAsync(Guid id, string reason, CancellationToken ct);

    Task<Page<AdminOrderStatusDto>> GetStatusListAsync(Guid? oid, string? changeType, int page, int size, CancellationToken ct);
    Task<AdminOrderStatusDto> GetStatusInfoAsync(Guid id, CancellationToken ct);
    Task<AdminOrderStatusDto> SaveStatusAsync(Guid? id, Guid oid, string changeType, string changeMessage, CancellationToken ct);
    Task DeleteStatusAsync(Guid id, CancellationToken ct);

    // Home Statistics
    Task<HomeMetricDto> GetSalesMetricAsync(CancellationToken ct);
    Task<HomeMetricDto> GetOrderMetricAsync(CancellationToken ct);
    Task<HomeMetricDto> GetUserMetricAsync(CancellationToken ct);
    Task<HomeMetricDto> GetViewsMetricAsync(CancellationToken ct);
    Task<List<HomeChartPointDto>> GetOrderChartAsync(int days, CancellationToken ct);
    Task<List<HomeChartPointDto>> GetUserChartAsync(CancellationToken ct);
    Task<List<HomeChartPointDto>> GetUserBuyChartAsync(CancellationToken ct);
}

public sealed class OrderAdminService(AppDbContext db, ICurrentUser currentUser) : IOrderAdminService
{
    public async Task<Page<AdminOrderListItemDto>> GetOrderListAsync(string? orderNo, Guid? uid, int? status, bool? isDel, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreOrder>().AsNoTracking().Where(x => x.TenantId == tenantId);

        if (isDel.HasValue) query = query.Where(x => x.IsDel == isDel.Value);
        if (!string.IsNullOrWhiteSpace(orderNo)) query = query.Where(x => x.OrderNo.Contains(orderNo));
        if (uid.HasValue && uid.Value != Guid.Empty) query = query.Where(x => x.UserId == uid.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);

        var total = await query.LongCountAsync(ct);
        var orders = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .ToListAsync(ct);

        var orderIds = orders.Select(x => x.Id).ToArray();
        var infos = await db.Set<StoreOrderInfo>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && orderIds.Contains(x.OrderId))
            .ToListAsync(ct);

        var items = orders.Select(o => new AdminOrderListItemDto(
            o.Id, o.OrderNo, o.UserId, o.RealName, o.UserPhone, o.PayPrice, o.Paid, o.PayType,
            o.Status, o.RefundStatus, o.DeliveryName, o.DeliveryId, o.Mark, o.CreatedAt,
            infos.Where(i => i.OrderId == o.Id)
                .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Image, i.Sku, i.Unique, i.Price, i.PayNum, i.IsReply))
                .ToList())).ToList();
        return new Page<AdminOrderListItemDto>(items, total, page, size);
    }

    public async Task<OrderDetailDto> GetOrderInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var o = await db.Set<StoreOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct)
            ?? throw new AppException(404, "订单不存在");

        var infos = await db.Set<StoreOrderInfo>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.OrderId == o.Id)
            .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Image, i.Sku, i.Unique, i.Price, i.PayNum, i.IsReply))
            .ToListAsync(ct);

        return new OrderDetailDto(
            o.Id, o.OrderNo, o.RealName, o.UserPhone, o.UserAddress, o.FreightPrice, o.TotalNum,
            o.ProTotalPrice, o.PayPrice, o.CouponPrice, o.DeductionPrice, o.Paid, o.PayTime, o.PayType,
            o.Status, o.RefundStatus, o.DeliveryName, o.DeliveryId, o.Mark, o.CreatedAt, infos);
    }

    public async Task UpdateOrderAsync(Guid id, AdminOrderUpdateRequest req, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        var order = await db.Set<StoreOrder>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct)
            ?? throw new AppException(404, "订单不存在");
        if (req.PayPrice.HasValue) order.PayPrice = req.PayPrice.Value;
        if (req.TotalPostage.HasValue) order.TotalPostage = req.TotalPostage.Value;
        order.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteOrderAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreOrder>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "订单不存在");
    }

    public async Task SendOrderAsync(Guid id, string type, string? expressCode, string? expressId, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var affected = await db.Set<StoreOrder>()
            .Where(x => x.TenantId == tenantId && x.Id == id && x.Paid && x.Status == 0)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Status, 1)
                .SetProperty(x => x.DeliveryType, type)
                .SetProperty(x => x.DeliveryCode, expressCode)
                .SetProperty(x => x.DeliveryName, expressCode ?? "商家配送")
                .SetProperty(x => x.DeliveryId, expressId)
                .SetProperty(x => x.UpdatedAt, now), ct);
        if (affected == 0) throw new AppException(400, "订单不存在或非待发货状态");

        db.Set<StoreOrderStatus>().Add(new StoreOrderStatus
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OrderId = id,
            ChangeType = "delivery_goods",
            ChangeMessage = $"已发货 ({type} {expressId})",
            CreatedAt = now,
            UpdatedAt = now
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task MarkOrderAsync(Guid id, string mark, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreOrder>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Mark, mark).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "订单不存在");
    }

    public async Task<OrderExpressDto> GetLogisticsInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var o = await db.Set<StoreOrder>().AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct)
            ?? throw new AppException(404, "订单不存在");
        return new OrderExpressDto(o.OrderNo, o.DeliveryName ?? "顺丰速运", o.DeliveryId ?? "SF1000000001",
            [new(DateTimeOffset.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"), "【Mock物流】快件运输中")]);
    }

    public async Task RefundOrderAsync(Guid orderId, decimal amount, int type, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var order = await db.Set<StoreOrder>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == orderId && x.Paid, ct)
            ?? throw new AppException(404, "订单不存在或未支付");

        if (amount <= 0 || amount > order.PayPrice)
            throw new AppException(400, "退款金额无效");

        order.RefundStatus = 2;
        order.RefundPrice = amount;
        order.RefundReasonTime = now;
        order.UpdatedAt = now;

        await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == order.UserId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.NowMoney, x => x.NowMoney + amount).SetProperty(x => x.UpdatedAt, now), ct);

        db.Set<StoreOrderStatus>().Add(new StoreOrderStatus
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            OrderId = order.Id,
            ChangeType = "refund_price",
            ChangeMessage = $"退款给用户 {amount} 元",
            CreatedAt = now,
            UpdatedAt = now
        });

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task RefuseRefundAsync(Guid id, string reason, CancellationToken ct)
    {
        Validation.Text(reason, 256, "reason");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        var affected = await db.Set<StoreOrder>()
            .Where(x => x.TenantId == tenantId && x.Id == id && x.RefundStatus == 1)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.RefundStatus, 0)
                .SetProperty(x => x.RefundReasonWap, reason)
                .SetProperty(x => x.UpdatedAt, now), ct);
        if (affected == 0) throw new AppException(400, "订单不存在或非退款申请中");
    }

    public async Task<Page<AdminOrderStatusDto>> GetStatusListAsync(Guid? oid, string? changeType, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreOrderStatus>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (oid.HasValue && oid.Value != Guid.Empty) query = query.Where(x => x.OrderId == oid.Value);
        if (!string.IsNullOrWhiteSpace(changeType)) query = query.Where(x => x.ChangeType == changeType);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminOrderStatusDto(x.Id, x.OrderId, x.ChangeType, x.ChangeMessage, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminOrderStatusDto>(items, total, page, size);
    }

    public async Task<AdminOrderStatusDto> GetStatusInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<StoreOrderStatus>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminOrderStatusDto(x.Id, x.OrderId, x.ChangeType, x.ChangeMessage, x.CreatedAt))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "记录不存在");
    }

    public async Task<AdminOrderStatusDto> SaveStatusAsync(Guid? id, Guid oid, string changeType, string changeMessage, CancellationToken ct)
    {
        Validation.Text(changeType, 64, "changeType");
        Validation.Text(changeMessage, 256, "changeMessage");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        StoreOrderStatus entity;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            entity = await db.Set<StoreOrderStatus>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id.Value, ct)
                ?? throw new AppException(404, "记录不存在");
            entity.OrderId = oid;
            entity.ChangeType = changeType;
            entity.ChangeMessage = changeMessage;
            entity.UpdatedAt = now;
        }
        else
        {
            entity = new StoreOrderStatus
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                OrderId = oid,
                ChangeType = changeType,
                ChangeMessage = changeMessage,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Set<StoreOrderStatus>().Add(entity);
        }
        await db.SaveChangesAsync(ct);
        return new AdminOrderStatusDto(entity.Id, entity.OrderId, entity.ChangeType, entity.ChangeMessage, entity.CreatedAt);
    }

    public async Task DeleteStatusAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreOrderStatus>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "记录不存在");
    }

    public async Task<HomeMetricDto> GetSalesMetricAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var today = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        var yesterday = today.AddDays(-1);
        var q = db.Set<StoreOrder>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Paid && !x.IsDel);
        var todayVal = await q.Where(x => x.PayTime >= today).SumAsync(x => (decimal?)x.PayPrice, ct) ?? 0m;
        var yestVal = await q.Where(x => x.PayTime >= yesterday && x.PayTime < today).SumAsync(x => (decimal?)x.PayPrice, ct) ?? 0m;
        var total = await q.SumAsync(x => (decimal?)x.PayPrice, ct) ?? 0m;
        return new HomeMetricDto(todayVal, yestVal, CalcRate(todayVal, yestVal), total);
    }

    public async Task<HomeMetricDto> GetOrderMetricAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var today = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        var yesterday = today.AddDays(-1);
        var q = db.Set<StoreOrder>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Paid && !x.IsDel);
        var todayVal = await q.CountAsync(x => x.PayTime >= today, ct);
        var yestVal = await q.CountAsync(x => x.PayTime >= yesterday && x.PayTime < today, ct);
        var total = await q.CountAsync(ct);
        return new HomeMetricDto(todayVal, yestVal, CalcRate(todayVal, yestVal), total);
    }

    public async Task<HomeMetricDto> GetUserMetricAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var today = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date, TimeSpan.Zero);
        var yesterday = today.AddDays(-1);
        var q = db.Set<ShopUser>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsLogoff);
        var todayVal = await q.CountAsync(x => x.CreatedAt >= today, ct);
        var yestVal = await q.CountAsync(x => x.CreatedAt >= yesterday && x.CreatedAt < today, ct);
        var total = await q.CountAsync(ct);
        return new HomeMetricDto(todayVal, yestVal, CalcRate(todayVal, yestVal), total);
    }

    public Task<HomeMetricDto> GetViewsMetricAsync(CancellationToken ct)
        => Task.FromResult(new HomeMetricDto(0m, 0m, 0m, 0m));

    public async Task<List<HomeChartPointDto>> GetOrderChartAsync(int days, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var start = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date.AddDays(-(days - 1)), TimeSpan.Zero);
        var rows = await db.Set<StoreOrder>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Paid && !x.IsDel && x.PayTime >= start)
            .Select(x => new { x.PayTime, x.PayPrice })
            .ToListAsync(ct);

        var result = new List<HomeChartPointDto>(days);
        for (var i = 0; i < days; i++)
        {
            var d = start.AddDays(i);
            var dayRows = rows.Where(r => r.PayTime.HasValue && r.PayTime.Value.Date == d.Date).ToList();
            result.Add(new HomeChartPointDto(d.ToString("MM-dd"), dayRows.Sum(r => r.PayPrice), dayRows.Count));
        }
        return result;
    }

    public async Task<List<HomeChartPointDto>> GetUserChartAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var start = new DateTimeOffset(DateTimeOffset.UtcNow.UtcDateTime.Date.AddDays(-29), TimeSpan.Zero);
        var rows = await db.Set<ShopUser>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsLogoff && x.CreatedAt >= start)
            .Select(x => x.CreatedAt)
            .ToListAsync(ct);

        var result = new List<HomeChartPointDto>(30);
        for (var i = 0; i < 30; i++)
        {
            var d = start.AddDays(i);
            var cnt = rows.Count(r => r.Date == d.Date);
            result.Add(new HomeChartPointDto(d.ToString("MM-dd"), cnt, cnt));
        }
        return result;
    }

    public async Task<List<HomeChartPointDto>> GetUserBuyChartAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var total = await db.Set<ShopUser>().AsNoTracking().CountAsync(x => x.TenantId == tenantId && !x.IsLogoff, ct);
        var buyers = await db.Set<ShopUser>().AsNoTracking().CountAsync(x => x.TenantId == tenantId && !x.IsLogoff && x.PayCount > 0, ct);
        return
        [
            new("已消费用户", buyers, buyers),
            new("未消费用户", Math.Max(0, total - buyers), Math.Max(0, total - buyers))
        ];
    }

    private static decimal CalcRate(decimal today, decimal yesterday)
        => yesterday == 0 ? (today > 0 ? 100m : 0m) : Math.Round((today - yesterday) * 100m / yesterday, 2);
}
