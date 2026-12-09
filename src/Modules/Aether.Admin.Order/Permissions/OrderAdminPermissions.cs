using Aether.Framework.Permissions;

namespace Aether.Modules.Order.Permissions;

public static class OrderAdminPermissions
{
    public const string OrderQuery = "shop:order:query";
    public const string OrderManage = "shop:order:manage";
    public const string StatisticsQuery = "shop:statistics:query";

    public static readonly string[] All = [OrderQuery, OrderManage, StatisticsQuery];
}

public sealed class OrderAdminPermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => OrderAdminPermissions.All;
}
