using Aether.Data.Configurations;
using Aether.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Content.Entities;

public sealed class ShopAttachment : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string AttDir { get; set; } = string.Empty;
    public string SattDir { get; set; } = string.Empty;
    public long AttSize { get; set; }
    public string AttType { get; set; } = string.Empty;
    public Guid? Pid { get; set; }
    public int ImageType { get; set; } = 1;
}

public sealed class ShopStoreStaff : TenantEntity
{
    public Guid UserId { get; set; }
    public Guid StoreId { get; set; }
    public string StaffName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public bool VerifyStatus { get; set; } = true;
    public bool Status { get; set; } = true;
}

public sealed class ShopShippingTemplate : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; } = 1; // 1=按件数, 2=按重量, 3=按体积
    public bool Appoint { get; set; }
    public int Sort { get; set; }
}

public sealed class ShopShippingTemplateRegion : TenantEntity
{
    public Guid TempId { get; set; }
    public int CityId { get; set; }
    public decimal First { get; set; }
    public decimal FirstPrice { get; set; }
    public decimal Renewal { get; set; }
    public decimal RenewalPrice { get; set; }
    public int Type { get; set; } = 1;
    public string Title { get; set; } = string.Empty;
}

public sealed class ShopShippingTemplateFree : TenantEntity
{
    public Guid TempId { get; set; }
    public int CityId { get; set; }
    public int Number { get; set; }
    public decimal Price { get; set; }
    public int Type { get; set; } = 1;
    public string Title { get; set; } = string.Empty;
}

public sealed class ShopAttachmentConfiguration : IEntityTypeConfiguration<ShopAttachment>
{
    public void Configure(EntityTypeBuilder<ShopAttachment> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_attachment");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        b.Property(x => x.AttDir).HasColumnName("att_dir").HasMaxLength(512);
        b.Property(x => x.SattDir).HasColumnName("satt_dir").HasMaxLength(512);
        b.Property(x => x.AttSize).HasColumnName("att_size");
        b.Property(x => x.AttType).HasColumnName("att_type").HasMaxLength(64);
        b.Property(x => x.Pid).HasColumnName("pid");
        b.Property(x => x.ImageType).HasColumnName("image_type");
        b.HasIndex(x => new { x.TenantId, x.Pid });
    }
}

public sealed class ShopStoreStaffConfiguration : IEntityTypeConfiguration<ShopStoreStaff>
{
    public void Configure(EntityTypeBuilder<ShopStoreStaff> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_store_staff");
        b.Property(x => x.UserId).HasColumnName("user_id");
        b.Property(x => x.StoreId).HasColumnName("store_id");
        b.Property(x => x.StaffName).HasColumnName("staff_name").HasMaxLength(64);
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
        b.Property(x => x.Avatar).HasColumnName("avatar").HasMaxLength(512);
        b.Property(x => x.VerifyStatus).HasColumnName("verify_status");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.StoreId });
    }
}

public sealed class ShopShippingTemplateConfiguration : IEntityTypeConfiguration<ShopShippingTemplate>
{
    public void Configure(EntityTypeBuilder<ShopShippingTemplate> b)
    {
        BaseEntityConfiguration.Base(b, "shop_shipping_templates");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Appoint).HasColumnName("appoint");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.HasIndex(x => new { x.TenantId, x.Sort });
    }
}

public sealed class ShopShippingTemplateRegionConfiguration : IEntityTypeConfiguration<ShopShippingTemplateRegion>
{
    public void Configure(EntityTypeBuilder<ShopShippingTemplateRegion> b)
    {
        BaseEntityConfiguration.Base(b, "shop_shipping_templates_region");
        b.Property(x => x.TempId).HasColumnName("temp_id");
        b.Property(x => x.CityId).HasColumnName("city_id");
        b.Property(x => x.First).HasColumnName("first").HasPrecision(18, 2);
        b.Property(x => x.FirstPrice).HasColumnName("first_price").HasPrecision(18, 2);
        b.Property(x => x.Renewal).HasColumnName("renewal").HasPrecision(18, 2);
        b.Property(x => x.RenewalPrice).HasColumnName("renewal_price").HasPrecision(18, 2);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(256);
        b.HasIndex(x => new { x.TenantId, x.TempId });
    }
}

public sealed class ShopShippingTemplateFreeConfiguration : IEntityTypeConfiguration<ShopShippingTemplateFree>
{
    public void Configure(EntityTypeBuilder<ShopShippingTemplateFree> b)
    {
        BaseEntityConfiguration.Base(b, "shop_shipping_templates_free");
        b.Property(x => x.TempId).HasColumnName("temp_id");
        b.Property(x => x.CityId).HasColumnName("city_id");
        b.Property(x => x.Number).HasColumnName("number");
        b.Property(x => x.Price).HasColumnName("price").HasPrecision(18, 2);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(256);
        b.HasIndex(x => new { x.TenantId, x.TempId });
    }
}
