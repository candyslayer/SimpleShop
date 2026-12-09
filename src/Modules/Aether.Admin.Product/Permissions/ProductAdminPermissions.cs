using Aether.Framework.Permissions;

namespace Aether.Modules.Product.Permissions;

public static class ProductAdminPermissions
{
    public const string CategoryQuery = "shop:category:query";
    public const string CategoryManage = "shop:category:manage";
    public const string ProductQuery = "shop:product:query";
    public const string ProductManage = "shop:product:manage";
    public const string RuleManage = "shop:product:rule";
    public const string ReplyManage = "shop:product:reply";

    public static readonly string[] All =
    [
        CategoryQuery, CategoryManage,
        ProductQuery, ProductManage,
        RuleManage, ReplyManage
    ];
}

public sealed class ProductAdminPermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => ProductAdminPermissions.All;
}
