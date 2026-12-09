using Aether.Framework.Permissions;
using Aether.Modules.Product.Dtos;
using Aether.Modules.Product.Permissions;
using Aether.Modules.Product.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Product.Endpoints;

public static class ProductAdminEndpoints
{
    public static IEndpointRouteBuilder MapProductAdminEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Category
        var cat = app.MapGroup("/api/admin/category").WithTags("AdminCategory").RequireAuthorization();

        cat.MapGet("/list", async (IProductAdminService service, CancellationToken ct, int? type = null, bool? status = null, Guid? pid = null, string? name = null, int page = 1, int size = 20) =>
            Ok(await service.GetCategoryListAsync(type, status, pid, name, page, size, ct)))
            .RequirePermission(ProductAdminPermissions.CategoryQuery);

        cat.MapGet("/list/tree", async (IProductAdminService service, CancellationToken ct, int? type = null, bool? status = null) =>
            Ok(await service.GetCategoryTreeAsync(type, status, ct)))
            .RequirePermission(ProductAdminPermissions.CategoryQuery);

        cat.MapGet("/list/ids", async (string ids, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.GetCategoryByIdsAsync(ids, ct)))
            .RequirePermission(ProductAdminPermissions.CategoryQuery);

        cat.MapGet("/info", async (Guid id, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.GetCategoryInfoAsync(id, ct)))
            .RequirePermission(ProductAdminPermissions.CategoryQuery);

        cat.MapPost("/save", async (string name, IProductAdminService service, CancellationToken ct, Guid? pid = null, int type = 1, string? url = null, string? extra = null, bool status = true, int sort = 0) =>
            Ok(await service.SaveCategoryAsync(null, pid, name, type, url, extra, status, sort, ct)))
            .RequirePermission(ProductAdminPermissions.CategoryManage);

        cat.MapPost("/update", async (Guid id, string name, IProductAdminService service, CancellationToken ct, Guid? pid = null, int type = 1, string? url = null, string? extra = null, bool status = true, int sort = 0) =>
            Ok(await service.SaveCategoryAsync(id, pid, name, type, url, extra, status, sort, ct)))
            .RequirePermission(ProductAdminPermissions.CategoryManage);

        cat.MapGet("/delete", async (Guid id, IProductAdminService service, CancellationToken ct) =>
        {
            await service.DeleteCategoryAsync(id, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.CategoryManage);

        // 2. Product
        var prod = app.MapGroup("/api/admin/store/product").WithTags("AdminProduct").RequireAuthorization();

        prod.MapGet("/list", async (IProductAdminService service, CancellationToken ct, Guid? cateId = null, string? keywords = null, int type = 1, int page = 1, int size = 20) =>
            Ok(await service.GetProductListAsync(cateId, keywords, type, page, size, ct)))
            .RequirePermission(ProductAdminPermissions.ProductQuery);

        prod.MapGet("/tabs/headers", async (IProductAdminService service, CancellationToken ct) =>
            Ok(await service.GetProductHeadersAsync(ct)))
            .RequirePermission(ProductAdminPermissions.ProductQuery);

        prod.MapGet("/info/{id:guid}", async (Guid id, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.GetProductInfoAsync(id, ct)))
            .RequirePermission(ProductAdminPermissions.ProductQuery);

        prod.MapPost("/save", async (AdminProductSaveRequest request, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.SaveProductAsync(request, ct)))
            .RequirePermission(ProductAdminPermissions.ProductManage);

        prod.MapPost("/update", async (AdminProductSaveRequest request, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.SaveProductAsync(request, ct)))
            .RequirePermission(ProductAdminPermissions.ProductManage);

        prod.MapGet("/delete/{id:guid}", async (Guid id, IProductAdminService service, CancellationToken ct) =>
        {
            await service.DeleteProductAsync(id, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.ProductManage);

        prod.MapGet("/putOnShell/{id:guid}", async (Guid id, IProductAdminService service, CancellationToken ct) =>
        {
            await service.SetProductShowAsync(id, true, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.ProductManage);

        prod.MapGet("/offShell/{id:guid}", async (Guid id, IProductAdminService service, CancellationToken ct) =>
        {
            await service.SetProductShowAsync(id, false, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.ProductManage);

        prod.MapGet("/stock", async (Guid[] idList, int num, int type, IProductAdminService service, CancellationToken ct) =>
        {
            await service.UpdateProductStockAsync(idList, num, type, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.ProductManage);

        prod.MapGet("/ficti/{id:guid}/{num:int}", async (Guid id, int num, IProductAdminService service, CancellationToken ct) =>
        {
            await service.UpdateProductFictiAsync(id, num, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.ProductManage);

        prod.MapPost("/importProduct", async (string url, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.ImportProductAsync(url, ct)))
            .RequirePermission(ProductAdminPermissions.ProductManage);

        // 3. Rule
        var rule = app.MapGroup("/api/admin/store/product/rule").WithTags("AdminProductRule").RequireAuthorization();

        rule.MapGet("/list", async (IProductAdminService service, CancellationToken ct, string? keywords = null, int page = 1, int size = 20) =>
            Ok(await service.GetRuleListAsync(keywords, page, size, ct)))
            .RequirePermission(ProductAdminPermissions.RuleManage);

        rule.MapGet("/info/{id:guid}", async (Guid id, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.GetRuleInfoAsync(id, ct)))
            .RequirePermission(ProductAdminPermissions.RuleManage);

        rule.MapPost("/save", async (AdminProductRuleRequest request, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.SaveRuleAsync(request, ct)))
            .RequirePermission(ProductAdminPermissions.RuleManage);

        rule.MapPost("/update", async (AdminProductRuleRequest request, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.SaveRuleAsync(request, ct)))
            .RequirePermission(ProductAdminPermissions.RuleManage);

        rule.MapGet("/delete/{ids}", async (string ids, IProductAdminService service, CancellationToken ct) =>
        {
            await service.DeleteRulesAsync(ids, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.RuleManage);

        // 4. Reply
        var reply = app.MapGroup("/api/admin/store/product/reply").WithTags("AdminProductReply").RequireAuthorization();

        reply.MapGet("/list", async (IProductAdminService service, CancellationToken ct, Guid? productId = null, int? isReply = null, string? nickname = null, int page = 1, int size = 20) =>
            Ok(await service.GetReplyListAsync(productId, isReply, nickname, page, size, ct)))
            .RequirePermission(ProductAdminPermissions.ReplyManage);

        reply.MapGet("/info/{id:guid}", async (Guid id, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.GetReplyInfoAsync(id, ct)))
            .RequirePermission(ProductAdminPermissions.ReplyManage);

        reply.MapPost("/save", async (AdminProductReplySaveRequest request, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.SaveReplyAsync(request, ct)))
            .RequirePermission(ProductAdminPermissions.ReplyManage);

        reply.MapPost("/update", async (AdminProductReplySaveRequest request, IProductAdminService service, CancellationToken ct) =>
            Ok(await service.SaveReplyAsync(request, ct)))
            .RequirePermission(ProductAdminPermissions.ReplyManage);

        reply.MapPost("/comment", async (AdminProductReplyCommentRequest request, IProductAdminService service, CancellationToken ct) =>
        {
            await service.ReplyCommentAsync(request, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.ReplyManage);

        reply.MapGet("/delete/{id:guid}", async (Guid id, IProductAdminService service, CancellationToken ct) =>
        {
            await service.DeleteReplyAsync(id, ct);
            return Done();
        }).RequirePermission(ProductAdminPermissions.ReplyManage);

        return app;
    }
}
