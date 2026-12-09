using Aether.Data.Entities;

namespace Aether.Modules.Member.Entities;

public sealed class ShopUser : TenantEntity
{
    public string Account { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public Guid SecurityStamp { get; set; } = Guid.NewGuid();
    public string RealName { get; set; } = string.Empty;
    public string Birthday { get; set; } = string.Empty;
    public string CardId { get; set; } = string.Empty;
    public string Mark { get; set; } = string.Empty;
    public string GroupId { get; set; } = string.Empty;
    public string TagId { get; set; } = string.Empty;
    public string Nickname { get; set; } = string.Empty;
    public string Avatar { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string AddIp { get; set; } = string.Empty;
    public string LastIp { get; set; } = string.Empty;
    public decimal NowMoney { get; set; }
    public decimal BrokeragePrice { get; set; }
    public int Integral { get; set; }
    public int Experience { get; set; }
    public int SignNum { get; set; }
    public int Status { get; set; } = 1; // 1=normal, 0=disabled
    public int Level { get; set; }
    public Guid? SpreadUid { get; set; }
    public DateTimeOffset? SpreadTime { get; set; }
    public string UserType { get; set; } = "h5";
    public bool IsPromoter { get; set; }
    public int PayCount { get; set; }
    public int SpreadCount { get; set; }
    public string Addres { get; set; } = string.Empty;
    public string LoginType { get; set; } = "h5";
    public DateTimeOffset? LastLoginTime { get; set; }
    public int Sex { get; set; } = 1;
    public string Country { get; set; } = "CN";
    public bool IsLogoff { get; set; }
}

public sealed class ShopUserAddress : TenantEntity
{
    public Guid UserId { get; set; }
    public string RealName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Province { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int CityId { get; set; }
    public string District { get; set; } = string.Empty;
    public string Detail { get; set; } = string.Empty;
    public int PostCode { get; set; }
    public string Longitude { get; set; } = "0";
    public string Latitude { get; set; } = "0";
    public bool IsDefault { get; set; }
    public bool IsDel { get; set; }
}

public sealed class ShopUserLevel : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public int Experience { get; set; }
    public bool IsShow { get; set; } = true;
    public int Grade { get; set; }
    public int Discount { get; set; } = 100;
    public string Icon { get; set; } = string.Empty;
    public bool IsDel { get; set; }
}

public sealed class ShopUserIntegralRecord : TenantEntity
{
    public Guid UserId { get; set; }
    public string LinkId { get; set; } = string.Empty;
    public string LinkType { get; set; } = string.Empty;
    public int Type { get; set; } = 1; // 1=gain, 2=deduct
    public string Title { get; set; } = string.Empty;
    public int Integral { get; set; }
    public int Balance { get; set; }
    public string Mark { get; set; } = string.Empty;
    public int Status { get; set; } = 1;
}

public sealed class ShopUserExperienceRecord : TenantEntity
{
    public Guid UserId { get; set; }
    public string LinkId { get; set; } = string.Empty;
    public string LinkType { get; set; } = string.Empty;
    public int Type { get; set; } = 1;
    public string Title { get; set; } = string.Empty;
    public int Experience { get; set; }
    public int Balance { get; set; }
    public string Mark { get; set; } = string.Empty;
    public int Status { get; set; } = 1;
}

public sealed class ShopUserBill : TenantEntity
{
    public Guid UserId { get; set; }
    public string LinkId { get; set; } = string.Empty;
    public int Pm { get; set; } // 0=spend, 1=gain
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty; // now_money, integral, brokerage
    public string Type { get; set; } = string.Empty;
    public decimal Number { get; set; }
    public decimal Balance { get; set; }
    public string Mark { get; set; } = string.Empty;
    public int Status { get; set; } = 1;
}
