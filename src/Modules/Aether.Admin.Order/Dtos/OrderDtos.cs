using Aether.Modules.Marketing.Dtos;
using Aether.Modules.Member.Dtos;

namespace Aether.Modules.Order.Dtos;

public sealed record OrderConfirmItemDto(
    Guid CartId,
    Guid ProductId,
    string ProductName,
    string Image,
    string Sku,
    string Unique,
    decimal Price,
    decimal VipPrice,
    decimal Postage,
    bool IsPostage,
    int GiveIntegral,
    int PayNum);

public sealed record OrderConfirmResponse(
    string PreOrderNo,
    List<OrderConfirmItemDto> OrderInfo,
    UserAddressDto? Address,
    List<CouponUserDto> UsableCoupons,
    decimal ProTotalFee,
    decimal FreightFee,
    decimal PayFee,
    int UserIntegral);

public sealed record OrderComputedRequest(
    Guid? AddressId,
    Guid? CouponId,
    string? PayType,
    int ShippingType = 1,
    bool UseIntegral = false);

public sealed record OrderComputedResponse(
    decimal ProTotalFee,
    decimal FreightFee,
    decimal CouponFee,
    decimal DeductionFee,
    decimal PayFee,
    int UsedIntegral);

public sealed record OrderCreateRequest(
    Guid? AddressId,
    Guid? CouponId,
    string? Mark,
    string? PayType,
    string? Phone,
    string? RealName,
    int ShippingType = 1,
    bool UseIntegral = false,
    bool IsNew = false,
    string? From = null);

public sealed record OrderCreateResponse(Guid OrderId, string OrderNo);

public sealed record OrderPayRequest(string Uni, string Paytype, string? From, string? OpenId = null);

public sealed record OrderPayResponse(
    bool Status,
    string PayType,
    string OrderNo,
    string Message,
    bool Paid = false,
    string? PrepayId = null,
    string? CodeUrl = null,
    string? MwebUrl = null,
    Dictionary<string, string>? PayParams = null);

public sealed record OrderDataResponse(
    int UnPaidCount,
    int UnShippedCount,
    int ReceivedCount,
    int EvaluatedCount,
    int CompleteCount,
    int RefundCount);

public sealed record OrderItemDto(
    Guid ProductId,
    string ProductName,
    string Image,
    string Sku,
    string Unique,
    decimal Price,
    int PayNum,
    bool IsReply);

public sealed record OrderListItemDto(
    Guid Id,
    string OrderNo,
    decimal PayPrice,
    int TotalNum,
    bool Paid,
    int Status,
    int RefundStatus,
    string OrderStatusMsg,
    DateTimeOffset CreatedAt,
    List<OrderItemDto> OrderInfoList);

public sealed record OrderDetailDto(
    Guid Id,
    string OrderNo,
    string RealName,
    string UserPhone,
    string UserAddress,
    decimal FreightPrice,
    int TotalNum,
    decimal ProTotalPrice,
    decimal PayPrice,
    decimal CouponPrice,
    decimal DeductionPrice,
    bool Paid,
    DateTimeOffset? PayTime,
    string PayType,
    int Status,
    int RefundStatus,
    string? DeliveryName,
    string? DeliveryId,
    string Mark,
    DateTimeOffset CreatedAt,
    List<OrderItemDto> OrderInfoList);

public sealed record ExpressTraceDto(string Time, string Status);
public sealed record OrderExpressDto(string OrderNo, string DeliveryName, string DeliveryId, List<ExpressTraceDto> List);

public sealed record OrderCommentRequest(
    Guid Oid,
    Guid ProductId,
    string? Unique,
    int ProductScore,
    int ServiceScore,
    string Comment,
    string? Pics);

public sealed record GetOrderProductRequest(Guid OrderId, string? Uni);
public sealed record OrderProductReplyInfoDto(Guid OrderId, Guid ProductId, string ProductName, string Image, string Sku, string Unique, decimal Price, int PayNum);

public sealed record OrderAgainRequest(string Nui);
public sealed record OrderAgainResponse(string CartIds);

public sealed record OrderRefundRequest(Guid Id, string Text, string? RefundReasonWapExplain, string? RefundReasonWapImg);
public sealed record OrderRefundVerifyRequest(string Uni, string? Text, string? RefundReasonWapExplain, string? RefundReasonWapImg);
public sealed record OrderRefundVerifyResponse(string OrderNo, decimal RefundPrice, List<OrderItemDto> ProductList);
