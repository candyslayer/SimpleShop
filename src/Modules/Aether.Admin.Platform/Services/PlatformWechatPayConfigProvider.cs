using Aether.Data.Context;
using Aether.Modules.Order.Services;
using Aether.Modules.Platform.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Platform.Services;

public sealed class PlatformWechatPayConfigProvider(
    AppDbContext db,
    IHttpContextAccessor httpContextAccessor) : IWechatPayConfigProvider
{
    public const string DefaultNotifyPath = "/api/front/pay/notify/wechat";

    private static readonly string[] ConfigKeys =
    [
        "pay_weixin_open",
        "pay_weixin_sandbox",
        "pay_weixin_notify_url",
        "site_url",
        "pay_weixin_appid",
        "pay_weixin_mchid",
        "pay_weixin_key",
        "pay_routine_appid",
        "pay_routine_mchid",
        "pay_routine_key",
        "pay_weixin_app_appid",
        "pay_weixin_app_mchid",
        "pay_weixin_app_key"
    ];

    public async Task<WechatPayChannelConfig> GetConfigAsync(
        Guid tenantId,
        string? from,
        string payType,
        CancellationToken ct)
    {
        var entries = await db.Set<ShopConfig>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && ConfigKeys.Contains(x.Name))
            .Select(x => new { x.Name, x.Value })
            .ToListAsync(ct);

        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            map[entry.Name] = entry.Value;
        }

        var openValue = map.GetValueOrDefault("pay_weixin_open", string.Empty).Trim();
        var sandboxValue = map.GetValueOrDefault("pay_weixin_sandbox", string.Empty).Trim();
        var isSandbox = string.Equals(openValue, "mock", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(sandboxValue, "1", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(sandboxValue, "true", StringComparison.OrdinalIgnoreCase);
        var isEnabled = string.Equals(openValue, "1", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(openValue, "true", StringComparison.OrdinalIgnoreCase);

        var source = !string.IsNullOrWhiteSpace(from) ? from.Trim() : payType.Trim();
        string channel;
        string appId;
        string mchId;
        string apiKey;

        if (source.Equals("routine", StringComparison.OrdinalIgnoreCase) ||
            source.Equals("mini", StringComparison.OrdinalIgnoreCase) ||
            source.Equals("mp", StringComparison.OrdinalIgnoreCase))
        {
            channel = "routine";
            appId = map.GetValueOrDefault("pay_routine_appid", string.Empty).Trim();
            mchId = map.GetValueOrDefault("pay_routine_mchid", string.Empty).Trim();
            apiKey = map.GetValueOrDefault("pay_routine_key", string.Empty).Trim();
        }
        else if (source.Equals("app", StringComparison.OrdinalIgnoreCase))
        {
            channel = "app";
            appId = map.GetValueOrDefault("pay_weixin_app_appid", string.Empty).Trim();
            mchId = map.GetValueOrDefault("pay_weixin_app_mchid", string.Empty).Trim();
            apiKey = map.GetValueOrDefault("pay_weixin_app_key", string.Empty).Trim();
        }
        else
        {
            channel = "wechat";
            appId = map.GetValueOrDefault("pay_weixin_appid", string.Empty).Trim();
            mchId = map.GetValueOrDefault("pay_weixin_mchid", string.Empty).Trim();
            apiKey = map.GetValueOrDefault("pay_weixin_key", string.Empty).Trim();
        }

        var notifyUrl = ResolveNotifyUrl(map);
        return new WechatPayChannelConfig(isEnabled, isSandbox, channel, appId, mchId, apiKey, notifyUrl);
    }

    private string ResolveNotifyUrl(Dictionary<string, string> map)
    {
        var explicitUrl = map.GetValueOrDefault("pay_weixin_notify_url", string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(explicitUrl))
            return explicitUrl;

        var siteUrl = map.GetValueOrDefault("site_url", string.Empty).Trim().TrimEnd('/');
        if (!string.IsNullOrWhiteSpace(siteUrl))
            return $"{siteUrl}{DefaultNotifyPath}";

        var req = httpContextAccessor.HttpContext?.Request;
        if (req is not null && req.Host.HasValue)
            return $"{req.Scheme}://{req.Host.Value}{DefaultNotifyPath}";

        return string.Empty;
    }
}
