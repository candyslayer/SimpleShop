using Aether.Framework.Permissions;
using System.Text;
using Aether.Modules.Platform.Dtos;
using Aether.Modules.Platform.Permissions;
using Aether.Modules.Platform.Services;
using Aether.System.DTOs;
using Aether.System.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Platform.Endpoints;

public static class PlatformSystemEndpoints
{
    public static IEndpointRouteBuilder MapPlatformSystemEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Admin Auth & Captcha (CRMEB compat -> Aether.System)
        var auth = app.MapGroup("/api/admin").WithTags("AdminPlatformAuth");
        auth.MapPost("/login", async (LoginRequest req, AuthService authSvc, CancellationToken ct) =>
            Ok(await authSvc.LoginAsync(req, ct)))
            .AllowAnonymous();
        auth.MapGet("/logout", () => Done()).RequireAuthorization();
        auth.MapGet("/getAdminInfoByToken", async (IProfileService profile, CancellationToken ct) =>
            Ok(await profile.GetProfileAsync(ct)))
            .RequireAuthorization();
        auth.MapGet("/getLoginPic", () =>
            Ok(new AdminLoginPicDto("/assets/login_bg.png", "/assets/login_logo.png", "/assets/logo.png")))
            .AllowAnonymous();

        var captcha = app.MapGroup("/api/admin/validate/code").WithTags("AdminCaptcha");
        captcha.MapGet("/get", (IPlatformService s) => Ok(s.GenerateCaptcha())).AllowAnonymous();
        captcha.MapGet("/check", (string key, string code, IPlatformService s) => Ok(s.CheckCaptcha(key, code))).AllowAnonymous();

        // 2. Admin User / Role / Log compat (-> Aether.System)
        var sysAdmin = app.MapGroup("/api/admin/system/admin").WithTags("AdminSystemUser").RequireAuthorization();
        sysAdmin.MapGet("/list", async (AdminService svc, CancellationToken ct, string? realName = null, int page = 1, int size = 20) =>
            Ok(await svc.UsersAsync(page, size, realName, ct))).RequirePermission(PlatformPermissions.SystemCompat);
        sysAdmin.MapGet("/info", async (Guid id, AdminService svc, CancellationToken ct) =>
        {
            var pageData = await svc.UsersAsync(1, 100, null, ct);
            return Ok(pageData.Items.FirstOrDefault(u => u.Id == id));
        }).RequirePermission(PlatformPermissions.SystemCompat);
        sysAdmin.MapPost("/save", async (UserRequest req, AdminService svc, CancellationToken ct) =>
            Ok(await svc.SaveUserAsync(null, req, ct))).RequirePermission(PlatformPermissions.SystemCompat);
        sysAdmin.MapPost("/update", async (Guid id, UserRequest req, AdminService svc, CancellationToken ct) =>
            Ok(await svc.SaveUserAsync(id, req, ct))).RequirePermission(PlatformPermissions.SystemCompat);
        sysAdmin.MapGet("/delete", async (Guid id, AdminService svc, CancellationToken ct) =>
            { await svc.DeleteUserAsync(id, ct); return Done(); }).RequirePermission(PlatformPermissions.SystemCompat);

        var sysRole = app.MapGroup("/api/admin/system/role").WithTags("AdminSystemRole").RequireAuthorization();
        sysRole.MapGet("/list", async (AdminService svc, CancellationToken ct) =>
            Ok(await svc.CatalogAsync("roles", ct))).RequirePermission(PlatformPermissions.SystemCompat);
        sysRole.MapGet("/info", async (Guid id, AdminService svc, CancellationToken ct) =>
        {
            var roles = await svc.CatalogAsync("roles", ct);
            return Ok(roles.FirstOrDefault(r => r.Id == id));
        }).RequirePermission(PlatformPermissions.SystemCompat);
        sysRole.MapPost("/save", async (CatalogRequest req, AdminService svc, CancellationToken ct) =>
            Ok(await svc.SaveCatalogAsync("roles", null, req, ct))).RequirePermission(PlatformPermissions.SystemCompat);
        sysRole.MapPost("/update", async (Guid id, CatalogRequest req, AdminService svc, CancellationToken ct) =>
            Ok(await svc.SaveCatalogAsync("roles", id, req, ct))).RequirePermission(PlatformPermissions.SystemCompat);
        sysRole.MapGet("/delete", async (Guid id, AdminService svc, CancellationToken ct) =>
            { await svc.DeleteCatalogAsync("roles", id, ct); return Done(); }).RequirePermission(PlatformPermissions.SystemCompat);
        sysRole.MapGet("/menu", async (AdminService svc, CancellationToken ct) =>
            Ok(await svc.MenusAsync(true, ct))).RequirePermission(PlatformPermissions.SystemCompat);
        sysRole.MapGet("/testMenu", async (AdminService svc, CancellationToken ct) =>
            Ok(await svc.MenusAsync(false, ct))).RequirePermission(PlatformPermissions.SystemCompat);

        var sysLog = app.MapGroup("/api/admin/system/log").WithTags("AdminSystemLog").RequireAuthorization();
        sysLog.MapGet("/list", async (AdminService svc, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await svc.AuditsAsync(page, size, ct))).RequirePermission(PlatformPermissions.SystemCompat);
        sysLog.MapGet("/info", async (long id, AdminService svc, CancellationToken ct) =>
        {
            var logs = await svc.AuditsAsync(1, 100, ct);
            return Ok(logs.Items.FirstOrDefault(l => l.Id == id));
        }).RequirePermission(PlatformPermissions.SystemCompat);
        sysLog.MapPost("/save", () => Done()).RequirePermission(PlatformPermissions.SystemCompat);
        sysLog.MapPost("/update", () => Done()).RequirePermission(PlatformPermissions.SystemCompat);
        sysLog.MapGet("/delete", () => Done()).RequirePermission(PlatformPermissions.SystemCompat);

