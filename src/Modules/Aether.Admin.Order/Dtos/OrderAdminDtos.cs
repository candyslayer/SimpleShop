namespace Aether.Modules.Order.Dtos;

public sealed record AdminOrderListItemDto(
    Guid Id,
    string OrderNo,
    Guid UserId,
    string RealName,
    string UserPhone,
    decimal PayPrice,
    bool Paid,
    string PayType,
    int Status,
    int RefundStatus,
    string? DeliveryName,
    string? DeliveryId,
    string Mark,
    DateTimeOffset CreatedAt,
    List<OrderItemDto> ProductList);

public sealed record AdminOrderUpdateRequest(decimal? PayPrice, decimal? TotalPostage);
public sealed record AdminOrderStatusDto(Guid Id, Guid OrderId, string ChangeType, string ChangeMessage, DateTimeOffset CreatedAt);

public sealed record HomeMetricDto(decimal Today, decimal Yesterday, decimal GrowthRate, decimal Total);
public sealed record HomeChartPointDto(string Label, decimal Value, int Count);
