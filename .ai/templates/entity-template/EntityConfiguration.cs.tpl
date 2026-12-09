using Aether.Data.Abstractions;
using Aether.Data.Configurations;
using Aether.Modules.__Module__.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.__Module__.Configurations;

public sealed class __Entity__Configuration : IEntityTypeConfiguration<__Entity__>
{
    public void Configure(EntityTypeBuilder<__Entity__> b)
    {
        BaseEntityConfiguration.Base(b, "__table_name__");
        b.Property(x => x.Code).HasColumnName("code").HasMaxLength(64);
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.DeptId).HasColumnName("dept_id");
        b.Property(x => x.CreatedBy).HasColumnName("created_by");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.DeptId });
    }
}

public sealed class __Module__EntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b)
    {
        b.ApplyConfiguration(new __Entity__Configuration());
    }
}
