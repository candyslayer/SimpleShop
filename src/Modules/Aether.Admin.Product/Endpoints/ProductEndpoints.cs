using Aether.Modules.Member.Auth;
using Aether.Modules.Product.Dtos;
using Aether.Modules.Product.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Product.Endpoints;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Home
        var home = app.MapGroup("/api/front").WithTags("ShopHome");

        home.MapGet("/index", async (IProductService service, CancellationToken ct) =>
            Ok(await service.GetHomeIndexAsync(ct)))
            .AllowAnonymous();

        home.MapGet("/groom/list/{type:int}", async (int type, IProductService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetGroomListAsync(type, page, size, ct)))
            .AllowAnonymous();

        home.MapGet("/search/keyword", (IProductService service) =>
            Ok(service.GetHotSearchKeywords()))
            .AllowAnonymous();

        home.MapGet("/share", (IProductService service) =>
            Ok(service.GetShareConfig()))
            .AllowAnonymous();

        // 2. Product & Category & Reply
        var prod = app.MapGroup("/api/front").WithTags("ShopProduct");

        prod.MapGet("/category", async (IProductService service, CancellationToken ct) =>
            Ok(await service.GetCategoryTreeAsync(ct)))
            .AllowAnonymous();

        prod.MapGet("/products", async (
            IProductService service, CancellationToken ct,
            Guid? cid = null, string? keyword = null, bool? news = null,
            string? priceOrder = null, string? salesOrder = null, int page = 1, int size = 20) =>
            Ok(await service.GetProductsPageAsync(cid, keyword, news, priceOrder, salesOrder, page, size, ct)))
            .AllowAnonymous();

        prod.MapGet("/product/detail/{id:guid}", async (Guid id, IProductService service, CancellationToken ct) =>
            Ok(await service.GetProductDetailAsync(id, ct)))
            .AllowAnonymous();

        prod.MapGet("/product/hot", async (IProductService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetHotProductsAsync(page, size, ct)))
            .AllowAnonymous();

        prod.MapGet("/reply/config/{id:guid}", async (Guid id, IProductService service, CancellationToken ct) =>
            Ok(await service.GetReplySummaryAsync(id, ct)))
            .AllowAnonymous();

        prod.MapGet("/reply/list/{id:guid}", async (Guid id, IProductService service, CancellationToken ct, int type = 0, int page = 1, int size = 20) =>
            Ok(await service.GetReplyPageAsync(id, type, page, size, ct)))
            .AllowAnonymous();

        // 3. Cart
        var cart = app.MapGroup("/api/front/cart").WithTags("ShopCart");

        cart.MapGet("/list", async (IProductService service, CancellationToken ct, bool isValid = true, int page = 1, int size = 20) =>
            Ok(await service.GetCartPageAsync(isValid, page, size, ct)))
            .RequireShopAuth();

        cart.MapGet("/count", async (IProductService service, CancellationToken ct, bool numType = false) =>
            Ok(await service.GetCartCountAsync(numType, ct)))
            .RequireShopAuth();

        cart.MapPost("/save", async (Guid productId, IProductService service, CancellationToken ct, int cartNum = 1, string? productAttrUnique = null, bool isNew = false, Guid? seckillId = null) =>
            Ok(await service.SaveCartAsync(productId, cartNum, productAttrUnique, isNew, seckillId, ct)))
            .RequireShopAuth();

        cart.MapPost("/num", async (Guid id, int number, IProductService service, CancellationToken ct) =>
        {
            await service.UpdateCartNumAsync(id, number, ct);
            return Done();
        }).RequireShopAuth();

        cart.MapPost("/delete", async (string ids, IProductService service, CancellationToken ct) =>
        {
            await service.DeleteCartAsync(ids, ct);
            return Done();
        }).RequireShopAuth();

        cart.MapPost("/resetcart", async (CartResetRequest request, IProductService service, CancellationToken ct) =>
        {
            await service.ResetCartAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        // 4. Collect
        var collect = app.MapGroup("/api/front/collect").WithTags("ShopCollect");

        collect.MapGet("/user", async (IProductService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetCollectPageAsync(page, size, ct)))
            .RequireShopAuth();

        collect.MapPost("/add", async (CollectRequest request, IProductService service, CancellationToken ct) =>
        {
            await service.AddCollectAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        collect.MapPost("/all", async (CollectBatchRequest request, IProductService service, CancellationToken ct) =>
        {
            await service.AddCollectBatchAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        collect.MapPost("/del", async (CollectRequest request, IProductService service, CancellationToken ct) =>
        {
            await service.RemoveCollectAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        return app;
    }
}
