using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Data.Context;
using Aether.Modules.Product.Dtos;
using Aether.Modules.Product.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Product.Repositories;

public interface IProductRepository
{
    Task<List<StoreCategory>> GetActiveCategoriesAsync(Guid tenantId, CancellationToken ct);
    Task<Page<ProductListItemDto>> GetProductsPageAsync(
        Guid tenantId, Guid? categoryId, string? keyword, bool? isNew,
        string? priceOrder, string? salesOrder, int? groomType, int page, int size, CancellationToken ct);
    Task<List<ProductListItemDto>> GetFlaggedProductsAsync(Guid tenantId, string flag, int take, CancellationToken ct);
    Task<StoreProduct?> GetProductByIdAsync(Guid tenantId, Guid id, CancellationToken ct);
    Task IncrementBrowseAsync(Guid tenantId, Guid id, CancellationToken ct);
    Task<List<StoreProductAttr>> GetProductAttrsAsync(Guid tenantId, Guid productId, CancellationToken ct);
    Task<List<StoreProductAttrValue>> GetProductAttrValuesAsync(Guid tenantId, Guid productId, CancellationToken ct);
    Task<bool> IsCollectedAsync(Guid tenantId, Guid userId, Guid productId, CancellationToken ct);
    Task<ProductReplySummaryDto> GetReplySummaryAsync(Guid tenantId, Guid productId, CancellationToken ct);
    Task<Page<ProductReplyDto>> GetReplyPageAsync(Guid tenantId, Guid productId, int type, int page, int size, CancellationToken ct);

    Task<Page<CartItemDto>> GetCartPageAsync(Guid tenantId, Guid userId, bool isValid, int page, int size, CancellationToken ct);
    Task<int> GetCartCountAsync(Guid tenantId, Guid userId, bool countSum, CancellationToken ct);
    Task<Guid> SaveCartAsync(Guid tenantId, Guid userId, Guid productId, int cartNum, string? attrUnique, bool isNew, Guid? seckillId, CancellationToken ct, string? cartType = null);
    Task UpdateCartNumAsync(Guid tenantId, Guid userId, Guid cartId, int number, CancellationToken ct);
    Task DeleteCartAsync(Guid tenantId, Guid userId, Guid[] ids, CancellationToken ct);
    Task ResetCartAsync(Guid tenantId, Guid userId, CartResetRequest req, CancellationToken ct);

    Task<Page<ProductCollectDto>> GetCollectPageAsync(Guid tenantId, Guid userId, int page, int size, CancellationToken ct);
    Task AddCollectAsync(Guid tenantId, Guid userId, Guid productId, string category, CancellationToken ct);
    Task AddCollectBatchAsync(Guid tenantId, Guid userId, Guid[] productIds, string category, CancellationToken ct);
    Task RemoveCollectAsync(Guid tenantId, Guid userId, Guid productId, string category, CancellationToken ct);
}

