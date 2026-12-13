using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Modules.Member.Auth;
using Aether.Modules.Product.Dtos;
using Aether.Modules.Product.Repositories;

namespace Aether.Modules.Product.Services;

public interface IProductService
{
    Task<HomeIndexResponse> GetHomeIndexAsync(CancellationToken ct);
    Task<HomeGroomResponse> GetGroomListAsync(int type, int page, int size, CancellationToken ct);
    List<string> GetHotSearchKeywords();
    ShareConfigResponse GetShareConfig();

    Task<List<CategoryTreeDto>> GetCategoryTreeAsync(CancellationToken ct);
    Task<Page<ProductListItemDto>> GetProductsPageAsync(Guid? cid, string? keyword, bool? news, string? priceOrder, string? salesOrder, int page, int size, CancellationToken ct);
    Task<ProductDetailResponse> GetProductDetailAsync(Guid id, CancellationToken ct);
    Task<Page<ProductListItemDto>> GetHotProductsAsync(int page, int size, CancellationToken ct);
    Task<ProductReplySummaryDto> GetReplySummaryAsync(Guid id, CancellationToken ct);
    Task<Page<ProductReplyDto>> GetReplyPageAsync(Guid id, int type, int page, int size, CancellationToken ct);

    Task<Page<CartItemDto>> GetCartPageAsync(bool isValid, int page, int size, CancellationToken ct);
    Task<CartCountResponse> GetCartCountAsync(bool numType, CancellationToken ct);
    Task<CartSaveResponse> SaveCartAsync(Guid productId, int cartNum, string? productAttrUnique, bool isNew, Guid? seckillId, CancellationToken ct, string? cartType = null);
    Task UpdateCartNumAsync(Guid id, int number, CancellationToken ct);
    Task DeleteCartAsync(string ids, CancellationToken ct);
    Task ResetCartAsync(CartResetRequest req, CancellationToken ct);

    Task<Page<ProductCollectDto>> GetCollectPageAsync(int page, int size, CancellationToken ct);
    Task AddCollectAsync(CollectRequest req, CancellationToken ct);
    Task AddCollectBatchAsync(CollectBatchRequest req, CancellationToken ct);
    Task RemoveCollectAsync(CollectRequest req, CancellationToken ct);
}

