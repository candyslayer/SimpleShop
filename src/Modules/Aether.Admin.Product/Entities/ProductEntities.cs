using Aether.Data.Entities;

namespace Aether.Modules.Product.Entities;

public sealed class StoreCategory : TenantEntity
{
    public Guid? ParentId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Type { get; set; } = 1; // 1=product
    public string Url { get; set; } = string.Empty;
    public string Extra { get; set; } = string.Empty;
    public bool Status { get; set; } = true;
    public int Sort { get; set; }
}

public sealed class StoreProduct : TenantEntity
{
    public string Image { get; set; } = string.Empty;
    public string SliderImage { get; set; } = "[]";
    public string StoreName { get; set; } = string.Empty;
    public string StoreInfo { get; set; } = string.Empty;
    public string Keyword { get; set; } = string.Empty;
    public string BarCode { get; set; } = string.Empty;
    public Guid CategoryId { get; set; }
    public decimal Price { get; set; }
    public decimal VipPrice { get; set; }
    public decimal OtPrice { get; set; }
    public decimal Postage { get; set; }
    public string UnitName { get; set; } = "件";
    public int Sort { get; set; }
    public int Sales { get; set; }
    public int Stock { get; set; }
    public bool IsShow { get; set; } = true;
    public bool IsHot { get; set; }
    public bool IsBenefit { get; set; }
    public bool IsBest { get; set; }
    public bool IsNew { get; set; }
    public bool IsPostage { get; set; }
    public bool IsDel { get; set; }
    public int GiveIntegral { get; set; }
    public decimal Cost { get; set; }
    public bool IsGood { get; set; }
    public int Ficti { get; set; }
    public int Browse { get; set; }
    public string VideoLink { get; set; } = string.Empty;
    public int SpecType { get; set; } // 0=single, 1=multi
    public string Description { get; set; } = string.Empty;
}

public sealed class StoreProductAttr : TenantEntity
{
    public Guid ProductId { get; set; }
    public string AttrName { get; set; } = string.Empty;
    public string AttrValues { get; set; } = string.Empty;
    public int Type { get; set; }
}

public sealed class StoreProductAttrValue : TenantEntity
{
    public Guid ProductId { get; set; }
    public string Suk { get; set; } = string.Empty;
    public int Stock { get; set; }
    public int Sales { get; set; }
    public decimal Price { get; set; }
    public string Image { get; set; } = string.Empty;
    public string Unique { get; set; } = string.Empty;
    public decimal Cost { get; set; }
    public string BarCode { get; set; } = string.Empty;
    public decimal OtPrice { get; set; }
    public decimal Weight { get; set; }
    public decimal Volume { get; set; }
    public int Type { get; set; }
    public bool IsDel { get; set; }
}

public sealed class StoreProductReply : TenantEntity
{
    public Guid UserId { get; set; }
    public Guid OrderId { get; set; }
    public string Unique { get; set; } = string.Empty;
    public Guid ProductId { get; set; }
    public string ReplyType { get; set; } = "product";
    public int ProductScore { get; set; } = 5;
    public int ServiceScore { get; set; } = 5;
    public string Comment { get; set; } = string.Empty;
    public string Pics { get; set; } = "[]";
    public string? MerchantReplyContent { get; set; }
    public DateTimeOffset? MerchantReplyTime { get; set; }
    public bool IsDel { get; set; }
    public bool IsReply { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
}

public sealed class StoreProductRelation : TenantEntity
{
    public Guid UserId { get; set; }
    public Guid ProductId { get; set; }
    public string Type { get; set; } = "collect"; // collect, like
    public string Category { get; set; } = "store"; // store, product_seckill
}

public sealed class StoreCart : TenantEntity
{
    public Guid UserId { get; set; }
    public string Type { get; set; } = "product";
    public Guid ProductId { get; set; }
    public string ProductAttrUnique { get; set; } = string.Empty;
    public int CartNum { get; set; } = 1;
    public bool IsNew { get; set; }
    public bool Status { get; set; } = true;
}
