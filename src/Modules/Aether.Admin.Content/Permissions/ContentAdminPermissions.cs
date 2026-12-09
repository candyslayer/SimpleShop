using Aether.Framework.Permissions;

namespace Aether.Modules.Content.Permissions;

public static class ContentAdminPermissions
{
    public const string ContentManage = "shop:content:manage";
    public const string StoreManage = "shop:store:manage";
    public const string ExpressManage = "shop:express:manage";
    public const string AttachmentManage = "shop:attachment:manage";

    public static readonly string[] All = [ContentManage, StoreManage, ExpressManage, AttachmentManage];
}

public sealed class ContentAdminPermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => ContentAdminPermissions.All;
}
