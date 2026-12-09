using Aether.Data.Entities;

namespace Aether.Modules.Order.Entities;

public sealed class StoreOrder : TenantEntity
{
    public string OrderNo { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string RealName { get; set; } = string.Empty;
    public string UserPhone { get; set; } = string.Empty;
    public string UserAddress { get; set; } = string.Empty;
    public decimal FreightPrice { get; set; }
    public int TotalNum { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal TotalPostage { get; set; }
    public decimal PayPrice { get; set; }
    public decimal PayPostage { get; set; }
    public decimal DeductionPrice { get; set; }
    public Guid? CouponId { get; set; }
    public decimal CouponPrice { get; set; }
    public bool Paid { get; set; }
    public DateTimeOffset? PayTime { get; set; }
    public string PayType { get; set; } = string.Empty;
    public int Status { get; set; } // 0=待发货, 1=待收货, 2=待评价, 3=已完成, -1=已取消
    public int RefundStatus { get; set; } // 0=未退款, 1=申请中, 2=已退款, 3=退款中
    public string? RefundReasonWapImg { get; set; }
    public string? RefundReasonWapExplain { get; set; }
    public string? RefundReasonWap { get; set; }
    public DateTimeOffset? RefundReasonTime { get; set; }
    public decimal RefundPrice { get; set; }
    public string? DeliveryName { get; set; }
    public string? DeliveryType { get; set; }
    public string? DeliveryId { get; set; }
    public string? DeliveryCode { get; set; }
    public int GainIntegral { get; set; }
    public int UseIntegral { get; set; }
    public string Mark { get; set; } = string.Empty;
    public bool IsDel { get; set; }
    public decimal Cost { get; set; }
    public int ShippingType { get; set; } = 1; // 1=express, 2=pickup
    public string VerifyCode { get; set; } = string.Empty;
    public decimal ProTotalPrice { get; set; }
}

public sealed class StoreOrderInfo : TenantEntity
{
    public Guid OrderId { get; set; }
    public string OrderNo { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string Unique { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int PayNum { get; set; }
    public int GiveIntegral { get; set; }
    public bool IsReply { get; set; }
    public decimal VipPrice { get; set; }
}

public sealed class StoreOrderStatus : TenantEntity
{
    public Guid OrderId { get; set; }
    public string ChangeType { get; set; } = string.Empty;
    public string ChangeMessage { get; set; } = string.Empty;
}
