using Aether.Framework.Permissions;
using Aether.Modules.Platform.Dtos;
using Aether.Modules.Platform.Permissions;
using Aether.Modules.Platform.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Platform.Endpoints;

public static class PlatformWechatSmsEndpoints
{
    public static IEndpointRouteBuilder MapPlatformWechatSmsEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. WeChat Templates (7)
        var tpl = app.MapGroup("/api/admin/wechat/template").WithTags("AdminWechatTemplate").RequireAuthorization();
        tpl.MapGet("/list", async (IPlatformService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetWechatListAsync("template", keywords, page, size, ct))).RequirePermission(PlatformPermissions.WechatManage);
        tpl.MapGet("/info/{id:guid}", async (Guid id, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetWechatInfoAsync("template", id, ct))).RequirePermission(PlatformPermissions.WechatManage);
        tpl.MapPost("/save", async (WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync("template", req, ct))).RequirePermission(PlatformPermissions.WechatManage);
        tpl.MapPost("/update/{id:guid}", async (Guid id, WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync("template", req with { Id = id }, ct))).RequirePermission(PlatformPermissions.WechatManage);
        tpl.MapPost("/update/status/{id:guid}", async (Guid id, bool status, IPlatformService s, CancellationToken ct) =>
            { await s.UpdateWechatStatusAsync("template", id, status, ct); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);
        tpl.MapGet("/delete/{id:guid}", async (Guid id, IPlatformService s, CancellationToken ct) =>
            { await s.DeleteWechatAsync("template", id, ct); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);
        tpl.MapGet("/industry", () => Ok("IT科技 / 互联网|电子商务")).RequirePermission(PlatformPermissions.WechatManage);

        // 2. WeChat Public Menu (6)
        var wxMenu = app.MapGroup("/api/admin/wechat/menu/public").WithTags("AdminWechatMenu").RequireAuthorization();
        wxMenu.MapGet("/get", (IPlatformService s) => Ok(s.GetWechatMenu("public"))).RequirePermission(PlatformPermissions.WechatManage);
        wxMenu.MapPost("/create", (string content, IPlatformService s) => { s.SaveWechatMenu("public", content); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);
        wxMenu.MapGet("/delete", (IPlatformService s) => { s.SaveWechatMenu("public", "{\"button\":[]}"); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);
        wxMenu.MapGet("/self/get", (IPlatformService s) => Ok(s.GetWechatMenu("self"))).RequirePermission(PlatformPermissions.WechatManage);
        wxMenu.MapPost("/self/create", (string content, IPlatformService s) => { s.SaveWechatMenu("self", content); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);
        wxMenu.MapGet("/self/delete", (IPlatformService s) => { s.SaveWechatMenu("self", "{\"button\":[]}"); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);

        // 3. WeChat Media (2)
        var media = app.MapGroup("/api/admin/wechat/media").WithTags("AdminWechatMedia").RequireAuthorization();
        media.MapPost("/upload", async (IPlatformService s, CancellationToken ct, string? type = "image", string? url = null) =>
            Ok(await s.SaveWechatAsync("media", new WechatRecordRequest(null, type, "mock_media_id", url ?? ""), ct))).RequirePermission(PlatformPermissions.WechatManage);
        media.MapGet("/get", async (string mediaId, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetWechatByKeyAsync("media", mediaId, ct))).RequirePermission(PlatformPermissions.WechatManage);

        // 4. WeChat Keywords Reply (7)
        var kw = app.MapGroup("/api/admin/wechat/keywords/reply").WithTags("AdminWechatReply").RequireAuthorization();
        kw.MapGet("/list", async (IPlatformService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetWechatListAsync("reply", keywords, page, size, ct))).RequirePermission(PlatformPermissions.WechatManage);
        kw.MapGet("/info", async (Guid id, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetWechatInfoAsync("reply", id, ct))).RequirePermission(PlatformPermissions.WechatManage);
        kw.MapGet("/info/keywords", async (string keywords, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetWechatByKeyAsync("reply", keywords, ct))).RequirePermission(PlatformPermissions.WechatManage);
        kw.MapPost("/save", async (WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync("reply", req, ct))).RequirePermission(PlatformPermissions.WechatManage);
        kw.MapPost("/update", async (WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync("reply", req, ct))).RequirePermission(PlatformPermissions.WechatManage);
        kw.MapPost("/status", async (Guid id, bool status, IPlatformService s, CancellationToken ct) =>
            { await s.UpdateWechatStatusAsync("reply", id, status, ct); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);
        kw.MapGet("/delete", async (Guid id, IPlatformService s, CancellationToken ct) =>
            { await s.DeleteWechatAsync("reply", id, ct); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);

        // 5. WeChat User Tags & Push (9)
        var wxTags = app.MapGroup("/api/admin/wechat/user/tags").WithTags("AdminWechatUser").RequireAuthorization();
        wxTags.MapGet("/list", async (IPlatformService s, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await s.GetWechatListAsync("user_tag", null, page, size, ct))).RequirePermission(PlatformPermissions.WechatManage);
        wxTags.MapPost("/create", async (WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync("user_tag", req, ct))).RequirePermission(PlatformPermissions.WechatManage);
        wxTags.MapPost("/update", async (WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync("user_tag", req, ct))).RequirePermission(PlatformPermissions.WechatManage);
        wxTags.MapGet("/delete", async (Guid id, IPlatformService s, CancellationToken ct) =>
            { await s.DeleteWechatAsync("user_tag", id, ct); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);
        wxTags.MapPost("/memberBatchTags", (WechatTagBatchRequest req) => Done()).RequirePermission(PlatformPermissions.WechatManage);
        wxTags.MapPost("/memberBatchUnTags", (WechatTagBatchRequest req) => Done()).RequirePermission(PlatformPermissions.WechatManage);
        wxTags.MapGet("/getUserListById", () => Ok(new List<string>())).RequirePermission(PlatformPermissions.WechatManage);
        wxTags.MapGet("/getTagsListByUserId", () => Ok(new List<string>())).RequirePermission(PlatformPermissions.WechatManage);

        app.MapGroup("/api/admin/wechat/user").WithTags("AdminWechatUser").RequireAuthorization()
            .MapGet("/push", () => Done()).RequirePermission(PlatformPermissions.WechatManage);

        // 6. WeChat Generic CRUD Categories (UserLog, QrCode, RoutineQrCode, RoutineToken, RoutineForm) -> 25 endpoints
        MapWechatCrud(app, "/api/admin/wechat/user/log", "user_log", "AdminWechatLog");
        MapWechatCrud(app, "/api/admin/wechat/qrcode", "qrcode", "AdminWechatQrCode");
        MapWechatCrud(app, "/api/admin/wechat/routine/qrcode", "routine_qrcode", "AdminRoutineQrCode");
        MapWechatCrud(app, "/api/admin/wechat/routine/access/token", "routine_token", "AdminRoutineToken");
        MapWechatCrud(app, "/api/admin/wechat/routine/form", "routine_form", "AdminRoutineForm");

        // 7. SMS Service (14)
        var sms = app.MapGroup("/api/admin/sms").WithTags("AdminSms").RequireAuthorization();
        sms.MapPost("/sendCode", async (string phone, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SendSmsAsync(phone, "您的验证码是 123456", "mock_code", ct))).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapGet("/sendCodeForRegister/{phone}", async (string phone, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SendSmsAsync(phone, "注册验证码 123456", "mock_reg", ct))).AllowAnonymous();
        sms.MapGet("/login", (string account, IPlatformService s) => { s.SetSmsLogin(true, account); return Done(); }).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapGet("/islogin", (IPlatformService s) => Ok(s.GetSmsLoginInfo())).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapGet("/logout", (IPlatformService s) => { s.SetSmsLogin(false, ""); return Done(); }).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapPost("/register", (string account, IPlatformService s) => { s.SetSmsLogin(true, account); return Done(); }).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapGet("/info", (IPlatformService s) => Ok(s.GetSmsLoginInfo())).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapPost("/temp/apply", async (WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync("sms_temp", req, ct))).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapGet("/temp/list", async (IPlatformService s, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await s.GetWechatListAsync("sms_temp", null, page, size, ct))).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapGet("/record/list", async (IPlatformService s, CancellationToken ct, string? phone = null, int page = 1, int size = 20) =>
            Ok(await s.GetSmsRecordListAsync(phone, page, size, ct))).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapPost("/config/save", () => Done()).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapPost("/config/list", () => Ok(new List<string>())).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapGet("/pay/list", (IPlatformService s) => Ok(s.GetSmsPayList())).RequirePermission(PlatformPermissions.SmsManage);
        sms.MapGet("/pay/qrCode", () => Ok("data:text/plain;base64,TU9DS19TTVNfUEFZX1FS")).RequirePermission(PlatformPermissions.SmsManage);

        return app;
    }

    private static void MapWechatCrud(IEndpointRouteBuilder app, string prefix, string category, string tag)
    {
        var g = app.MapGroup(prefix).WithTags(tag).RequireAuthorization();
        g.MapGet("/list", async (IPlatformService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetWechatListAsync(category, keywords, page, size, ct))).RequirePermission(PlatformPermissions.WechatManage);
        g.MapGet("/info", async (Guid id, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetWechatInfoAsync(category, id, ct))).RequirePermission(PlatformPermissions.WechatManage);
        g.MapPost("/save", async (WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync(category, req, ct))).RequirePermission(PlatformPermissions.WechatManage);
        g.MapPost("/update", async (WechatRecordRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveWechatAsync(category, req, ct))).RequirePermission(PlatformPermissions.WechatManage);
        g.MapGet("/delete", async (Guid id, IPlatformService s, CancellationToken ct) =>
            { await s.DeleteWechatAsync(category, id, ct); return Done(); }).RequirePermission(PlatformPermissions.WechatManage);
    }
}