public sealed class ProductRepository(AppDbContext db) : IProductRepository
{
    public Task<List<StoreCategory>> GetActiveCategoriesAsync(Guid tenantId, CancellationToken ct) =>
        db.Set<StoreCategory>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Type == 1 && x.Status)
            .OrderBy(x => x.Sort)
            .ToListAsync(ct);

    public async Task<Page<ProductListItemDto>> GetProductsPageAsync(
        Guid tenantId, Guid? categoryId, string? keyword, bool? isNew,
        string? priceOrder, string? salesOrder, int? groomType, int page, int size, CancellationToken ct)
    {
        var query = db.Set<StoreProduct>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.IsShow && !x.IsDel);

        if (categoryId.HasValue && categoryId.Value != Guid.Empty)
            query = query.Where(x => x.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(keyword))
            query = query.Where(x => x.StoreName.Contains(keyword) || x.Keyword.Contains(keyword));

        if (isNew == true)
            query = query.Where(x => x.IsNew);

        query = groomType switch
        {
            1 => query.Where(x => x.IsBest),
            2 => query.Where(x => x.IsHot),
            3 => query.Where(x => x.IsNew),
            4 => query.Where(x => x.IsBenefit),
            _ => query
        };

        var total = await query.LongCountAsync(ct);

        IOrderedQueryable<StoreProduct> ordered;
        if (string.Equals(priceOrder, "asc", StringComparison.OrdinalIgnoreCase))
            ordered = query.OrderBy(x => x.Price);
        else if (string.Equals(priceOrder, "desc", StringComparison.OrdinalIgnoreCase))
            ordered = query.OrderByDescending(x => x.Price);
        else if (string.Equals(salesOrder, "asc", StringComparison.OrdinalIgnoreCase))
            ordered = query.OrderBy(x => x.Sales);
        else if (string.Equals(salesOrder, "desc", StringComparison.OrdinalIgnoreCase))
            ordered = query.OrderByDescending(x => x.Sales);
        else
            ordered = query.OrderByDescending(x => x.Sort).ThenByDescending(x => x.CreatedAt);

        var items = await ordered
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new ProductListItemDto(
                x.Id, x.Image, x.StoreName, x.StoreInfo, x.Price, x.OtPrice, x.VipPrice,
                x.Sales + x.Ficti, x.Stock, x.UnitName, x.IsHot, x.IsNew, x.IsBest, x.IsBenefit))
            .ToListAsync(ct);

        return new Page<ProductListItemDto>(items, total, page, size);
    }

    public Task<List<ProductListItemDto>> GetFlaggedProductsAsync(Guid tenantId, string flag, int take, CancellationToken ct)
    {
        var query = db.Set<StoreProduct>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.IsShow && !x.IsDel);

        query = flag switch
        {
            "best" => query.Where(x => x.IsBest),
            "new" => query.Where(x => x.IsNew),
            "benefit" => query.Where(x => x.IsBenefit),
            "hot" => query.Where(x => x.IsHot),
            _ => query
        };

        return query
            .OrderByDescending(x => x.Sort)
            .ThenByDescending(x => x.CreatedAt)
            .Take(take)
            .Select(x => new ProductListItemDto(
                x.Id, x.Image, x.StoreName, x.StoreInfo, x.Price, x.OtPrice, x.VipPrice,
                x.Sales + x.Ficti, x.Stock, x.UnitName, x.IsHot, x.IsNew, x.IsBest, x.IsBenefit))
            .ToListAsync(ct);
    }

    public Task<StoreProduct?> GetProductByIdAsync(Guid tenantId, Guid id, CancellationToken ct) =>
        db.Set<StoreProduct>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id && !x.IsDel, ct);

    public Task IncrementBrowseAsync(Guid tenantId, Guid id, CancellationToken ct) =>
        db.Set<StoreProduct>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Browse, x => x.Browse + 1), ct);

    public Task<List<StoreProductAttr>> GetProductAttrsAsync(Guid tenantId, Guid productId, CancellationToken ct) =>
        db.Set<StoreProductAttr>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.ProductId == productId)
            .ToListAsync(ct);

    public Task<List<StoreProductAttrValue>> GetProductAttrValuesAsync(Guid tenantId, Guid productId, CancellationToken ct) =>
        db.Set<StoreProductAttrValue>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.ProductId == productId && !x.IsDel)
            .ToListAsync(ct);

    public Task<bool> IsCollectedAsync(Guid tenantId, Guid userId, Guid productId, CancellationToken ct) =>
        db.Set<StoreProductRelation>()
            .AsNoTracking()
            .AnyAsync(x => x.TenantId == tenantId && x.UserId == userId && x.ProductId == productId && x.Type == "collect", ct);

    public async Task<ProductReplySummaryDto> GetReplySummaryAsync(Guid tenantId, Guid productId, CancellationToken ct)
    {
        var baseQuery = db.Set<StoreProductReply>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.ProductId == productId && !x.IsDel);

        var sum = await baseQuery.CountAsync(ct);
        var good = await baseQuery.CountAsync(x => x.ProductScore >= 4, ct);
        var mid = await baseQuery.CountAsync(x => x.ProductScore == 3, ct);
        var poor = await baseQuery.CountAsync(x => x.ProductScore <= 2, ct);
        var chance = sum == 0 ? "100%" : $"{Math.Round(good * 100.0 / sum, 0)}%";
        return new ProductReplySummaryDto(sum, good, mid, poor, chance);
    }

    public async Task<Page<ProductReplyDto>> GetReplyPageAsync(Guid tenantId, Guid productId, int type, int page, int size, CancellationToken ct)
    {
        var query = db.Set<StoreProductReply>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.ProductId == productId && !x.IsDel);

        query = type switch
        {
            1 => query.Where(x => x.ProductScore >= 4),
            2 => query.Where(x => x.ProductScore == 3),
            3 => query.Where(x => x.ProductScore <= 2),
            _ => query
        };

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new ProductReplyDto(
                x.Id, x.ProductScore, x.ServiceScore, x.Comment, x.Pics,
                x.MerchantReplyContent, x.MerchantReplyTime, x.Nickname, x.Avatar, x.Sku, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<ProductReplyDto>(items, total, page, size);
    }

    public async Task<Page<CartItemDto>> GetCartPageAsync(Guid tenantId, Guid userId, bool isValid, int page, int size, CancellationToken ct)
    {
        var query = from c in db.Set<StoreCart>().AsNoTracking()
                    join p in db.Set<StoreProduct>().AsNoTracking() on c.ProductId equals p.Id
                    where c.TenantId == tenantId && c.UserId == userId && !c.IsNew && c.Status
                          && (isValid ? (p.IsShow && !p.IsDel && p.Stock > 0) : (!p.IsShow || p.IsDel || p.Stock <= 0))
                    select new { Cart = c, Product = p };

        var total = await query.LongCountAsync(ct);
        var rows = await query
            .OrderByDescending(x => x.Cart.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);

        var productIds = rows.Select(x => x.Product.Id).Distinct().ToArray();
        var attrValues = await db.Set<StoreProductAttrValue>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && productIds.Contains(x.ProductId) && !x.IsDel)
            .ToListAsync(ct);

        var items = rows.Select(x =>
        {
            var sku = attrValues.FirstOrDefault(a => a.ProductId == x.Product.Id && a.Unique == x.Cart.ProductAttrUnique);
            return new CartItemDto(
                x.Cart.Id,
                x.Product.Id,
                x.Cart.ProductAttrUnique,
                x.Cart.CartNum,
                x.Product.StoreName,
                sku is not null && !string.IsNullOrEmpty(sku.Image) ? sku.Image : x.Product.Image,
                sku?.Suk ?? "默认规格",
                sku?.Price ?? x.Product.Price,
                x.Product.VipPrice,
                sku?.Stock ?? x.Product.Stock,
                x.Product.IsShow && !x.Product.IsDel && (sku?.Stock ?? x.Product.Stock) > 0);
        }).ToList();

        return new Page<CartItemDto>(items, total, page, size);
    }

    public async Task<int> GetCartCountAsync(Guid tenantId, Guid userId, bool countSum, CancellationToken ct)
    {
        var query = db.Set<StoreCart>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && !x.IsNew && x.Status);

        return countSum
            ? await query.SumAsync(x => (int?)x.CartNum, ct) ?? 0
            : await query.CountAsync(ct);
    }

    public async Task<Guid> SaveCartAsync(Guid tenantId, Guid userId, Guid productId, int cartNum, string? attrUnique, bool isNew, Guid? seckillId, CancellationToken ct, string? cartType = null)
    {
        var product = await db.Set<StoreProduct>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == productId && x.IsShow && !x.IsDel, ct)
            ?? throw new AppException(404, "商品不存在或已下架");

        var resolvedType = !string.IsNullOrWhiteSpace(cartType)
            ? cartType
            : (seckillId.HasValue ? $"seckill:{seckillId.Value}" : "product");

        var unique = attrUnique ?? string.Empty;
        if (!isNew)
        {
            var existing = await db.Set<StoreCart>()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && !x.IsNew && x.Status
                                          && x.Type == resolvedType && x.ProductId == productId && x.ProductAttrUnique == unique, ct);
            if (existing is not null)
            {
                existing.CartNum += cartNum;
                existing.UpdatedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(ct);
                return existing.Id;
            }
        }

        var cart = new StoreCart
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            Type = resolvedType,
            ProductId = product.Id,
            ProductAttrUnique = unique,
            CartNum = cartNum,
            IsNew = isNew,
            Status = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.Set<StoreCart>().Add(cart);
        await db.SaveChangesAsync(ct);
        return cart.Id;
    }

    public async Task UpdateCartNumAsync(Guid tenantId, Guid userId, Guid cartId, int number, CancellationToken ct)
    {
        var affected = await db.Set<StoreCart>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == cartId && x.Status)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.CartNum, number)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "购物车记录不存在");
    }

    public Task DeleteCartAsync(Guid tenantId, Guid userId, Guid[] ids, CancellationToken ct) =>
        db.Set<StoreCart>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && ids.Contains(x.Id))
            .ExecuteDeleteAsync(ct);

    public async Task ResetCartAsync(Guid tenantId, Guid userId, CartResetRequest req, CancellationToken ct)
    {
        var affected = await db.Set<StoreCart>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == req.Id && x.ProductId == req.ProductId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.CartNum, req.Num)
                .SetProperty(x => x.ProductAttrUnique, req.Unique)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "购物车记录不存在");
    }

    public async Task<Page<ProductCollectDto>> GetCollectPageAsync(Guid tenantId, Guid userId, int page, int size, CancellationToken ct)
    {
        var query = from r in db.Set<StoreProductRelation>().AsNoTracking()
                    join p in db.Set<StoreProduct>().AsNoTracking() on r.ProductId equals p.Id
                    where r.TenantId == tenantId && r.UserId == userId && r.Type == "collect" && !p.IsDel
                    select new { Relation = r, Product = p };

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.Relation.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new ProductCollectDto(
                x.Relation.Id, x.Product.Id, x.Product.StoreName, x.Product.Image,
                x.Product.Price, x.Product.OtPrice, x.Product.Sales + x.Product.Ficti, x.Product.IsShow))
            .ToListAsync(ct);
        return new Page<ProductCollectDto>(items, total, page, size);
    }

    public async Task AddCollectAsync(Guid tenantId, Guid userId, Guid productId, string category, CancellationToken ct)
    {
        var exists = await db.Set<StoreProductRelation>()
            .AnyAsync(x => x.TenantId == tenantId && x.UserId == userId && x.ProductId == productId && x.Type == "collect" && x.Category == category, ct);
        if (exists) return;

        db.Set<StoreProductRelation>().Add(new StoreProductRelation
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            UserId = userId,
            ProductId = productId,
            Type = "collect",
            Category = category,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task AddCollectBatchAsync(Guid tenantId, Guid userId, Guid[] productIds, string category, CancellationToken ct)
    {
        var existing = await db.Set<StoreProductRelation>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && productIds.Contains(x.ProductId) && x.Type == "collect" && x.Category == category)
            .Select(x => x.ProductId)
            .ToListAsync(ct);

        var toAdd = productIds.Except(existing).ToArray();
        if (toAdd.Length == 0) return;

        var now = DateTimeOffset.UtcNow;
        foreach (var pid in toAdd)
        {
            db.Set<StoreProductRelation>().Add(new StoreProductRelation
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                UserId = userId,
                ProductId = pid,
                Type = "collect",
                Category = category,
                CreatedAt = now,
                UpdatedAt = now
            });
        }
        await db.SaveChangesAsync(ct);
    }

    public Task RemoveCollectAsync(Guid tenantId, Guid userId, Guid productId, string category, CancellationToken ct) =>
        db.Set<StoreProductRelation>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.ProductId == productId && x.Type == "collect" && x.Category == category)
            .ExecuteDeleteAsync(ct);
}
