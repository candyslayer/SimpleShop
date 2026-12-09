using Aether.Data.Entities;

namespace Aether.Modules.Content.Entities;

public sealed class ShopArticleCategory : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public int Sort { get; set; }
    public bool Status { get; set; } = true;
}

public sealed class ShopArticle : TenantEntity
{
    public Guid CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public string ImageInput { get; set; } = string.Empty;
    public string Synopsis { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public int Visit { get; set; }
    public int Sort { get; set; }
    public bool IsHot { get; set; }
    public bool IsBanner { get; set; }
    public bool Status { get; set; } = true;
}

public sealed class ShopCity : TenantEntity
{
    public int CityId { get; set; }
    public int ParentId { get; set; }
    public int Level { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AreaCode { get; set; } = string.Empty;
    public bool IsShow { get; set; } = true;
}

public sealed class ShopStore : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string Introduction { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string DetailedAddress { get; set; } = string.Empty;
    public string Image { get; set; } = string.Empty;
    public string Latitude { get; set; } = "0";
    public string Longitude { get; set; } = "0";
    public string DayTime { get; set; } = "09:00 - 21:00";
    public bool IsShow { get; set; } = true;
    public bool IsDel { get; set; }
}

public sealed class ShopExpress : TenantEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Sort { get; set; }
    public bool IsShow { get; set; } = true;
}

public sealed class ShopServiceStaff : TenantEntity
{
    public Guid? UserId { get; set; }
    public string Nickname { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public bool Online { get; set; } = true;
    public bool Status { get; set; } = true;
}

public sealed class ShopServiceMessage : TenantEntity
{
    public Guid FromUid { get; set; }
    public Guid ToUid { get; set; }
    public string Msn { get; set; } = string.Empty;
    public int MsnType { get; set; } = 1; // 1=text, 2=image
}