public sealed class ProductService(
    IProductRepository repo,
    IShopCurrentUser currentUser,
    IShopTenantResolver tenantResolver) : IProductService
{
    public async Task<HomeIndexResponse> GetHomeIndexAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var best = await repo.GetFlaggedProductsAsync(tenantId, "best", 10, ct);
        var first = await repo.GetFlaggedProductsAsync(tenantId, "new", 10, ct);
        var benefit = await repo.GetFlaggedProductsAsync(tenantId, "benefit", 10, ct);
        var like = await repo.GetFlaggedProductsAsync(tenantId, "hot", 10, ct);

        return new HomeIndexResponse(
            Banner: [new HomeBannerItemDto("精选好物", "/assets/banner1.png", "/pages/goods_list/index")],
            Menus: [new HomeBannerItemDto("商品分类", "/assets/menu1.png", "/pages/goods_cate/goods_cate")],
            Roll: ["欢迎来到 SimpleShop 商城"],
            BastList: best,
            FirstList: first,
            Benefit: benefit,
            LikeInfo: like);
    }

    public async Task<HomeGroomResponse> GetGroomListAsync(int type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var list = await repo.GetProductsPageAsync(tenantId, null, null, null, null, null, type, page, size, ct);
        return new HomeGroomResponse([], list);
    }

    public List<string> GetHotSearchKeywords() => ["手机", "耳机", "智能手表", "数码配件"];

    public ShareConfigResponse GetShareConfig() => new("SimpleShop 商城", "精选好物，品质生活", "");

    public async Task<List<CategoryTreeDto>> GetCategoryTreeAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var flat = await repo.GetActiveCategoriesAsync(tenantId, ct);
        var map = flat.ToDictionary(
            x => x.Id,
            x => new CategoryTreeDto(x.Id, x.ParentId, x.Name, x.Url, x.Sort, []));

        var roots = new List<CategoryTreeDto>();
        foreach (var node in map.Values)
        {
            if (node.ParentId.HasValue && map.TryGetValue(node.ParentId.Value, out var parent))
                parent.Child.Add(node);
            else
                roots.Add(node);
        }
        return roots;
    }

    public Task<Page<ProductListItemDto>> GetProductsPageAsync(
        Guid? cid, string? keyword, bool? news, string? priceOrder, string? salesOrder, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        return repo.GetProductsPageAsync(tenantId, cid, keyword, news, priceOrder, salesOrder, null, page, size, ct);
    }

    public async Task<ProductDetailResponse> GetProductDetailAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var p = await repo.GetProductByIdAsync(tenantId, id, ct)
            ?? throw new AppException(404, "商品不存在");

        await repo.IncrementBrowseAsync(tenantId, id, ct);

        var attrs = await repo.GetProductAttrsAsync(tenantId, id, ct);
        var attrValues = await repo.GetProductAttrValuesAsync(tenantId, id, ct);
        var replySummary = await repo.GetReplySummaryAsync(tenantId, id, ct);

        var collected = currentUser.IsAuthenticated &&
            await repo.IsCollectedAsync(tenantId, currentUser.Identity.UserId, id, ct);

        var info = new ProductInfoDto(
            p.Id, p.Image, p.SliderImage, p.StoreName, p.StoreInfo, p.Keyword, p.CategoryId,
            p.Price, p.VipPrice, p.OtPrice, p.Postage, p.UnitName, p.Sales, p.Stock, p.Ficti,
            p.Browse, p.IsPostage, p.GiveIntegral, p.VideoLink, p.SpecType, p.Description);

        var attrDtos = attrs.Select(a => new ProductAttrDto(
            a.Id,
            a.AttrName,
            a.AttrValues.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList())).ToList();

        var valueDict = new Dictionary<string, ProductAttrValueDto>();
        foreach (var v in attrValues)
        {
            valueDict[v.Suk] = new ProductAttrValueDto(v.Id, v.Suk, v.Stock, v.Sales, v.Price, v.Image, v.Unique, v.OtPrice);
        }

        return new ProductDetailResponse(info, attrDtos, valueDict, collected, replySummary);
    }

    public Task<Page<ProductListItemDto>> GetHotProductsAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        return repo.GetProductsPageAsync(tenantId, null, null, null, null, null, 2, page, size, ct);
    }

    public Task<ProductReplySummaryDto> GetReplySummaryAsync(Guid id, CancellationToken ct)
        => repo.GetReplySummaryAsync(tenantResolver.ResolveTenantId(), id, ct);

    public Task<Page<ProductReplyDto>> GetReplyPageAsync(Guid id, int type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        return repo.GetReplyPageAsync(tenantResolver.ResolveTenantId(), id, type, page, size, ct);
    }

    public Task<Page<CartItemDto>> GetCartPageAsync(bool isValid, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        return repo.GetCartPageAsync(actor.TenantId, actor.UserId, isValid, page, size, ct);
    }

    public async Task<CartCountResponse> GetCartCountAsync(bool numType, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var count = await repo.GetCartCountAsync(actor.TenantId, actor.UserId, numType, ct);
        return new CartCountResponse(count);
    }

    public async Task<CartSaveResponse> SaveCartAsync(Guid productId, int cartNum, string? productAttrUnique, bool isNew, Guid? seckillId, CancellationToken ct, string? cartType = null)
    {
        if (cartNum < 1) throw new AppException(400, "商品数量必须大于 0");
        var actor = currentUser.Identity;
        var id = await repo.SaveCartAsync(actor.TenantId, actor.UserId, productId, cartNum, productAttrUnique, isNew, seckillId, ct, cartType);
        return new CartSaveResponse(id);
    }

    public Task UpdateCartNumAsync(Guid id, int number, CancellationToken ct)
    {
        if (number < 1) throw new AppException(400, "商品数量必须大于 0");
        var actor = currentUser.Identity;
        return repo.UpdateCartNumAsync(actor.TenantId, actor.UserId, id, number, ct);
    }

    public Task DeleteCartAsync(string ids, CancellationToken ct)
    {
        var parsed = ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : throw new AppException(400, "无效的购物车 ID"))
            .ToArray();
        Validation.Ids(parsed);
        var actor = currentUser.Identity;
        return repo.DeleteCartAsync(actor.TenantId, actor.UserId, parsed, ct);
    }

    public Task ResetCartAsync(CartResetRequest req, CancellationToken ct)
    {
        if (req.Num < 1) throw new AppException(400, "商品数量必须大于 0");
        var actor = currentUser.Identity;
        return repo.ResetCartAsync(actor.TenantId, actor.UserId, req, ct);
    }

    public Task<Page<ProductCollectDto>> GetCollectPageAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        return repo.GetCollectPageAsync(actor.TenantId, actor.UserId, page, size, ct);
    }

    public Task AddCollectAsync(CollectRequest req, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.AddCollectAsync(actor.TenantId, actor.UserId, req.Id, req.Category ?? "store", ct);
    }

    public Task AddCollectBatchAsync(CollectBatchRequest req, CancellationToken ct)
    {
        Validation.Ids(req.Id);
        var actor = currentUser.Identity;
        return repo.AddCollectBatchAsync(actor.TenantId, actor.UserId, req.Id, req.Category ?? "store", ct);
    }

    public Task RemoveCollectAsync(CollectRequest req, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.RemoveCollectAsync(actor.TenantId, actor.UserId, req.Id, req.Category ?? "store", ct);
    }
}
