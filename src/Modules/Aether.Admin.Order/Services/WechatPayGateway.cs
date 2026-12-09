using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Xml.Linq;
using Aether.Common.Exceptions;

namespace Aether.Modules.Order.Services;

public sealed record WechatPayChannelConfig(
    bool IsEnabled,
    bool IsSandbox,
    string Channel,
    string AppId,
    string MchId,
    string ApiKey,
    string NotifyUrl);

public interface IWechatPayConfigProvider
{
    Task<WechatPayChannelConfig> GetConfigAsync(Guid tenantId, string? from, string payType, CancellationToken ct);
}

public sealed record WechatUnifiedOrderRequest(
    string OrderNo,
    decimal TotalAmount,
    string Body,
    string TradeType,
    string ClientIp,
    string? OpenId = null);

public sealed record WechatUnifiedOrderResult(
    string PrepayId,
    string TradeType,
    string? CodeUrl,
    string? MwebUrl,
    Dictionary<string, string>? PayParams);

public sealed record WechatPayNotifyResult(
    string OrderNo,
    string TransactionId,
    int TotalFeeFen,
    string TradeType,
    string OpenId);

public interface IWechatPayGateway
{
    Task<WechatUnifiedOrderResult> UnifiedOrderAsync(
        WechatPayChannelConfig config,
        WechatUnifiedOrderRequest request,
        CancellationToken ct);

    WechatPayNotifyResult ParseAndVerifyNotify(string xmlBody, string apiKey);

    string BuildNotifyResponseXml(bool success, string message);
}

/// <summary>
/// Native AOT-compatible WeChat Pay V2 gateway (XML + MD5/HMAC-SHA256 signing via HttpClient).
/// </summary>
public sealed class WechatPayGateway(IHttpClientFactory httpClientFactory) : IWechatPayGateway
{
    public const string UnifiedOrderUrl = "https://api.mch.weixin.qq.com/pay/unifiedorder";
    public const string HttpClientName = "WechatPay";

    public async Task<WechatUnifiedOrderResult> UnifiedOrderAsync(
        WechatPayChannelConfig config,
        WechatUnifiedOrderRequest request,
        CancellationToken ct)
    {
        if (!config.IsEnabled && !config.IsSandbox)
            throw new AppException(400, "微信支付未开启");

        if (string.IsNullOrWhiteSpace(config.AppId) ||
            string.IsNullOrWhiteSpace(config.MchId) ||
            string.IsNullOrWhiteSpace(config.ApiKey))
        {
            if (!config.IsSandbox)
                throw new AppException(400, "微信支付商户配置不完整（AppId / MchId / ApiKey）");
        }

        if (string.Equals(request.TradeType, "JSAPI", StringComparison.OrdinalIgnoreCase) &&
            string.IsNullOrWhiteSpace(request.OpenId) &&
            !config.IsSandbox)
        {
            throw new AppException(400, "公众号或小程序支付缺少用户 OpenId");
        }

        var totalFeeFen = (int)Math.Round(request.TotalAmount * 100m, MidpointRounding.AwayFromZero);
        if (totalFeeFen <= 0)
            throw new AppException(400, "支付金额必须大于 0");

        var nonceStr = CreateNonceStr();
        var effectiveKey = string.IsNullOrWhiteSpace(config.ApiKey) ? "sandbox_mock_key" : config.ApiKey;
        var effectiveAppId = string.IsNullOrWhiteSpace(config.AppId) ? "wx_sandbox_appid" : config.AppId;
        var effectiveMchId = string.IsNullOrWhiteSpace(config.MchId) ? "1900000109" : config.MchId;

        string prepayId;
        string? codeUrl = null;
        string? mwebUrl = null;

        if (config.IsSandbox)
        {
            prepayId = $"wx_mock_{Guid.NewGuid():N}";
            if (string.Equals(request.TradeType, "NATIVE", StringComparison.OrdinalIgnoreCase))
                codeUrl = $"weixin://wxpay/bizpayurl?pr={request.OrderNo}";
            else if (string.Equals(request.TradeType, "MWEB", StringComparison.OrdinalIgnoreCase))
                mwebUrl = $"https://wx.tenpay.com/cgi-bin/mmpayweb-bin/checkmweb?prepay_id={prepayId}";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(config.NotifyUrl))
                throw new AppException(400, "微信支付回调地址(NotifyUrl)未配置");

            var bodyText = string.IsNullOrWhiteSpace(request.Body) ? $"订单支付-{request.OrderNo}" : request.Body;
            if (bodyText.Length > 120) bodyText = bodyText[..120];

            var reqParams = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["appid"] = effectiveAppId,
                ["mch_id"] = effectiveMchId,
                ["nonce_str"] = nonceStr,
                ["body"] = bodyText,
                ["out_trade_no"] = request.OrderNo,
                ["total_fee"] = totalFeeFen.ToString(CultureInfo.InvariantCulture),
                ["spbill_create_ip"] = string.IsNullOrWhiteSpace(request.ClientIp) ? "127.0.0.1" : request.ClientIp,
                ["notify_url"] = config.NotifyUrl,
                ["trade_type"] = request.TradeType,
                ["sign_type"] = "MD5"
            };

