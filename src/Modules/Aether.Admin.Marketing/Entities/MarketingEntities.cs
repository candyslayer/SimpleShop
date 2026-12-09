using Aether.Data.Entities;

namespace Aether.Modules.Marketing.Entities;

public sealed class StoreCoupon : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public decimal Money { get; set; }
    public bool IsLimited { get; set; }
    public int Total { get; set; }
    public int LastTotal { get; set; }
    public int UseType { get; set; } = 1; // 1=all, 2=product, 3=category
    public string PrimaryKey { get; set; } = string.Empty;
    public decimal MinPrice { get; set; }
    public DateTimeOffset ReceiveStartTime { get; set; }
    public DateTimeOffset? ReceiveEndTime { get; set; }
    public bool IsFixedTime { get; set; }
    public DateTimeOffset? UseStartTime { get; set; }
    public DateTimeOffset? UseEndTime { get; set; }
    public int Day { get; set; }
    public int Type { get; set; } = 1; // 1=manual, 2=new_user, 3=gift
    public int Sort { get; set; } = 1;
    public bool Status { get; set; } = true;
    public bool IsDel { get; set; }
}

public sealed class StoreCouponUser : TenantEntity
{
    public Guid CouponId { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Money { get; set; }
    public decimal MinPrice { get; set; }
    public string Type { get; set; } = "get";
    public int Status { get; set; } // 0=unused, 1=used, 2=expired
    public DateTimeOffset? StartTime { get; set; }
    public DateTimeOffset? EndTime { get; set; }
    public DateTimeOffset? UseTime { get; set; }
    public int UseType { get; set; } = 1;
    public string PrimaryKey { get; set; } = string.Empty;
}
