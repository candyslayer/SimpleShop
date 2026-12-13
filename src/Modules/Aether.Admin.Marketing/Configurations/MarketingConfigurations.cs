using Aether.Data.Abstractions;
using Aether.Data.Configurations;
using Aether.Modules.Marketing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Marketing.Configurations;

public sealed class StoreCouponConfiguration : IEntityTypeConfiguration<StoreCoupon>
{
    public void Configure(EntityTypeBuilder<StoreCoupon> b)
    {
        BaseEntityConfiguration.Base(b, "shop_coupon");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(64);
        b.Property(x => x.Money).HasColumnName("money").HasPrecision(18, 2);
        b.Property(x => x.IsLimited).HasColumnName("is_limited");
        b.Property(x => x.Total).HasColumnName("total");
        b.Property(x => x.LastTotal).HasColumnName("last_total");
        b.Property(x => x.UseType).HasColumnName("use_type");
        b.Property(x => x.PrimaryKey).HasColumnName("primary_key").HasMaxLength(255);
        b.Property(x => x.MinPrice).HasColumnName("min_price").HasPrecision(18, 2);
        b.Property(x => x.ReceiveStartTime).HasColumnName("receive_start_time");
        b.Property(x => x.ReceiveEndTime).HasColumnName("receive_end_time");
        b.Property(x => x.IsFixedTime).HasColumnName("is_fixed_time");
        b.Property(x => x.UseStartTime).HasColumnName("use_start_time");
        b.Property(x => x.UseEndTime).HasColumnName("use_end_time");
        b.Property(x => x.Day).HasColumnName("day");
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.HasIndex(x => new { x.TenantId, x.Status, x.IsDel });
    }
}

public sealed class StoreCouponUserConfiguration : IEntityTypeConfiguration<StoreCouponUser>
{
    public void Configure(EntityTypeBuilder<StoreCouponUser> b)
    {
        BaseEntityConfiguration.Base(b, "shop_coupon_user");
        b.Property(x => x.CouponId).HasColumnName("coupon_id");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(64);
        b.Property(x => x.Money).HasColumnName("money").HasPrecision(18, 2);
        b.Property(x => x.MinPrice).HasColumnName("min_price").HasPrecision(18, 2);
        b.Property(x => x.Type).HasColumnName("type").HasMaxLength(32);
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.StartTime).HasColumnName("start_time");
        b.Property(x => x.EndTime).HasColumnName("end_time");
        b.Property(x => x.UseTime).HasColumnName("use_time");
        b.Property(x => x.UseType).HasColumnName("use_type");
        b.Property(x => x.PrimaryKey).HasColumnName("primary_key").HasMaxLength(255);
        b.HasIndex(x => new { x.TenantId, x.UserId, x.Status });
    }
}

public sealed class MarketingEntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b)
    {
        b.ApplyConfiguration(new StoreCouponConfiguration());
        b.ApplyConfiguration(new StoreCouponUserConfiguration());
        b.ApplyConfiguration(new StoreSeckillMangerConfiguration());
        b.ApplyConfiguration(new StoreSeckillConfiguration());
        b.ApplyConfiguration(new StoreCombinationConfiguration());
        b.ApplyConfiguration(new StorePinkConfiguration());
        b.ApplyConfiguration(new StoreBargainConfiguration());
        b.ApplyConfiguration(new StoreBargainUserConfiguration());
        b.ApplyConfiguration(new StoreBargainUserHelpConfiguration());
    }
}