            if (!string.IsNullOrWhiteSpace(request.OpenId))
                reqParams["openid"] = request.OpenId;

            reqParams["sign"] = Sign(reqParams, effectiveKey, "MD5");
            var requestXml = ToXml(reqParams);

            using var client = httpClientFactory.CreateClient(HttpClientName);
            using var content = new StringContent(requestXml, Encoding.UTF8, "application/xml");
            using var response = await client.PostAsync(UnifiedOrderUrl, content, ct);
            var responseXml = await response.Content.ReadAsStringAsync(ct);

            if (!response.IsSuccessStatusCode)
                throw new AppException(502, $"微信统一下单请求失败: HTTP {(int)response.StatusCode}");

            var resParams = FromXml(responseXml);
            if (!resParams.TryGetValue("return_code", out var returnCode) ||
                !string.Equals(returnCode, "SUCCESS", StringComparison.OrdinalIgnoreCase))
            {
                var returnMsg = resParams.GetValueOrDefault("return_msg", "微信支付通信异常");
                throw new AppException(502, $"微信统一下单失败: {returnMsg}");
            }

            if (!VerifySign(resParams, effectiveKey))
                throw new AppException(502, "微信统一下单响应签名验证失败");

            if (!resParams.TryGetValue("result_code", out var resultCode) ||
                !string.Equals(resultCode, "SUCCESS", StringComparison.OrdinalIgnoreCase))
            {
                var errDesc = resParams.GetValueOrDefault("err_code_des")
                    ?? resParams.GetValueOrDefault("err_code")
                    ?? "微信统一下单业务失败";
                throw new AppException(400, $"微信支付下单失败: {errDesc}");
            }

