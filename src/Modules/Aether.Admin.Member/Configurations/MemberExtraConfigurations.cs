using Aether.Data.Configurations;
using Aether.Modules.Member.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Member.Configurations;

public sealed class ShopUserSignConfiguration : IEntityTypeConfiguration<ShopUserSign>
{
    public void Configure(EntityTypeBuilder<ShopUserSign> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_sign");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Number).HasColumnName("number");
        b.Property(x => x.Balance).HasColumnName("balance");
        b.Property(x => x.SignDate).HasColumnName("sign_date");
        b.HasIndex(x => new { x.TenantId, x.UserId, x.SignDate }).IsUnique();
    }
}

public sealed class ShopUserRechargeConfiguration : IEntityTypeConfiguration<ShopUserRecharge>
{
    public void Configure(EntityTypeBuilder<ShopUserRecharge> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_recharge");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.OrderId).HasColumnName("order_id").HasMaxLength(64);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.GivePrice).HasColumnName("give_price").HasPrecision(18, 2);
        b.Property(x => x.RechargeType).HasColumnName("recharge_type").HasMaxLength(32);
        b.Property(x => x.Paid).HasColumnName("paid");
        b.Property(x => x.PayTime).HasColumnName("pay_time");
        b.HasIndex(x => new { x.TenantId, x.OrderId }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.UserId, x.CreatedAt });
    }
}

public sealed class ShopUserExtractConfiguration : IEntityTypeConfiguration<ShopUserExtract>
{
    public void Configure(EntityTypeBuilder<ShopUserExtract> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_extract");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.RealName).HasColumnName("real_name").HasMaxLength(64);
        b.Property(x => x.ExtractType).HasColumnName("extract_type").HasMaxLength(32);
        b.Property(x => x.BankCode).HasColumnName("bank_code").HasMaxLength(64);
        b.Property(x => x.BankName).HasColumnName("bank_name").HasMaxLength(128);
        b.Property(x => x.AlipayCode).HasColumnName("alipay_code").HasMaxLength(64);
        b.Property(x => x.Wechat).HasColumnName("wechat").HasMaxLength(64);
        b.Property(x => x.ExtractPrice).HasColumnName("extract_price").HasPrecision(18, 2);
        b.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(255);
        b.Property(x => x.Balance).HasColumnName("balance").HasPrecision(18, 2);
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.UserId, x.CreatedAt });
    }
}

public sealed class ShopUserBrokerageRecordConfiguration : IEntityTypeConfiguration<ShopUserBrokerageRecord>
{
    public void Configure(EntityTypeBuilder<ShopUserBrokerageRecord> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_brokerage_record");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.LinkId).HasColumnName("link_id").HasMaxLength(64);
        b.Property(x => x.LinkType).HasColumnName("link_type").HasMaxLength(32);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.Balance).HasColumnName("balance").HasPrecision(18, 2);
        b.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(255);
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.UserId, x.CreatedAt });
    }
}
