using Aether.Framework.Permissions;

namespace Aether.Modules.Marketing.Permissions;

public static class MarketingAdminPermissions
{
    public const string CouponQuery = "shop:coupon:query";
    public const string CouponManage = "shop:coupon:manage";

    public static readonly string[] All = [CouponQuery, CouponManage];
}

public sealed class MarketingAdminPermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => MarketingAdminPermissions.All;
}