        // 3. System Config
        var cfg = app.MapGroup("/api/admin/system/config").WithTags("AdminConfig").RequireAuthorization();
        cfg.MapPost("/save/form", async (ConfigSaveFormRequest req, IPlatformService s, CancellationToken ct) =>
            { await s.SaveConfigFormAsync(req, ct); return Done(); }).RequirePermission(PlatformPermissions.ConfigManage);
        cfg.MapGet("/check", async (string name, IPlatformService s, CancellationToken ct) =>
            Ok(await s.CheckConfigExistsAsync(name, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        cfg.MapPost("/saveuniq", async (string key, string value, IPlatformService s, CancellationToken ct) =>
            { await s.SaveConfigUniqAsync(key, value, ct); return Done(); }).RequirePermission(PlatformPermissions.ConfigManage);
        cfg.MapGet("/getuniq", async (string key, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetConfigUniqAsync(key, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        cfg.MapGet("/info", async (IPlatformService s, CancellationToken ct, Guid? formId = null) =>
            Ok(await s.GetConfigInfoAsync(formId, ct))).RequirePermission(PlatformPermissions.ConfigManage);

        // 4. Form Temp
        var form = app.MapGroup("/api/admin/system/form/temp").WithTags("AdminFormTemp").RequireAuthorization();
        form.MapGet("/list", async (IPlatformService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetFormTempListAsync(keywords, page, size, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        form.MapGet("/info", async (Guid id, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetFormTempInfoAsync(id, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        form.MapPost("/save", async (FormTempRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveFormTempAsync(req, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        form.MapPost("/update", async (FormTempRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveFormTempAsync(req, ct))).RequirePermission(PlatformPermissions.ConfigManage);

        // 5. Group & GroupData
        var grp = app.MapGroup("/api/admin/system/group").WithTags("AdminGroup").RequireAuthorization();
        grp.MapGet("/list", async (IPlatformService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetGroupListAsync(keywords, page, size, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        grp.MapGet("/info", async (Guid id, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetGroupInfoAsync(id, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        grp.MapPost("/save", async (GroupRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveGroupAsync(req, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        grp.MapPost("/update", async (GroupRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveGroupAsync(req, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        grp.MapGet("/delete", async (Guid id, IPlatformService s, CancellationToken ct) =>
            { await s.DeleteGroupAsync(id, ct); return Done(); }).RequirePermission(PlatformPermissions.ConfigManage);

        var grpData = app.MapGroup("/api/admin/system/group/data").WithTags("AdminGroupData").RequireAuthorization();
        grpData.MapGet("/list", async (IPlatformService s, CancellationToken ct, Guid? gid = null, int page = 1, int size = 20) =>
            Ok(await s.GetGroupDataListAsync(gid, page, size, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        grpData.MapGet("/info", async (Guid id, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetGroupDataInfoAsync(id, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        grpData.MapPost("/save", async (GroupDataRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveGroupDataAsync(req, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        grpData.MapPost("/update", async (GroupDataRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveGroupDataAsync(req, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        grpData.MapGet("/delete", async (Guid id, IPlatformService s, CancellationToken ct) =>
            { await s.DeleteGroupDataAsync(id, ct); return Done(); }).RequirePermission(PlatformPermissions.ConfigManage);

        // 6. Notice
        var notice = app.MapGroup("/api/admin/system/notice").WithTags("AdminNotice").RequireAuthorization();
        notice.MapGet("/list", async (IPlatformService s, CancellationToken ct, int? type = null, int page = 1, int size = 20) =>
            Ok(await s.GetNoticeListAsync(type, page, size, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        notice.MapGet("/info", async (Guid id, IPlatformService s, CancellationToken ct) =>
            Ok(await s.GetNoticeInfoAsync(id, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        notice.MapPost("/save", async (NotificationRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveNoticeAsync(req, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        notice.MapPost("/update", async (NotificationRequest req, IPlatformService s, CancellationToken ct) =>
            Ok(await s.SaveNoticeAsync(req, ct))).RequirePermission(PlatformPermissions.ConfigManage);
        notice.MapGet("/delete", async (Guid id, IPlatformService s, CancellationToken ct) =>
            { await s.DeleteNoticeAsync(id, ct); return Done(); }).RequirePermission(PlatformPermissions.ConfigManage);

        // 7. Payment Callback
        var payCb = app.MapGroup("/api/admin/payment/callback").WithTags("AdminPaymentCallback");
        payCb.MapPost("/wechat", async (HttpRequest http, IPlatformService s, CancellationToken ct) =>
        {
            using var reader = new StreamReader(http.Body, Encoding.UTF8);
            var body = await reader.ReadToEndAsync(ct);
            var xml = await s.HandleWechatXmlCallbackAsync(body, ct);
            return Results.Content(xml, "application/xml", Encoding.UTF8);
        }).AllowAnonymous();
        payCb.MapPost("/alipay", async (PaymentCallbackRequest req, IPlatformService s, CancellationToken ct) =>
            { await s.HandlePaymentCallbackAsync("alipay", req, ct); return Done(); }).AllowAnonymous();

        app.MapPost("/api/front/pay/notify/wechat", async (HttpRequest http, IPlatformService s, CancellationToken ct) =>
        {
            using var reader = new StreamReader(http.Body, Encoding.UTF8);
            var body = await reader.ReadToEndAsync(ct);
            var xml = await s.HandleWechatXmlCallbackAsync(body, ct);
            return Results.Content(xml, "application/xml", Encoding.UTF8);
        }).WithTags("ShopOrder").AllowAnonymous();

        return app;
    }
}
