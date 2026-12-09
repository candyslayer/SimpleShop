using Aether.Framework.Permissions;

namespace Aether.Modules.Platform.Permissions;

public static class PlatformPermissions
{
    public const string ConfigManage = "shop:platform:config";
    public const string WechatManage = "shop:platform:wechat";
    public const string SmsManage = "shop:platform:sms";
    public const string SystemCompat = "shop:platform:system";

    public static readonly string[] All = [ConfigManage, WechatManage, SmsManage, SystemCompat];
}

public sealed class PlatformPermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => PlatformPermissions.All;
}
