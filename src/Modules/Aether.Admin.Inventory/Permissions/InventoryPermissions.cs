using Aether.Framework.Permissions;

namespace Aether.Modules.Inventory.Permissions;

public static class InventoryPermissions
{
    public const string Query = "inventory:query";
    public const string Create = "inventory:create";
    public const string Update = "inventory:update";
    public const string Delete = "inventory:delete";

    public static readonly string[] All = [Query, Create, Update, Delete];
}

public sealed class InventoryPermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => InventoryPermissions.All;
}
