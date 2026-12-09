using Aether.Data.Abstractions;
using Aether.Data.Configurations;
using Aether.Modules.Order.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Order.Configurations;

public sealed class StoreOrderConfiguration : IEntityTypeConfiguration<StoreOrder>
{
    public void Configure(EntityTypeBuilder<StoreOrder> b)
    {
        BaseEntityConfiguration.Base(b, "shop_order");
        b.Property(x => x.OrderNo).HasColumnName("order_no").HasMaxLength(64);
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.RealName).HasColumnName("real_name").HasMaxLength(64);
        b.Property(x => x.UserPhone).HasColumnName("user_phone").HasMaxLength(32);
        b.Property(x => x.UserAddress).HasColumnName("user_address").HasMaxLength(256);
        b.Property(x => x.FreightPrice).HasColumnName("freight_price").HasPrecision(18, 2);
        b.Property(x => x.TotalNum).HasColumnName("total_num");
        b.Property(x => x.TotalPrice).HasColumnName("total_price").HasPrecision(18, 2);
        b.Property(x => x.TotalPostage).HasColumnName("total_postage").HasPrecision(18, 2);
        b.Property(x => x.PayPrice).HasColumnName("pay_price").HasPrecision(18, 2);
        b.Property(x => x.PayPostage).HasColumnName("pay_postage").HasPrecision(18, 2);
        b.Property(x => x.DeductionPrice).HasColumnName("deduction_price").HasPrecision(18, 2);
        b.Property(x => x.CouponId).HasColumnName("coupon_id");
        b.Property(x => x.CouponPrice).HasColumnName("coupon_price").HasPrecision(18, 2);
        b.Property(x => x.Paid).HasColumnName("paid");
        b.Property(x => x.PayTime).HasColumnName("pay_time");
        b.Property(x => x.PayType).HasColumnName("pay_type").HasMaxLength(32);
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.RefundStatus).HasColumnName("refund_status");
        b.Property(x => x.RefundReasonWapImg).HasColumnName("refund_reason_wap_img").HasMaxLength(2048);
        b.Property(x => x.RefundReasonWapExplain).HasColumnName("refund_reason_wap_explain").HasMaxLength(256);
        b.Property(x => x.RefundReasonWap).HasColumnName("refund_reason_wap").HasMaxLength(256);
        b.Property(x => x.RefundReasonTime).HasColumnName("refund_reason_time");
        b.Property(x => x.RefundPrice).HasColumnName("refund_price").HasPrecision(18, 2);
        b.Property(x => x.DeliveryName).HasColumnName("delivery_name").HasMaxLength(64);
        b.Property(x => x.DeliveryType).HasColumnName("delivery_type").HasMaxLength(32);
        b.Property(x => x.DeliveryId).HasColumnName("delivery_id").HasMaxLength(64);
        b.Property(x => x.DeliveryCode).HasColumnName("delivery_code").HasMaxLength(64);
        b.Property(x => x.GainIntegral).HasColumnName("gain_integral");
        b.Property(x => x.UseIntegral).HasColumnName("use_integral");
        b.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(512);
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.Property(x => x.Cost).HasColumnName("cost").HasPrecision(18, 2);
        b.Property(x => x.ShippingType).HasColumnName("shipping_type");
        b.Property(x => x.VerifyCode).HasColumnName("verify_code").HasMaxLength(32);
        b.Property(x => x.ProTotalPrice).HasColumnName("pro_total_price").HasPrecision(18, 2);
        b.HasIndex(x => new { x.TenantId, x.OrderNo }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.UserId, x.IsDel, x.Status });
    }
}

public sealed class StoreOrderInfoConfiguration : IEntityTypeConfiguration<StoreOrderInfo>
{
    public void Configure(EntityTypeBuilder<StoreOrderInfo> b)
    {
        BaseEntityConfiguration.Base(b, "shop_order_info");
        b.Property(x => x.OrderId).HasColumnName("order_id");
        b.Property(x => x.OrderNo).HasColumnName("order_no").HasMaxLength(64);
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.Unique).HasColumnName("unique_key").HasMaxLength(64);
        b.Property(x => x.ProductName).HasColumnName("product_name").HasMaxLength(128);
        b.Property(x => x.Image).HasColumnName("image").HasMaxLength(256);
        b.Property(x => x.Sku).HasColumnName("sku").HasMaxLength(128);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.PayNum).HasColumnName("pay_num");
        b.Property(x => x.GiveIntegral).HasColumnName("give_integral");
        b.Property(x => x.IsReply).HasColumnName("is_reply");
        b.Property(x => x.VipPrice).HasColumnName("vip_price").HasPrecision(18, 2);
        b.HasIndex(x => new { x.TenantId, x.OrderId });
    }
}

public sealed class StoreOrderStatusConfiguration : IEntityTypeConfiguration<StoreOrderStatus>
{
    public void Configure(EntityTypeBuilder<StoreOrderStatus> b)
    {
        BaseEntityConfiguration.Base(b, "shop_order_status");
        b.Property(x => x.OrderId).HasColumnName("order_id");
        b.Property(x => x.ChangeType).HasColumnName("change_type").HasMaxLength(64);
        b.Property(x => x.ChangeMessage).HasColumnName("change_message").HasMaxLength(256);
        b.HasIndex(x => new { x.TenantId, x.OrderId });
    }
}

public sealed class OrderEntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b)
    {
        b.ApplyConfiguration(new StoreOrderConfiguration());
        b.ApplyConfiguration(new StoreOrderInfoConfiguration());
        b.ApplyConfiguration(new StoreOrderStatusConfiguration());
    }
}
