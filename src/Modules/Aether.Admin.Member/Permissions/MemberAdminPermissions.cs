using Aether.Framework.Permissions;

namespace Aether.Modules.Member.Permissions;

public static class MemberAdminPermissions
{
    public const string UserQuery = "shop:member:query";
    public const string UserManage = "shop:member:manage";
    public const string FinanceQuery = "shop:finance:query";
    public const string FinanceManage = "shop:finance:manage";
    public const string RetailManage = "shop:retail:manage";

    public static readonly string[] All = [UserQuery, UserManage, FinanceQuery, FinanceManage, RetailManage];
}

public sealed class MemberAdminPermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => MemberAdminPermissions.All;
}
