using Aether.Data.Abstractions;
using Aether.Data.Configurations;
using Aether.Modules.Content.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Content.Configurations;

public sealed class ShopArticleCategoryConfiguration : IEntityTypeConfiguration<ShopArticleCategory>
{
    public void Configure(EntityTypeBuilder<ShopArticleCategory> b)
    {
        BaseEntityConfiguration.Base(b, "shop_article_category");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(64);
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Status, x.Sort });
    }
}

public sealed class ShopArticleConfiguration : IEntityTypeConfiguration<ShopArticle>
{
    public void Configure(EntityTypeBuilder<ShopArticle> b)
    {
        BaseEntityConfiguration.Base(b, "shop_article");
        b.Property(x => x.CategoryId).HasColumnName("category_id");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(256);
        b.Property(x => x.Author).HasColumnName("author").HasMaxLength(64);
        b.Property(x => x.ImageInput).HasColumnName("image_input").HasMaxLength(512);
        b.Property(x => x.Synopsis).HasColumnName("synopsis").HasMaxLength(512);
        b.Property(x => x.Content).HasColumnName("content");
        b.Property(x => x.Visit).HasColumnName("visit");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.IsHot).HasColumnName("is_hot");
        b.Property(x => x.IsBanner).HasColumnName("is_banner");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.CategoryId, x.Status });
    }
}

public sealed class ShopCityConfiguration : IEntityTypeConfiguration<ShopCity>
{
    public void Configure(EntityTypeBuilder<ShopCity> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_city");
        b.Property(x => x.CityId).HasColumnName("city_id");
        b.Property(x => x.ParentId).HasColumnName("parent_id");
        b.Property(x => x.Level).HasColumnName("level");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(64);
        b.Property(x => x.AreaCode).HasColumnName("area_code").HasMaxLength(32);
        b.Property(x => x.IsShow).HasColumnName("is_show");
        b.HasIndex(x => new { x.TenantId, x.ParentId, x.CityId });
    }
}

public sealed class ShopStoreConfiguration : IEntityTypeConfiguration<ShopStore>
{
    public void Configure(EntityTypeBuilder<ShopStore> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_store");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        b.Property(x => x.Introduction).HasColumnName("introduction").HasMaxLength(256);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
        b.Property(x => x.Address).HasColumnName("address").HasMaxLength(256);
        b.Property(x => x.DetailedAddress).HasColumnName("detailed_address").HasMaxLength(256);
        b.Property(x => x.Image).HasColumnName("image").HasMaxLength(512);
        b.Property(x => x.Latitude).HasColumnName("latitude").HasMaxLength(32);
        b.Property(x => x.Longitude).HasColumnName("longitude").HasMaxLength(32);
        b.Property(x => x.DayTime).HasColumnName("day_time").HasMaxLength(64);
        b.Property(x => x.IsShow).HasColumnName("is_show");
        b.Property(x => x.IsDel).HasColumnName("is_del");
        b.HasIndex(x => new { x.TenantId, x.IsShow, x.IsDel });
    }
}

public sealed class ShopExpressConfiguration : IEntityTypeConfiguration<ShopExpress>
{
    public void Configure(EntityTypeBuilder<ShopExpress> b)
    {
        BaseEntityConfiguration.Base(b, "shop_express");
        b.Property(x => x.Code).HasColumnName("code").HasMaxLength(64);
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(64);
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.IsShow).HasColumnName("is_show");
        b.HasIndex(x => new { x.TenantId, x.Code });
    }
}

public sealed class ShopServiceStaffConfiguration : IEntityTypeConfiguration<ShopServiceStaff>
{
    public void Configure(EntityTypeBuilder<ShopServiceStaff> b)
    {
        BaseEntityConfiguration.Base(b, "shop_service_staff");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.Nickname).HasColumnName("nickname").HasMaxLength(64);
        b.Property(x => x.Avatar).HasColumnName("avatar").HasMaxLength(512);
        b.Property(x => x.Online).HasColumnName("online");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Status });
    }
}

public sealed class ShopServiceMessageConfiguration : IEntityTypeConfiguration<ShopServiceMessage>
{
    public void Configure(EntityTypeBuilder<ShopServiceMessage> b)
    {
        BaseEntityConfiguration.Base(b, "shop_service_message");
        b.Property(x => x.FromUid).HasColumnName("from_uid");
        b.Property(x => x.ToUid).HasColumnName("to_uid");
        b.Property(x => x.Msn).HasColumnName("msn").HasMaxLength(1024);
        b.Property(x => x.MsnType).HasColumnName("msn_type");
        b.HasIndex(x => new { x.TenantId, x.FromUid, x.ToUid, x.CreatedAt });
    }
}

public sealed class ContentEntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b)
    {
        b.ApplyConfiguration(new ShopArticleCategoryConfiguration());
        b.ApplyConfiguration(new ShopArticleConfiguration());
        b.ApplyConfiguration(new ShopCityConfiguration());
        b.ApplyConfiguration(new ShopStoreConfiguration());
        b.ApplyConfiguration(new ShopExpressConfiguration());
        b.ApplyConfiguration(new ShopServiceStaffConfiguration());
        b.ApplyConfiguration(new ShopServiceMessageConfiguration());
        b.ApplyConfiguration(new ShopAttachmentConfiguration());
        b.ApplyConfiguration(new ShopStoreStaffConfiguration());
        b.ApplyConfiguration(new ShopShippingTemplateConfiguration());
        b.ApplyConfiguration(new ShopShippingTemplateRegionConfiguration());
        b.ApplyConfiguration(new ShopShippingTemplateFreeConfiguration());
    }
}
