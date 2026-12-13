using Aether.Data.Entities;

namespace Aether.Modules.Marketing.Entities;

public sealed class StoreSeckillManger : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public int StartTime { get; set; } // 0-23
    public int EndTime { get; set; }   // 0-23
    public string Img { get; set; } = string.Empty;
    public string SilderImgs { get; set; } = string.Empty;
    public int Sort { get; set; }
    public bool Status { get; set; } = true;
    public bool IsDel { get; set; }
}

public sealed class StoreSeckill : TenantEntity
{
    public Guid ProductId { get; set; }
    public Guid TimeId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;
    public string Images { get; set; } = "[]";
    public decimal Price { get; set; }
    public decimal OtPrice { get; set; }
    public decimal Cost { get; set; }
    public int Stock { get; set; }
    public int Sales { get; set; }
    public int Quota { get; set; }
    public int Num { get; set; } = 1;
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset StopTime { get; set; }
    public bool Status { get; set; } = true;
    public int Sort { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsDel { get; set; }
}

public sealed class StoreCombination : TenantEntity
{
    public Guid ProductId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;
    public string Images { get; set; } = "[]";
    public decimal Price { get; set; }
    public decimal OtPrice { get; set; }
    public decimal Cost { get; set; }
    public int Stock { get; set; }
    public int Sales { get; set; }
    public int People { get; set; } = 2;
    public int EffectiveTime { get; set; } = 24;
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset StopTime { get; set; }
    public bool IsHost { get; set; }
    public bool IsShow { get; set; } = true;
    public bool IsDel { get; set; }
    public int Sort { get; set; }
    public string Description { get; set; } = string.Empty;
}

public sealed class StorePink : TenantEntity
{
    public Guid Cid { get; set; }
    public Guid Uid { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public string OrderId { get; set; } = string.Empty;
    public int TotalNum { get; set; } = 1;
    public decimal TotalPrice { get; set; }
    public int People { get; set; } = 2;
    public Guid KId { get; set; }
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset StopTime { get; set; }
    public int Status { get; set; } = 1; // 1=ongoing, 2=completed, 3=cancelled
    public bool IsRefund { get; set; }
}

public sealed class StoreBargain : TenantEntity
{
    public Guid ProductId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Info { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;
    public string Images { get; set; } = "[]";
    public decimal Price { get; set; }
    public decimal MinPrice { get; set; }
    public decimal BargainMaxPrice { get; set; }
    public decimal BargainMinPrice { get; set; }
    public int BargainNum { get; set; } = 5;
    public int Stock { get; set; }
    public int Sales { get; set; }
    public DateTimeOffset StartTime { get; set; }
    public DateTimeOffset StopTime { get; set; }
    public bool Status { get; set; } = true;
    public int Sort { get; set; }
    public string Rule { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsDel { get; set; }
}

public sealed class StoreBargainUser : TenantEntity
{
    public Guid BargainId { get; set; }
    public Guid Uid { get; set; }
    public decimal BargainPrice { get; set; }
    public decimal BargainPriceMin { get; set; }
    public decimal Price { get; set; } // amount cut so far
    public int Status { get; set; } = 1; // 1=ongoing, 2=failed, 3=success
}

public sealed class StoreBargainUserHelp : TenantEntity
{
    public Guid BargainId { get; set; }
    public Guid BargainUserId { get; set; }
    public Guid Uid { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
