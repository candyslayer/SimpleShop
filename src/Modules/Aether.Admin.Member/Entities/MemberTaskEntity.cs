using Aether.Data.Configurations;
using Aether.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aether.Modules.Member.Entities;

public sealed class ShopUserTask : TenantEntity
{
    public int LevelId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TaskType { get; set; } = string.Empty;
    public int Number { get; set; }
    public int Experience { get; set; }
    public bool IsShow { get; set; } = true;
    public bool IsMust { get; set; }
    public int Sort { get; set; }
    public string Illustrate { get; set; } = string.Empty;
}

public sealed class ShopUserTaskConfiguration : IEntityTypeConfiguration<ShopUserTask>
{
    public void Configure(EntityTypeBuilder<ShopUserTask> b)
    {
        BaseEntityConfiguration.Base(b, "shop_system_user_task");
        b.Property(x => x.LevelId).HasColumnName("level_id");
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(128);
        b.Property(x => x.TaskType).HasColumnName("task_type").HasMaxLength(64);
        b.Property(x => x.Number).HasColumnName("number");
        b.Property(x => x.Experience).HasColumnName("experience");
        b.Property(x => x.IsShow).HasColumnName("is_show");
        b.Property(x => x.IsMust).HasColumnName("is_must");
        b.Property(x => x.Sort).HasColumnName("sort");
        b.Property(x => x.Illustrate).HasColumnName("illustrate").HasMaxLength(256);
        b.HasIndex(x => new { x.TenantId, x.LevelId });
    }
}
