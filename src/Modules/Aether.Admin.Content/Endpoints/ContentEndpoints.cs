using Aether.Modules.Content.Dtos;
using Aether.Modules.Content.Options;
using Aether.Modules.Content.Services;
using Aether.Modules.Member.Auth;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Content.Endpoints;

public static class ContentEndpoints
{
    public static IEndpointRouteBuilder MapContentEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Article
        var article = app.MapGroup("/api/front/article").WithTags("ShopArticle");

        article.MapGet("/category/list", async (IContentService service, CancellationToken ct) =>
            Ok(await service.GetArticleCategoriesAsync(ct)))
            .AllowAnonymous();

        article.MapGet("/list/{cid:guid}", async (Guid cid, IContentService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetArticleListAsync(cid, page, size, ct)))
            .AllowAnonymous();

        article.MapGet("/hot/list", async (IContentService service, CancellationToken ct) =>
            Ok(await service.GetHotArticlesAsync(ct)))
            .AllowAnonymous();

        article.MapGet("/banner/list", async (IContentService service, CancellationToken ct) =>
            Ok(await service.GetBannerArticlesAsync(ct)))
            .AllowAnonymous();

        article.MapGet("/info", async (Guid id, IContentService service, CancellationToken ct) =>
            Ok(await service.GetArticleInfoAsync(id, ct)))
            .AllowAnonymous();

        // 2. City / Store / Logistics
        var misc = app.MapGroup("/api/front").WithTags("ShopCommon");

        misc.MapGet("/city/list", async (IContentService service, CancellationToken ct) =>
            Ok(await service.GetCityTreeAsync(ct)))
            .AllowAnonymous();

        misc.MapPost("/store/list", async (IContentService service, CancellationToken ct, string? latitude = null, string? longitude = null, int page = 1, int size = 20) =>
            Ok(await service.GetStoreListAsync(latitude, longitude, page, size, ct)))
            .AllowAnonymous();

        misc.MapGet("/logistics", async (IContentService service, CancellationToken ct) =>
            Ok(await service.GetLogisticsAsync(ct)))
            .AllowAnonymous();

        // 3. Upload & QrCode
        misc.MapPost("/user/upload/image", async (IFormFile multipart, IContentService service, CancellationToken ct, string model = "user", int pid = 0) =>
            Ok(await service.UploadImageAsync(multipart, model, pid, ct)))
            .RequireShopAuth()
            .DisableAntiforgery();

        misc.MapPost("/qrcode/get", (QrCodeGetRequest request, IContentService service) =>
            Ok(service.GetQrCode(request)))
            .AllowAnonymous();

        misc.MapPost("/qrcode/base64", (string url, IContentService service) =>
            Ok(service.ImageToBase64(url)))
            .AllowAnonymous();

        // 4. Customer Service
        var cs = app.MapGroup("/api/front/user/service").WithTags("ShopCustomerService");

        cs.MapGet("/lst", async (IContentService service, CancellationToken ct) =>
            Ok(await service.GetServiceListAsync(ct)))
            .RequireShopAuth();

        cs.MapGet("/record/{toUid:guid}", async (Guid toUid, IContentService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetServiceRecordAsync(toUid, page, size, ct)))
            .RequireShopAuth();

        // 5. WeChat Open Platform
        var wx = app.MapGroup("/api/front/wechat").WithTags("ShopWechat");

        wx.MapGet("/authorize/get", (IContentService service, string? redirectUri = null) =>
            Ok(service.GetWechatAuthorizeUrl(redirectUri)))
            .AllowAnonymous();

        wx.MapGet("/authorize/login", async (string code, IContentService service, CancellationToken ct) =>
            Ok(await service.WechatAuthorizeLoginAsync(code, ct)))
            .AllowAnonymous();

        wx.MapPost("/authorize/program/login", async (string code, WechatProgramLoginRequest request, HttpContext http, IContentService service, CancellationToken ct) =>
            Ok(await service.WechatProgramLoginAsync(code, request, http.Connection.RemoteIpAddress?.ToString() ?? "", ct)))
            .AllowAnonymous();

        wx.MapGet("/config", (IContentService service, string? url = null) =>
            Ok(service.GetWechatJsConfig(url)))
            .AllowAnonymous();

        wx.MapGet("/getLogo", (IContentService service) =>
            Ok(service.GetWechatLogo()))
            .AllowAnonymous();

        wx.MapGet("/info/{id:guid}", (Guid id, IContentService service) =>
            Ok(service.GetWechatInfo(id)))
            .AllowAnonymous();

        // 6. Uploaded Shop Static Files
        var shopStorage = app.ServiceProvider.GetRequiredService<ShopStorageOptions>();
        app.MapGet($"{shopStorage.NormalizedRequestPath}/{{sub}}/{{fileName}}", (string sub, string fileName, ShopStorageOptions options) =>
        {
            var safeSub = Path.GetFileName(sub);
            var safeName = Path.GetFileName(fileName);
            if (string.IsNullOrEmpty(safeSub) || string.IsNullOrEmpty(safeName))
                return Results.NotFound();

            var fullPath = Path.Combine(options.ResolveBaseDirectory(), safeSub, safeName);
            if (!File.Exists(fullPath))
                return Results.NotFound();

            var ext = Path.GetExtension(safeName).ToLowerInvariant();
            var contentType = ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                ".gif" => "image/gif",
                _ => "application/octet-stream"
            };
            return Results.File(fullPath, contentType);
        }).WithTags("Files").AllowAnonymous();

        return app;
    }
}
