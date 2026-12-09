using Aether.Data.Abstractions;
using Aether.Data.Configurations;
using Aether.Modules.Product.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Product.Configurations;

public sealed class StoreCategoryConfiguration : IEntityTypeConfiguration<StoreCategory>
{
    public void Configure(EntityTypeBuilder<StoreCategory> b)
    {
        BaseEntityConfiguration.Base(b, "shop_category");
        b.Property(x => x.ParentId).HasColumnName("parent_id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(64);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Url).HasColumnName("url").HasMaxLength(256);
        b.Property(x => x.Extra).HasColumnName("extra").HasMaxLength(1024);
        b.Property(x => x.Status).HasColumnName("status");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.HasIndex(x => new { x.TenantId, x.Type, x.Status, x.Sort });
    }
}

public sealed class StoreProductConfiguration : IEntityTypeConfiguration<StoreProduct>
{
    public void Configure(EntityTypeBuilder<StoreProduct> b)
    {
        BaseEntityConfiguration.Base(b, "shop_product");
        b.Property(x => x.Image).HasColumnName("image").HasMaxLength(256);
        b.Property(x => x.SliderImage).HasColumnName("slider_image").HasMaxLength(2048);
        b.Property(x => x.StoreName).HasColumnName("store_name").HasMaxLength(128);
        b.Property(x => x.StoreInfo).HasColumnName("store_info").HasMaxLength(256);
        b.Property(x => x.Keyword).HasColumnName("keyword").HasMaxLength(256);
        b.Property(x => x.BarCode).HasColumnName("bar_code").HasMaxLength(32);
        b.Property(x => x.CategoryId).HasColumnName("category_id");
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.VipPrice).HasColumnName("vip_price").HasPrecision(18, 2);
        b.Property(x => x.OtPrice).HasColumnName("ot_price").HasPrecision(18, 2);
        b.Property(x => x.Postage).HasColumnName("postage").HasPrecision(18, 2);
        b.Property(x => x.UnitName).HasColumnName("unit_name").HasMaxLength(32);
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Sales).HasColumnName("sales");
        b.Property(x => x.Stock).HasColumnName("stock");
        b.Property(x => x.IsShow).HasColumnName("is_show");
        b.Property(x => x.IsHot).HasColumnName("is_hot");
        b.Property(x => x.IsBenefit).HasColumnName("is_benefit");
        b.Property(x => x.IsBest).HasColumnName("is_best");
        b.Property(x => x.IsNew).HasColumnName("is_new");
        b.Property(x => x.IsPostage).HasColumnName("is_postage");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.Property(x => x.GiveIntegral).HasColumnName("give_integral");
        b.Property(x => x.Cost).HasColumnName("cost").HasPrecision(18, 2);
        b.Property(x => x.IsGood).HasColumnName("is_good");
        b.Property(x => x.Ficti).HasColumnName("ficti");
        b.Property(x => x.Browse).HasColumnName("browse");
        b.Property(x => x.VideoLink).HasColumnName("video_link").HasMaxLength(256);
        b.Property(x => x.SpecType).HasColumnName("spec_type");
        b.Property(x => x.Description).HasColumnName("description");
        b.HasIndex(x => new { x.TenantId, x.IsShow, x.IsDel, x.CategoryId });
    }
}

public sealed class StoreProductAttrConfiguration : IEntityTypeConfiguration<StoreProductAttr>
{
    public void Configure(EntityTypeBuilder<StoreProductAttr> b)
    {
        BaseEntityConfiguration.Base(b, "shop_product_attr");
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.AttrName).HasColumnName("attr_name").HasMaxLength(64);
        b.Property(x => x.AttrValues).HasColumnName("attr_values").HasMaxLength(512);
        b.Property(x => x.Type).HasColumnName("type");
        b.HasIndex(x => new { x.TenantId, x.ProductId });
    }
}

