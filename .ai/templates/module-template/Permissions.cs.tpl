using Aether.Framework.Permissions;

namespace Aether.Modules.__Module__.Permissions;

public static class __Module__Permissions
{
    public const string Query = "__module__:query";
    public const string Create = "__module__:create";
    public const string Update = "__module__:update";
    public const string Delete = "__module__:delete";

    public static readonly string[] All = [Query, Create, Update, Delete];
}

public sealed class __Module__PermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => __Module__Permissions.All;
}
