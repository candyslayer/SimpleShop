using Aether.Data.Abstractions;
using Aether.Data.Configurations;
using Aether.Modules.Inventory.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Inventory.Configurations;

public sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> b)
    {
        BaseEntityConfiguration.Base(b, "mod_inventory_item");
        b.Property(x => x.Sku).HasColumnName("sku").HasMaxLength(64);
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.Quantity).HasColumnName("quantity");
        b.Property(x => x.UnitPrice).HasColumnName("unit_price").HasPrecision(18, 2);
        b.Property(x => x.DeptId).HasColumnName("dept_id");
        b.Property(x => x.CreatedBy).HasColumnName("created_by");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique();
    }
}

public sealed class InventoryEntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b)
    {
        b.ApplyConfiguration(new InventoryItemConfiguration());
    }
}
