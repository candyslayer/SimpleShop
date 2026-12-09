using Aether.Data.Configurations;
using Aether.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Product.Entities;

public sealed class StoreProductRule : TenantEntity
{
    public string RuleName { get; set; } = string.Empty;
    public string RuleValue { get; set; } = "[]";
}

public sealed class StoreProductRuleConfiguration : IEntityTypeConfiguration<StoreProductRule>
{
    public void Configure(EntityTypeBuilder<StoreProductRule> b)
    {
        BaseEntityConfiguration.Base(b, "shop_product_rule");
        b.Property(x => x.RuleName).HasColumnName("rule_name").HasMaxLength(64);
        b.Property(x => x.RuleValue).HasColumnName("rule_value").HasMaxLength(4096);
        b.HasIndex(x => new { x.TenantId, x.RuleName });
    }
}
