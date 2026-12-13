using Aether.Data.Configurations;
using Aether.Modules.Marketing.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Marketing.Configurations;

public sealed class StoreSeckillMangerConfiguration : IEntityTypeConfiguration<StoreSeckillManger>
{
    public void Configure(EntityTypeBuilder<StoreSeckillManger> b)
    {
        BaseEntityConfiguration.Base(b, "shop_seckill_manger");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(64);
        b.Property(x => x.StartTime).HasColumnName("start_time");
        b.Property(x => x.EndTime).HasColumnName("end_time");
        b.Property(x => x.Img).HasColumnName("img").HasMaxLength(512);
        b.Property(x => x.SilderImgs).HasColumnName("silder_imgs").HasMaxLength(2000);
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.HasIndex(x => new { x.TenantId, x.Status, x.IsDel });
    }
}

public sealed class StoreSeckillConfiguration : IEntityTypeConfiguration<StoreSeckill>
{
    public void Configure(EntityTypeBuilder<StoreSeckill> b)
    {
        BaseEntityConfiguration.Base(b, "shop_seckill");
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.TimeId).HasColumnName("time_id");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Info).HasColumnName("info").HasMaxLength(255);
        b.Property(x => x.Image).HasColumnName("image").HasMaxLength(512);
        b.Property(x => x.Images).HasColumnName("images").HasMaxLength(2000);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.OtPrice).HasColumnName("ot_price").HasPrecision(18, 2);
        b.Property(x => x.Cost).HasColumnName("cost").HasPrecision(18, 2);
        b.Property(x => x.Stock).HasColumnName("stock");
        b.Property(x => x.Sales).HasColumnName("sales");
        b.Property(x => x.Quota).HasColumnName("quota");
        b.Property(x => x.Num).HasColumnName("num");
        b.Property(x => x.StartTime).HasColumnName("start_time");
        b.Property(x => x.StopTime).HasColumnName("stop_time");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Description).HasColumnName("description");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.HasIndex(x => new { x.TenantId, x.TimeId, x.Status, x.IsDel });
    }
}

public sealed class StoreCombinationConfiguration : IEntityTypeConfiguration<StoreCombination>
{
    public void Configure(EntityTypeBuilder<StoreCombination> b)
    {
        BaseEntityConfiguration.Base(b, "shop_combination");
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Info).HasColumnName("info").HasMaxLength(255);
        b.Property(x => x.Image).HasColumnName("image").HasMaxLength(512);
        b.Property(x => x.Images).HasColumnName("images").HasMaxLength(2000);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.OtPrice).HasColumnName("ot_price").HasPrecision(18, 2);
        b.Property(x => x.Cost).HasColumnName("cost").HasPrecision(18, 2);
        b.Property(x => x.Stock).HasColumnName("stock");
        b.Property(x => x.Sales).HasColumnName("sales");
        b.Property(x => x.People).HasColumnName("people");
        b.Property(x => x.EffectiveTime).HasColumnName("effective_time");
        b.Property(x => x.StartTime).HasColumnName("start_time");
        b.Property(x => x.StopTime).HasColumnName("stop_time");
        b.Property(x => x.IsHost).HasColumnName("is_host");
        b.Property(x => x.IsShow).HasColumnName("is_show");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Description).HasColumnName("description");
        b.HasIndex(x => new { x.TenantId, x.IsShow, x.IsDel });
    }
}

public sealed class StorePinkConfiguration : IEntityTypeConfiguration<StorePink>
{
    public void Configure(EntityTypeBuilder<StorePink> b)
    {
        BaseEntityConfiguration.Base(b, "shop_pink");
        b.Property(x => x.Cid).HasColumnName("cid");
        b.Property(x => x.Uid).HasColumnName("uid");
        b.Property(x => x.Nickname).HasColumnName("nickname").HasMaxLength(64);
        b.Property(x => x.Avatar).HasColumnName("avatar").HasMaxLength(512);
        b.Property(x => x.OrderId).HasColumnName("order_id").HasMaxLength(64);
        b.Property(x => x.TotalNum).HasColumnName("total_num");
        b.Property(x => x.TotalPrice).HasColumnName("total_price").HasPrecision(18, 2);
        b.Property(x => x.People).HasColumnName("people");
        b.Property(x => x.KId).HasColumnName("k_id");
        b.Property(x => x.StartTime).HasColumnName("start_time");
        b.Property(x => x.StopTime).HasColumnName("stop_time");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.IsRefund).HasColumnName("is_refund");
        b.HasIndex(x => new { x.TenantId, x.Cid, x.Status });
    }
}

public sealed class StoreBargainConfiguration : IEntityTypeConfiguration<StoreBargain>
{
    public void Configure(EntityTypeBuilder<StoreBargain> b)
    {
        BaseEntityConfiguration.Base(b, "shop_bargain");
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Info).HasColumnName("info").HasMaxLength(255);
        b.Property(x => x.Image).HasColumnName("image").HasMaxLength(512);
        b.Property(x => x.Images).HasColumnName("images").HasMaxLength(2000);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.MinPrice).HasColumnName("min_price").HasPrecision(18, 2);
        b.Property(x => x.BargainMaxPrice).HasColumnName("bargain_max_price").HasPrecision(18, 2);
        b.Property(x => x.BargainMinPrice).HasColumnName("bargain_min_price").HasPrecision(18, 2);
        b.Property(x => x.BargainNum).HasColumnName("bargain_num");
        b.Property(x => x.Stock).HasColumnName("stock");
        b.Property(x => x.Sales).HasColumnName("sales");
        b.Property(x => x.StartTime).HasColumnName("start_time");
        b.Property(x => x.StopTime).HasColumnName("stop_time");
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Rule).HasColumnName("rule");
        b.Property(x => x.Description).HasColumnName("description");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.HasIndex(x => new { x.TenantId, x.Status, x.IsDel });
    }
}

public sealed class StoreBargainUserConfiguration : IEntityTypeConfiguration<StoreBargainUser>
{
    public void Configure(EntityTypeBuilder<StoreBargainUser> b)
    {
        BaseEntityConfiguration.Base(b, "shop_bargain_user");
        b.Property(x => x.BargainId).HasColumnName("bargain_id");
        b.Property(x => x.Uid).HasColumnName("uid");
        b.Property(x => x.BargainPrice).HasColumnName("bargain_price").HasPrecision(18, 2);
        b.Property(x => x.BargainPriceMin).HasColumnName("bargain_price_min").HasPrecision(18, 2);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.BargainId, x.Uid });
    }
}

public sealed class StoreBargainUserHelpConfiguration : IEntityTypeConfiguration<StoreBargainUserHelp>
{
    public void Configure(EntityTypeBuilder<StoreBargainUserHelp> b)
    {
        BaseEntityConfiguration.Base(b, "shop_bargain_user_help");
        b.Property(x => x.BargainId).HasColumnName("bargain_id");
        b.Property(x => x.BargainUserId).HasColumnName("bargain_user_id");
        b.Property(x => x.Uid).HasColumnName("uid");
        b.Property(x => x.Nickname).HasColumnName("nickname").HasMaxLength(64);
        b.Property(x => x.Avatar).HasColumnName("avatar").HasMaxLength(512);
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.HasIndex(x => new { x.TenantId, x.BargainUserId });
    }
}