            prepayId = resParams.GetValueOrDefault("prepay_id")
                ?? throw new AppException(502, "微信统一下单未返回 prepay_id");
            resParams.TryGetValue("code_url", out codeUrl);
            resParams.TryGetValue("mweb_url", out mwebUrl);
        }

        var payParams = BuildClientPayParams(request.TradeType, effectiveAppId, effectiveMchId, prepayId, effectiveKey);
        return new WechatUnifiedOrderResult(prepayId, request.TradeType, codeUrl, mwebUrl, payParams);
    }

    public WechatPayNotifyResult ParseAndVerifyNotify(string xmlBody, string apiKey)
    {
        if (string.IsNullOrWhiteSpace(xmlBody))
            throw new AppException(400, "支付回调报文为空");

        var data = FromXml(xmlBody);
        if (!string.Equals(data.GetValueOrDefault("return_code"), "SUCCESS", StringComparison.OrdinalIgnoreCase))
            throw new AppException(400, data.GetValueOrDefault("return_msg") ?? "回调 return_code 非 SUCCESS");

        if (string.IsNullOrWhiteSpace(apiKey) || !VerifySign(data, apiKey))
            throw new AppException(400, "微信支付回调签名校验失败");

        if (!string.Equals(data.GetValueOrDefault("result_code"), "SUCCESS", StringComparison.OrdinalIgnoreCase))
            throw new AppException(400, data.GetValueOrDefault("err_code_des") ?? "回调 result_code 非 SUCCESS");

        var orderNo = data.GetValueOrDefault("out_trade_no")
            ?? throw new AppException(400, "回调缺少 out_trade_no");
        var transactionId = data.GetValueOrDefault("transaction_id") ?? string.Empty;
        var totalFeeStr = data.GetValueOrDefault("total_fee")
            ?? throw new AppException(400, "回调缺少 total_fee");
        if (!int.TryParse(totalFeeStr, NumberStyles.Integer, CultureInfo.InvariantCulture, out var totalFeeFen) || totalFeeFen <= 0)
            throw new AppException(400, "回调 total_fee 格式无效");

        var tradeType = data.GetValueOrDefault("trade_type") ?? string.Empty;
        var openId = data.GetValueOrDefault("openid") ?? string.Empty;
        return new WechatPayNotifyResult(orderNo, transactionId, totalFeeFen, tradeType, openId);
    }

    public string BuildNotifyResponseXml(bool success, string message)
    {
        var code = success ? "SUCCESS" : "FAIL";
        var doc = new XDocument(
            new XElement("xml",
                new XElement("return_code", new XCData(code)),
                new XElement("return_msg", new XCData(message))));
        return doc.ToString(SaveOptions.DisableFormatting);
    }

    public static string Sign(IDictionary<string, string> parameters, string apiKey, string signType = "MD5")
    {
        var sb = new StringBuilder();
        foreach (var key in parameters.Keys.OrderBy(k => k, StringComparer.Ordinal))
        {
            if (string.Equals(key, "sign", StringComparison.Ordinal))
                continue;

            var value = parameters[key];
            if (string.IsNullOrEmpty(value))
                continue;

            sb.Append(key).Append('=').Append(value).Append('&');
        }
        sb.Append("key=").Append(apiKey);

        var rawBytes = Encoding.UTF8.GetBytes(sb.ToString());
        if (string.Equals(signType, "HMAC-SHA256", StringComparison.OrdinalIgnoreCase))
        {
            var keyBytes = Encoding.UTF8.GetBytes(apiKey);
            var hash = HMACSHA256.HashData(keyBytes, rawBytes);
            return Convert.ToHexString(hash);
        }

        var md5Hash = MD5.HashData(rawBytes);
        return Convert.ToHexString(md5Hash);
    }

    public static bool VerifySign(IDictionary<string, string> parameters, string apiKey)
    {
        if (!parameters.TryGetValue("sign", out var actualSign) || string.IsNullOrWhiteSpace(actualSign))
            return false;

        var signType = parameters.TryGetValue("sign_type", out var st) && !string.IsNullOrWhiteSpace(st) ? st : "MD5";
        var expected = Sign(parameters, apiKey, signType);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected.ToUpperInvariant()),
            Encoding.UTF8.GetBytes(actualSign.ToUpperInvariant()));
    }

    public static string ToXml(IDictionary<string, string> parameters)
    {
        var root = new XElement("xml");
        foreach (var kv in parameters)
        {
            root.Add(new XElement(kv.Key, new XCData(kv.Value)));
        }
        return new XDocument(root).ToString(SaveOptions.DisableFormatting);
    }

    public static Dictionary<string, string> FromXml(string xml)
    {
        var doc = XDocument.Parse(xml, LoadOptions.None);
        var root = doc.Root ?? throw new AppException(400, "无效的 XML 报文");
        var dict = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var el in root.Elements())
        {
            dict[el.Name.LocalName] = el.Value;
        }
        return dict;
    }

    private static Dictionary<string, string>? BuildClientPayParams(
        string tradeType,
        string appId,
        string mchId,
        string prepayId,
        string apiKey)
    {
        var timeStamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        var nonceStr = CreateNonceStr();

        if (string.Equals(tradeType, "JSAPI", StringComparison.OrdinalIgnoreCase))
        {
            var payParams = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["appId"] = appId,
                ["timeStamp"] = timeStamp,
                ["nonceStr"] = nonceStr,
                ["package"] = $"prepay_id={prepayId}",
                ["signType"] = "MD5"
            };
            payParams["paySign"] = Sign(payParams, apiKey, "MD5");
            return payParams;
        }

        if (string.Equals(tradeType, "APP", StringComparison.OrdinalIgnoreCase))
        {
            var payParams = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["appid"] = appId,
                ["partnerid"] = mchId,
                ["prepayid"] = prepayId,
                ["package"] = "Sign=WXPay",
                ["noncestr"] = nonceStr,
                ["timestamp"] = timeStamp
            };
            payParams["sign"] = Sign(payParams, apiKey, "MD5");
            return payParams;
        }

        return null;
    }

    private static string CreateNonceStr() => Guid.NewGuid().ToString("N");
}
