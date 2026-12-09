using Aether.Framework.Permissions;
using Aether.Modules.Content.Dtos;
using Aether.Modules.Content.Permissions;
using Aether.Modules.Content.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Content.Endpoints;

public static class ContentAdminEndpoints
{
    public static IEndpointRouteBuilder MapContentAdminEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Article
        var article = app.MapGroup("/api/admin/article").WithTags("AdminArticle").RequireAuthorization();
        article.MapGet("/list", async (IContentAdminService s, CancellationToken ct, Guid? cid = null, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetArticleListAsync(cid, keywords, page, size, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        article.MapGet("/info", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetArticleInfoAsync(id, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        article.MapPost("/save", async (AdminArticleRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveArticleAsync(req, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        article.MapPost("/update", async (AdminArticleRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveArticleAsync(req, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        article.MapGet("/delete", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            { await s.DeleteArticleAsync(id, ct); return Done(); }).RequirePermission(ContentAdminPermissions.ContentManage);
        article.MapPost("/bind/product", async (AdminArticleBindProductRequest req, IContentAdminService s, CancellationToken ct) =>
            { await s.BindArticleProductAsync(req, ct); return Done(); }).RequirePermission(ContentAdminPermissions.ContentManage);

        // 2. City
        var city = app.MapGroup("/api/admin/system/city").WithTags("AdminCity").RequireAuthorization();
        city.MapGet("/list", async (IContentAdminService s, CancellationToken ct, int? parentId = null, string? name = null, int page = 1, int size = 20) =>
            Ok(await s.GetCityListAsync(parentId, name, page, size, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        city.MapGet("/list/tree", async (IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetCityTreeAsync(ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        city.MapGet("/info", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetCityInfoAsync(id, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        city.MapPost("/update", async (AdminCityUpdateRequest req, IContentAdminService s, CancellationToken ct) =>
            { await s.UpdateCityAsync(req, ct); return Done(); }).RequirePermission(ContentAdminPermissions.ContentManage);
        city.MapPost("/update/status", async (Guid id, bool status, IContentAdminService s, CancellationToken ct) =>
            { await s.UpdateCityStatusAsync(id, status, ct); return Done(); }).RequirePermission(ContentAdminPermissions.ContentManage);

        // 3. Customer Service
        var cs = app.MapGroup("/api/admin/store-service").WithTags("AdminCustomerService").RequireAuthorization();
        cs.MapGet("/list", async (IContentAdminService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetServiceListAsync(keywords, page, size, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        cs.MapGet("/info", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetServiceInfoAsync(id, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        cs.MapPost("/save", async (AdminServiceStaffRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveServiceAsync(req, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        cs.MapPost("/update", async (AdminServiceStaffRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveServiceAsync(req, ct))).RequirePermission(ContentAdminPermissions.ContentManage);
        cs.MapGet("/delete", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            { await s.DeleteServiceAsync(id, ct); return Done(); }).RequirePermission(ContentAdminPermissions.ContentManage);

        app.MapGroup("/api/admin/store-service-log").WithTags("AdminCustomerService").RequireAuthorization()
            .MapGet("/list", async (IContentAdminService s, CancellationToken ct, Guid? uid = null, Guid? toUid = null, int page = 1, int size = 20) =>
                Ok(await s.GetServiceLogListAsync(uid, toUid, page, size, ct)))
            .RequirePermission(ContentAdminPermissions.ContentManage);

        // 4. Attachment & Upload
        var att = app.MapGroup("/api/admin/system/attachment").WithTags("AdminAttachment").RequireAuthorization();
        att.MapGet("/list", async (IContentAdminService s, CancellationToken ct, Guid? pid = null, string? attType = null, int page = 1, int size = 20) =>
            Ok(await s.GetAttachmentListAsync(pid, attType, page, size, ct))).RequirePermission(ContentAdminPermissions.AttachmentManage);
        att.MapGet("/info/{id:guid}", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetAttachmentInfoAsync(id, ct))).RequirePermission(ContentAdminPermissions.AttachmentManage);
        att.MapPost("/save", async (AdminAttachmentSaveRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveAttachmentAsync(req, ct))).RequirePermission(ContentAdminPermissions.AttachmentManage);
        att.MapPost("/update", async (AdminAttachmentSaveRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveAttachmentAsync(req, ct))).RequirePermission(ContentAdminPermissions.AttachmentManage);
        att.MapGet("/delete/{ids}", async (string ids, IContentAdminService s, CancellationToken ct) =>
            { await s.DeleteAttachmentsAsync(ids, ct); return Done(); }).RequirePermission(ContentAdminPermissions.AttachmentManage);
        att.MapPost("/move", async (AdminAttachmentMoveRequest req, IContentAdminService s, CancellationToken ct) =>
            { await s.MoveAttachmentsAsync(req, ct); return Done(); }).RequirePermission(ContentAdminPermissions.AttachmentManage);

        var upload = app.MapGroup("/api/admin/upload").WithTags("AdminUpload").RequireAuthorization();
        upload.MapPost("/image", async (IFormFile multipart, IContentAdminService s, CancellationToken ct, string model = "admin", Guid? pid = null) =>
            Ok(await s.UploadAdminFileAsync(multipart, model, pid, true, ct)))
            .RequirePermission(ContentAdminPermissions.AttachmentManage).DisableAntiforgery();
        upload.MapPost("/file", async (IFormFile multipart, IContentAdminService s, CancellationToken ct, string model = "admin", Guid? pid = null) =>
            Ok(await s.UploadAdminFileAsync(multipart, model, pid, false, ct)))
            .RequirePermission(ContentAdminPermissions.AttachmentManage).DisableAntiforgery();
        upload.MapPost("/async", () => Done())
            .RequirePermission(ContentAdminPermissions.AttachmentManage);

        // 5. Store & Staff & Order Verify
        var store = app.MapGroup("/api/admin/system/store").WithTags("AdminStore").RequireAuthorization();
        store.MapGet("/list", async (IContentAdminService s, CancellationToken ct, int? status = null, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetStoreListAsync(status, keywords, page, size, ct))).RequirePermission(ContentAdminPermissions.StoreManage);
        store.MapGet("/info", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetStoreInfoAsync(id, ct))).RequirePermission(ContentAdminPermissions.StoreManage);
        store.MapPost("/save", async (AdminStoreRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveStoreAsync(req, ct))).RequirePermission(ContentAdminPermissions.StoreManage);
        store.MapPost("/update", async (AdminStoreRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveStoreAsync(req, ct))).RequirePermission(ContentAdminPermissions.StoreManage);
        store.MapGet("/delete", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            { await s.DeleteStoreAsync(id, ct); return Done(); }).RequirePermission(ContentAdminPermissions.StoreManage);
        store.MapGet("/update/status", async (Guid id, bool status, IContentAdminService s, CancellationToken ct) =>
            { await s.UpdateStoreStatusAsync(id, status, ct); return Done(); }).RequirePermission(ContentAdminPermissions.StoreManage);
        store.MapGet("/getCount", async (IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetStoreCountAsync(ct))).RequirePermission(ContentAdminPermissions.StoreManage);

        store.MapPost("/order/list", async (IContentAdminService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetStoreOrderListAsync(keywords, page, size, ct))).RequirePermission(ContentAdminPermissions.StoreManage);

        var staff = app.MapGroup("/api/admin/system/store/staff").WithTags("AdminStoreStaff").RequireAuthorization();
        staff.MapGet("/list", async (IContentAdminService s, CancellationToken ct, Guid? storeId = null, int page = 1, int size = 20) =>
            Ok(await s.GetStoreStaffListAsync(storeId, page, size, ct))).RequirePermission(ContentAdminPermissions.StoreManage);
        staff.MapGet("/info", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetStoreStaffInfoAsync(id, ct))).RequirePermission(ContentAdminPermissions.StoreManage);
        staff.MapPost("/save", async (AdminStoreStaffRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveStoreStaffAsync(req, ct))).RequirePermission(ContentAdminPermissions.StoreManage);
        staff.MapPost("/update", async (AdminStoreStaffRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveStoreStaffAsync(req, ct))).RequirePermission(ContentAdminPermissions.StoreManage);
        staff.MapGet("/delete", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            { await s.DeleteStoreStaffAsync(id, ct); return Done(); }).RequirePermission(ContentAdminPermissions.StoreManage);
        staff.MapGet("/update/status", async (Guid id, bool status, IContentAdminService s, CancellationToken ct) =>
            { await s.UpdateStoreStaffStatusAsync(id, status, ct); return Done(); }).RequirePermission(ContentAdminPermissions.StoreManage);

        // 6. Express & Shipping Templates
        var exp = app.MapGroup("/api/admin/express").WithTags("AdminExpress").RequireAuthorization();
        exp.MapGet("/list", async (IContentAdminService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetExpressListAsync(keywords, page, size, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        exp.MapGet("/info", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetExpressInfoAsync(id, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        exp.MapPost("/save", async (AdminExpressRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveExpressAsync(req, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        exp.MapPost("/update", async (AdminExpressRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveExpressAsync(req, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        exp.MapGet("/delete", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            { await s.DeleteExpressAsync(id, ct); return Done(); }).RequirePermission(ContentAdminPermissions.ExpressManage);

        var tpl = app.MapGroup("/api/admin/express/shipping/templates").WithTags("AdminShippingTemplate").RequireAuthorization();
        tpl.MapGet("/list", async (IContentAdminService s, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await s.GetShippingTemplateListAsync(keywords, page, size, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        tpl.MapGet("/info", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetShippingTemplateInfoAsync(id, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        tpl.MapPost("/save", async (AdminShippingTemplateRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveShippingTemplateAsync(req, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        tpl.MapPost("/update", async (AdminShippingTemplateRequest req, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.SaveShippingTemplateAsync(req, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        tpl.MapGet("/delete", async (Guid id, IContentAdminService s, CancellationToken ct) =>
            { await s.DeleteShippingTemplateAsync(id, ct); return Done(); }).RequirePermission(ContentAdminPermissions.ExpressManage);

        var ship = app.MapGroup("/api/admin/express/shipping").WithTags("AdminShippingTemplate").RequireAuthorization();
        ship.MapGet("/region/list", async (Guid tempId, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetShippingRegionListAsync(tempId, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);
        ship.MapGet("/free/list", async (Guid tempId, IContentAdminService s, CancellationToken ct) =>
            Ok(await s.GetShippingFreeListAsync(tempId, ct))).RequirePermission(ContentAdminPermissions.ExpressManage);

        // 7. Export Excel
        app.MapGroup("/api/admin/export/excel").WithTags("AdminExport").RequireAuthorization()
            .MapGet("/product", async (IContentAdminService s, CancellationToken ct) =>
            {
                var bytes = await s.ExportProductsCsvAsync(ct);
                return Results.File(bytes, "text/csv; charset=utf-8", $"products_{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
            }).RequirePermission(ContentAdminPermissions.ContentManage);

        return app;
    }
}
