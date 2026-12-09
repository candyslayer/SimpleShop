using System.Net;
using System.Text;
using Aether.Common.Exceptions;
using Aether.Modules.Order.Services;

namespace UnitTests;

public sealed class WechatPayTests
{
    private const string ApiKey = "192006250b4c09247ec02edce69f6a2d";

    [Fact]
    public void SignAndVerify_Md5_And_HmacSha256_RoundTrip()
    {
        var data = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["appid"] = "wxd930ea5d5a258f4f",
            ["mch_id"] = "10000100",
            ["nonce_str"] = "ibuaiVcKdpRxkhJA",
            ["body"] = "test",
            ["sign_type"] = "MD5"
        };
        data["sign"] = WechatPayGateway.Sign(data, ApiKey, "MD5");

        Assert.True(WechatPayGateway.VerifySign(data, ApiKey));

        data["body"] = "tampered";
        Assert.False(WechatPayGateway.VerifySign(data, ApiKey));

        var shaData = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["appid"] = "wxd930ea5d5a258f4f",
            ["mch_id"] = "10000100",
            ["sign_type"] = "HMAC-SHA256"
        };
        shaData["sign"] = WechatPayGateway.Sign(shaData, ApiKey, "HMAC-SHA256");
        Assert.True(WechatPayGateway.VerifySign(shaData, ApiKey));
    }

    [Fact]
    public async Task UnifiedOrder_Jsapi_SendsSignedXml_And_ReturnsSignedPayParams()
    {
        string? capturedRequestXml = null;
        var handler = new StubHttpMessageHandler(reqXml =>
        {
            capturedRequestXml = reqXml;
            var res = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["return_code"] = "SUCCESS",
                ["return_msg"] = "OK",
                ["result_code"] = "SUCCESS",
                ["appid"] = "wx_test_appid",
                ["mch_id"] = "1900000109",
                ["nonce_str"] = "resp_nonce",
                ["trade_type"] = "JSAPI",
                ["prepay_id"] = "wx201410272009395522657a690389285100"
            };
            res["sign"] = WechatPayGateway.Sign(res, ApiKey, "MD5");
            return WechatPayGateway.ToXml(res);
        });

        var gateway = new WechatPayGateway(new StubHttpClientFactory(handler));
        var config = new WechatPayChannelConfig(
            IsEnabled: true,
            IsSandbox: false,
            Channel: "routine",
            AppId: "wx_test_appid",
            MchId: "1900000109",
            ApiKey: ApiKey,
            NotifyUrl: "https://shop.example.com/api/front/pay/notify/wechat");

        var result = await gateway.UnifiedOrderAsync(
            config,
            new WechatUnifiedOrderRequest("ORD20261210001", 12.34m, "测试商品", "JSAPI", "127.0.0.1", "oUpF8uMuAJO_M2pxb1Q9zNjWeS6o"),
            CancellationToken.None);

        Assert.NotNull(capturedRequestXml);
        var sent = WechatPayGateway.FromXml(capturedRequestXml!);
        Assert.Equal("ORD20261210001", sent["out_trade_no"]);
        Assert.Equal("1234", sent["total_fee"]);
        Assert.Equal("JSAPI", sent["trade_type"]);
        Assert.Equal("oUpF8uMuAJO_M2pxb1Q9zNjWeS6o", sent["openid"]);
        Assert.True(WechatPayGateway.VerifySign(sent, ApiKey));

        Assert.Equal("wx201410272009395522657a690389285100", result.PrepayId);
        Assert.NotNull(result.PayParams);
        Assert.Equal("prepay_id=wx201410272009395522657a690389285100", result.PayParams!["package"]);

        // Verify client paySign
        var signCheck = new Dictionary<string, string>(result.PayParams, StringComparer.Ordinal)
        {
            ["sign"] = result.PayParams["paySign"]
        };
        signCheck.Remove("paySign");
        Assert.True(WechatPayGateway.VerifySign(signCheck, ApiKey));
    }

    [Fact]
    public async Task UnifiedOrder_DisabledOrMissingOpenId_ThrowsAppException()
    {
        var gateway = new WechatPayGateway(new StubHttpClientFactory(new StubHttpMessageHandler(_ => "<xml/>")));

        var disabledConfig = new WechatPayChannelConfig(false, false, "wechat", "a", "m", ApiKey, "https://x/cb");
        await Assert.ThrowsAsync<AppException>(() => gateway.UnifiedOrderAsync(
            disabledConfig,
            new WechatUnifiedOrderRequest("ORD1", 10m, "body", "NATIVE", "127.0.0.1"),
            CancellationToken.None));

        var enabledConfig = new WechatPayChannelConfig(true, false, "routine", "a", "m", ApiKey, "https://x/cb");
        await Assert.ThrowsAsync<AppException>(() => gateway.UnifiedOrderAsync(
            enabledConfig,
            new WechatUnifiedOrderRequest("ORD1", 10m, "body", "JSAPI", "127.0.0.1", OpenId: null),
            CancellationToken.None));
    }

    [Fact]
    public async Task UnifiedOrder_Sandbox_ReturnsMockResultWithoutNetwork()
    {
        var gateway = new WechatPayGateway(new StubHttpClientFactory(new StubHttpMessageHandler(_ => throw new InvalidOperationException("Should not call network"))));
        var sandboxConfig = new WechatPayChannelConfig(false, true, "wechat", "wx_app", "mch_1", ApiKey, "");

        var nativeResult = await gateway.UnifiedOrderAsync(
            sandboxConfig,
            new WechatUnifiedOrderRequest("ORD_MOCK_1", 99m, "body", "NATIVE", "127.0.0.1"),
            CancellationToken.None);

        Assert.StartsWith("wx_mock_", nativeResult.PrepayId);
        Assert.Equal("weixin://wxpay/bizpayurl?pr=ORD_MOCK_1", nativeResult.CodeUrl);
    }

    [Fact]
    public void ParseAndVerifyNotify_ValidAndInvalidSignatures()
    {
        var gateway = new WechatPayGateway(new StubHttpClientFactory(new StubHttpMessageHandler(_ => "<xml/>")));
        var notify = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["return_code"] = "SUCCESS",
            ["result_code"] = "SUCCESS",
            ["appid"] = "wx_test",
            ["mch_id"] = "1900000109",
            ["out_trade_no"] = "ORD20261210002",
            ["transaction_id"] = "4200000001",
            ["total_fee"] = "5500",
            ["trade_type"] = "NATIVE",
            ["openid"] = "oTest"
        };
        notify["sign"] = WechatPayGateway.Sign(notify, ApiKey, "MD5");

        var parsed = gateway.ParseAndVerifyNotify(WechatPayGateway.ToXml(notify), ApiKey);
        Assert.Equal("ORD20261210002", parsed.OrderNo);
        Assert.Equal("4200000001", parsed.TransactionId);
        Assert.Equal(5500, parsed.TotalFeeFen);

        notify["total_fee"] = "1"; // tampered amount without re-signing
        Assert.Throws<AppException>(() => gateway.ParseAndVerifyNotify(WechatPayGateway.ToXml(notify), ApiKey));
    }

    private sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private sealed class StubHttpMessageHandler(Func<string, string> responder) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var reqBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            var resBody = responder(reqBody);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(resBody, Encoding.UTF8, "application/xml")
            };
        }
    }
}