public sealed class StoreProductAttrValueConfiguration : IEntityTypeConfiguration<StoreProductAttrValue>
{
    public void Configure(EntityTypeBuilder<StoreProductAttrValue> b)
    {
        BaseEntityConfiguration.Base(b, "shop_product_attr_value");
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.Suk).HasColumnName("suk").HasMaxLength(128);
        b.Property(x => x.Stock).HasColumnName("stock");
        b.Property(x => x.Sales).HasColumnName("sales");
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.Image).HasColumnName("image").HasMaxLength(256);
        b.Property(x => x.Unique).HasColumnName("unique_key").HasMaxLength(64);
        b.Property(x => x.Cost).HasColumnName("cost").HasPrecision(18, 2);
        b.Property(x => x.BarCode).HasColumnName("bar_code").HasMaxLength(32);
        b.Property(x => x.OtPrice).HasColumnName("ot_price").HasPrecision(18, 2);
        b.Property(x => x.Weight).HasColumnName("weight").HasPrecision(18, 2);
        b.Property(x => x.Volume).HasColumnName("volume").HasPrecision(18, 2);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.Unique });
    }
}

public sealed class StoreProductReplyConfiguration : IEntityTypeConfiguration<StoreProductReply>
{
    public void Configure(EntityTypeBuilder<StoreProductReply> b)
    {
        BaseEntityConfiguration.Base(b, "shop_product_reply");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.OrderId).HasColumnName("order_id");
        b.Property(x => x.Unique).HasColumnName("unique_key").HasMaxLength(64);
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.ReplyType).HasColumnName("reply_type").HasMaxLength(32);
        b.Property(x => x.ProductScore).HasColumnName("product_score");
        b.Property(x => x.ServiceScore).HasColumnName("service_score");
        b.Property(x => x.Comment).HasColumnName("comment").HasMaxLength(512);
        b.Property(x => x.Pics).HasColumnName("pics").HasMaxLength(2048);
        b.Property(x => x.MerchantReplyContent).HasColumnName("merchant_reply_content").HasMaxLength(512);
        b.Property(x => x.MerchantReplyTime).HasColumnName("merchant_reply_time");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.Property(x => x.IsReply).HasColumnName("is_reply");
        b.Property(x => x.Nickname).HasColumnName("nickname").HasMaxLength(64);
        b.Property(x => x.Avatar).HasColumnName("avatar").HasMaxLength(256);
        b.Property(x => x.Sku).HasColumnName("sku").HasMaxLength(128);
        b.HasIndex(x => new { x.TenantId, x.ProductId, x.IsDel, x.CreatedAt });
    }
}

public sealed class StoreProductRelationConfiguration : IEntityTypeConfiguration<StoreProductRelation>
{
    public void Configure(EntityTypeBuilder<StoreProductRelation> b)
    {
        BaseEntityConfiguration.Base(b, "shop_product_relation");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.Type).HasColumnName("type").HasMaxLength(32);
        b.Property(x => x.Category).HasColumnName("category").HasMaxLength(32);
        b.HasIndex(x => new { x.TenantId, x.UserId, x.ProductId, x.Type, x.Category }).IsUnique();
    }
}

public sealed class StoreCartConfiguration : IEntityTypeConfiguration<StoreCart>
{
    public void Configure(EntityTypeBuilder<StoreCart> b)
    {
        BaseEntityConfiguration.Base(b, "shop_cart");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Type).HasColumnName("type").HasMaxLength(32);
        b.Property(x => x.ProductId).HasColumnName("product_id");
        b.Property(x => x.ProductAttrUnique).HasColumnName("product_attr_unique").HasMaxLength(64);
        b.Property(x => x.CartNum).HasColumnName("cart_num");
        b.Property(x => x.IsNew).HasColumnName("is_new");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.UserId, x.IsNew, x.Status });
    }
}

public sealed class ProductEntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b)
    {
        b.ApplyConfiguration(new StoreCategoryConfiguration());
        b.ApplyConfiguration(new StoreProductConfiguration());
        b.ApplyConfiguration(new StoreProductAttrConfiguration());
        b.ApplyConfiguration(new StoreProductAttrValueConfiguration());
        b.ApplyConfiguration(new StoreProductReplyConfiguration());
        b.ApplyConfiguration(new StoreProductRelationConfiguration());
        b.ApplyConfiguration(new StoreCartConfiguration());
        b.ApplyConfiguration(new StoreProductRuleConfiguration());
    }
}
