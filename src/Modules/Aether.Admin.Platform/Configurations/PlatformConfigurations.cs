using Aether.Data.Abstractions;
using Aether.Data.Configurations;
using Aether.Modules.Platform.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Platform.Configurations;

public sealed class ShopConfigConfiguration : IEntityTypeConfiguration<ShopConfig>
{
    public void Configure(EntityTypeBuilder<ShopConfig> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_config");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.FormId).HasColumnName("form_id");
        b.Property(x => x.Value).HasColumnName("value").HasMaxLength(2048);
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique();
    }
}

public sealed class ShopFormTempConfiguration : IEntityTypeConfiguration<ShopFormTemp>
{
    public void Configure(EntityTypeBuilder<ShopFormTemp> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_form_temp");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        b.Property(x => x.Info).HasColumnName("info").HasMaxLength(256);
        b.Property(x => x.Content).HasColumnName("content");
        b.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class ShopGroupConfiguration : IEntityTypeConfiguration<ShopGroup>
{
    public void Configure(EntityTypeBuilder<ShopGroup> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_group");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        b.Property(x => x.Info).HasColumnName("info").HasMaxLength(256);
        b.Property(x => x.FormId).HasColumnName("form_id");
        b.HasIndex(x => new { x.TenantId, x.Name });
    }
}

public sealed class ShopGroupDataConfiguration : IEntityTypeConfiguration<ShopGroupData>
{
    public void Configure(EntityTypeBuilder<ShopGroupData> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_group_data");
        b.Property(x => x.Gid).HasColumnName("gid");
        b.Property(x => x.Value).HasColumnName("value");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Gid });
    }
}

public sealed class ShopNotificationConfiguration : IEntityTypeConfiguration<ShopNotification>
{
    public void Configure(EntityTypeBuilder<ShopNotification> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_notification");
        b.Property(x => x.Mark).HasColumnName("mark").HasMaxLength(64);
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Content).HasColumnName("content").HasMaxLength(1024);
        b.Property(x => x.Type).HasColumnName("type");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Mark });
    }
}

public sealed class ShopWechatRecordConfiguration : IEntityTypeConfiguration<ShopWechatRecord>
{
    public void Configure(EntityTypeBuilder<ShopWechatRecord> b)
    {
        BaseEntityConfiguration.Base(b, "shop_wechat_record");
        b.Property(x => x.Category).HasColumnName("category").HasMaxLength(64);
        b.Property(x => x.KeyName).HasColumnName("key_name").HasMaxLength(128);
        b.Property(x => x.Title).HasColumnName("title").HasMaxLength(128);
        b.Property(x => x.Content).HasColumnName("content");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Category, x.KeyName });
    }
}

public sealed class ShopSmsRecordConfiguration : IEntityTypeConfiguration<ShopSmsRecord>
{
    public void Configure(EntityTypeBuilder<ShopSmsRecord> b)
    {
        BaseEntityConfiguration.Base(b, "shop_sms_record");
        b.Property(x => x.Phone).HasColumnName("phone").HasMaxLength(32);
        b.Property(x => x.Content).HasColumnName("content").HasMaxLength(512);
        b.Property(x => x.TemplateId).HasColumnName("template_id").HasMaxLength(64);
        b.Property(x => x.ResultCode).HasColumnName("result_code");
        b.Property(x => x.Memo).HasColumnName("memo").HasMaxLength(256);
        b.HasIndex(x => new { x.TenantId, x.CreatedAt });
    }
}

public sealed class PlatformEntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b)
    {
        b.ApplyConfiguration(new ShopConfigConfiguration());
        b.ApplyConfiguration(new ShopFormTempConfiguration());
        b.ApplyConfiguration(new ShopGroupConfiguration());
        b.ApplyConfiguration(new ShopGroupDataConfiguration());
        b.ApplyConfiguration(new ShopNotificationConfiguration());
        b.ApplyConfiguration(new ShopWechatRecordConfiguration());
        b.ApplyConfiguration(new ShopSmsRecordConfiguration());
    }
}
