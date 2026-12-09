using Aether.Data.Entities;

namespace Aether.Modules.Member.Entities;

public sealed class ShopUserSign : TenantEntity
{
    public Guid UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Number { get; set; }
    public int Balance { get; set; }
    public DateOnly SignDate { get; set; }
}

public sealed class ShopUserRecharge : TenantEntity
{
    public Guid UserId { get; set; }
    public string OrderId { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal GivePrice { get; set; }
    public string RechargeType { get; set; } = "routine";
    public bool Paid { get; set; }
    public DateTimeOffset? PayTime { get; set; }
}

public sealed class ShopUserExtract : TenantEntity
{
    public Guid UserId { get; set; }
    public string RealName { get; set; } = string.Empty;
    public string ExtractType { get; set; } = "bank"; // bank, alipay, weixin
    public string BankCode { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string AlipayCode { get; set; } = string.Empty;
    public string Wechat { get; set; } = string.Empty;
    public decimal ExtractPrice { get; set; }
    public string Mark { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public int Status { get; set; } // 0=审核中, 1=已提现, -1=未通过
}

public sealed class ShopUserBrokerageRecord : TenantEntity
{
    public Guid UserId { get; set; }
    public string LinkId { get; set; } = string.Empty;
    public string LinkType { get; set; } = "order"; // order, extract, transfer
    public int Type { get; set; } = 1; // 1=增加, 2=扣减
    public string Title { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal Balance { get; set; }
    public string Mark { get; set; } = string.Empty;
    public int Status { get; set; } = 1; // 1=有效, 2=冻结
}
