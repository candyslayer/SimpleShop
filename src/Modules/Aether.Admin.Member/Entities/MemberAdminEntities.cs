using Aether.Data.Configurations;
using Aether.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Member.Entities;

public sealed class ShopUserGroup : TenantEntity
{
    public string GroupName { get; set; } = string.Empty;
}

public sealed class ShopUserTag : TenantEntity
{
    public string Name { get; set; } = string.Empty;
}

public sealed class ShopUserGroupConfiguration : IEntityTypeConfiguration<ShopUserGroup>
{
    public void Configure(EntityTypeBuilder<ShopUserGroup> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_group");
        b.Property(x => x.GroupName).HasColumnName("group_name").HasMaxLength(64);
        b.HasIndex(x => new { x.TenantId, x.GroupName });
    }
}

public sealed class ShopUserTagConfiguration : IEntityTypeConfiguration<ShopUserTag>
{
    public void Configure(EntityTypeBuilder<ShopUserTag> b)
    {
        BaseEntityConfiguration.Base(b, "shop_user_tag");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(64);
        b.HasIndex(x => new { x.TenantId, x.Name });
    }
}
