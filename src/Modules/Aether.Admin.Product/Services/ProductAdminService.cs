using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Product.Dtos;
using Aether.Modules.Product.Entities;
using Aether.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Product.Services;

public interface IProductAdminService
{
    // Category
    Task<Page<AdminCategoryDto>> GetCategoryListAsync(int? type, bool? status, Guid? pid, string? name, int page, int size, CancellationToken ct);
    Task<List<CategoryTreeDto>> GetCategoryTreeAsync(int? type, bool? status, CancellationToken ct);
    Task<List<AdminCategoryDto>> GetCategoryByIdsAsync(string ids, CancellationToken ct);
    Task<AdminCategoryDto> GetCategoryInfoAsync(Guid id, CancellationToken ct);
    Task<AdminCategoryDto> SaveCategoryAsync(Guid? id, Guid? pid, string name, int type, string? url, string? extra, bool status, int sort, CancellationToken ct);
    Task DeleteCategoryAsync(Guid id, CancellationToken ct);

    // Product
    Task<Page<AdminProductListItemDto>> GetProductListAsync(Guid? cateId, string? keywords, int type, int page, int size, CancellationToken ct);
    Task<List<AdminProductHeaderDto>> GetProductHeadersAsync(CancellationToken ct);
    Task<AdminProductDetailDto> GetProductInfoAsync(Guid id, CancellationToken ct);
    Task<Guid> SaveProductAsync(AdminProductSaveRequest req, CancellationToken ct);
    Task DeleteProductAsync(Guid id, CancellationToken ct);
    Task SetProductShowAsync(Guid id, bool isShow, CancellationToken ct);
    Task UpdateProductStockAsync(Guid[] idList, int num, int type, CancellationToken ct);
    Task UpdateProductFictiAsync(Guid id, int num, CancellationToken ct);
    Task<Guid> ImportProductAsync(string url, CancellationToken ct);

    // Rule
    Task<Page<AdminProductRuleDto>> GetRuleListAsync(string? keywords, int page, int size, CancellationToken ct);
    Task<AdminProductRuleDto> GetRuleInfoAsync(Guid id, CancellationToken ct);
    Task<AdminProductRuleDto> SaveRuleAsync(AdminProductRuleRequest req, CancellationToken ct);
    Task DeleteRulesAsync(string ids, CancellationToken ct);

    // Reply
    Task<Page<ProductReplyDto>> GetReplyListAsync(Guid? productId, int? isReply, string? nickname, int page, int size, CancellationToken ct);
    Task<ProductReplyDto> GetReplyInfoAsync(Guid id, CancellationToken ct);
    Task<Guid> SaveReplyAsync(AdminProductReplySaveRequest req, CancellationToken ct);
    Task ReplyCommentAsync(AdminProductReplyCommentRequest req, CancellationToken ct);
    Task DeleteReplyAsync(Guid id, CancellationToken ct);
}

public sealed class ProductAdminService(AppDbContext db, ICurrentUser currentUser) : IProductAdminService
{
    public async Task<Page<AdminCategoryDto>> GetCategoryListAsync(int? type, bool? status, Guid? pid, string? name, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreCategory>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (type.HasValue) query = query.Where(x => x.Type == type.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);
        if (pid.HasValue) query = query.Where(x => x.ParentId == pid.Value);
        if (!string.IsNullOrWhiteSpace(name)) query = query.Where(x => x.Name.Contains(name));

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminCategoryDto(x.Id, x.ParentId, x.Name, x.Type, x.Url, x.Extra, x.Status, x.Sort))
            .ToListAsync(ct);
        return new Page<AdminCategoryDto>(items, total, page, size);
    }

    public async Task<List<CategoryTreeDto>> GetCategoryTreeAsync(int? type, bool? status, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreCategory>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (type.HasValue) query = query.Where(x => x.Type == type.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);

        var flat = await query.OrderBy(x => x.Sort).ToListAsync(ct);
        var map = flat.ToDictionary(x => x.Id, x => new CategoryTreeDto(x.Id, x.ParentId, x.Name, x.Url, x.Sort, []));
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

    public Task<List<AdminCategoryDto>> GetCategoryByIdsAsync(string ids, CancellationToken ct)
    {
        var parsed = ParseGuids(ids);
        var tenantId = currentUser.Snapshot.TenantId;
        return db.Set<StoreCategory>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && parsed.Contains(x.Id))
            .Select(x => new AdminCategoryDto(x.Id, x.ParentId, x.Name, x.Type, x.Url, x.Extra, x.Status, x.Sort))
            .ToListAsync(ct);
    }

    public async Task<AdminCategoryDto> GetCategoryInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<StoreCategory>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminCategoryDto(x.Id, x.ParentId, x.Name, x.Type, x.Url, x.Extra, x.Status, x.Sort))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "分类不存在");
    }

    public async Task<AdminCategoryDto> SaveCategoryAsync(Guid? id, Guid? pid, string name, int type, string? url, string? extra, bool status, int sort, CancellationToken ct)
    {
        Validation.Text(name, 64, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;

        StoreCategory entity;
        if (id.HasValue && id.Value != Guid.Empty)
        {
            entity = await db.Set<StoreCategory>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id.Value, ct)
                ?? throw new AppException(404, "分类不存在");
            entity.ParentId = pid;
            entity.Name = name;
            entity.Type = type;
            entity.Url = url ?? string.Empty;
            entity.Extra = extra ?? string.Empty;
            entity.Status = status;
            entity.Sort = sort;
            entity.UpdatedAt = now;
        }
        else
        {
            entity = new StoreCategory
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                ParentId = pid,
                Name = name,
                Type = type,
                Url = url ?? string.Empty,
                Extra = extra ?? string.Empty,
                Status = status,
                Sort = sort,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Set<StoreCategory>().Add(entity);
        }

        await db.SaveChangesAsync(ct);
        return new AdminCategoryDto(entity.Id, entity.ParentId, entity.Name, entity.Type, entity.Url, entity.Extra, entity.Status, entity.Sort);
    }

    public async Task DeleteCategoryAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreCategory>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "分类不存在");
    }

    public async Task<Page<AdminProductListItemDto>> GetProductListAsync(Guid? cateId, string? keywords, int type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreProduct>().AsNoTracking().Where(x => x.TenantId == tenantId);

        query = type switch
        {
            1 => query.Where(x => !x.IsDel && x.IsShow),
            2 => query.Where(x => !x.IsDel && !x.IsShow),
            3 => query.Where(x => !x.IsDel && x.Stock <= 0),
            4 => query.Where(x => !x.IsDel && x.Stock <= 5 && x.Stock > 0),
            5 => query.Where(x => x.IsDel),
            _ => query.Where(x => !x.IsDel)
        };

        if (cateId.HasValue && cateId.Value != Guid.Empty)
            query = query.Where(x => x.CategoryId == cateId.Value);

        if (!string.IsNullOrWhiteSpace(keywords))
            query = query.Where(x => x.StoreName.Contains(keywords) || x.Keyword.Contains(keywords));

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminProductListItemDto(
                x.Id, x.Image, x.StoreName, x.CategoryId, x.Price, x.Cost, x.OtPrice,
                x.Stock, x.Sales, x.Ficti, x.Sort, x.IsShow, x.IsHot, x.IsNew, x.IsBest, x.IsBenefit, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminProductListItemDto>(items, total, page, size);
    }

    public async Task<List<AdminProductHeaderDto>> GetProductHeadersAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var q = db.Set<StoreProduct>().AsNoTracking().Where(x => x.TenantId == tenantId);
        return
        [
            new("出售中商品", await q.CountAsync(x => !x.IsDel && x.IsShow, ct), 1),
            new("仓库中商品", await q.CountAsync(x => !x.IsDel && !x.IsShow, ct), 2),
            new("已售罄商品", await q.CountAsync(x => !x.IsDel && x.Stock <= 0, ct), 3),
            new("警戒库存", await q.CountAsync(x => !x.IsDel && x.Stock <= 5 && x.Stock > 0, ct), 4),
            new("商品回收站", await q.CountAsync(x => x.IsDel, ct), 5)
        ];
    }

    public async Task<AdminProductDetailDto> GetProductInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var p = await db.Set<StoreProduct>().AsNoTracking().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id, ct)
            ?? throw new AppException(404, "商品不存在");

        var attrs = await db.Set<StoreProductAttr>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.ProductId == id)
            .Select(x => new AdminProductAttrInput(x.AttrName, x.AttrValues))
            .ToListAsync(ct);

        var values = await db.Set<StoreProductAttrValue>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.ProductId == id && !x.IsDel)
            .Select(x => new ProductAttrValueDto(x.Id, x.Suk, x.Stock, x.Sales, x.Price, x.Image, x.Unique, x.OtPrice))
            .ToListAsync(ct);

        return new AdminProductDetailDto(
            p.Id, p.Image, p.SliderImage, p.StoreName, p.StoreInfo, p.Keyword, p.BarCode, p.CategoryId,
            p.Price, p.VipPrice, p.OtPrice, p.Cost, p.Postage, p.UnitName, p.Sort, p.Stock,
            p.IsShow, p.IsHot, p.IsBenefit, p.IsBest, p.IsNew, p.IsPostage, p.GiveIntegral,
            p.IsGood, p.Ficti, p.VideoLink, p.SpecType, p.Description, attrs, values);
    }

    public async Task<Guid> SaveProductAsync(AdminProductSaveRequest req, CancellationToken ct)
    {
        Validation.Text(req.StoreName, 128, "storeName");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        StoreProduct p;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            p = await db.Set<StoreProduct>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "商品不存在");
            await db.Set<StoreProductAttr>().Where(x => x.TenantId == tenantId && x.ProductId == p.Id).ExecuteDeleteAsync(ct);
            await db.Set<StoreProductAttrValue>().Where(x => x.TenantId == tenantId && x.ProductId == p.Id).ExecuteDeleteAsync(ct);
        }
        else
        {
            p = new StoreProduct { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<StoreProduct>().Add(p);
        }

        p.Image = req.Image;
        p.SliderImage = req.SliderImage;
        p.StoreName = req.StoreName;
        p.StoreInfo = req.StoreInfo;
        p.Keyword = req.Keyword;
        p.BarCode = req.BarCode;
        p.CategoryId = req.CategoryId;
        p.Price = req.Price;
        p.VipPrice = req.VipPrice;
        p.OtPrice = req.OtPrice;
        p.Cost = req.Cost;
        p.Postage = req.Postage;
        p.UnitName = req.UnitName;
        p.Sort = req.Sort;
        p.Stock = req.Stock;
        p.IsShow = req.IsShow;
        p.IsHot = req.IsHot;
        p.IsBenefit = req.IsBenefit;
        p.IsBest = req.IsBest;
        p.IsNew = req.IsNew;
        p.IsPostage = req.IsPostage;
        p.GiveIntegral = req.GiveIntegral;
        p.IsGood = req.IsGood;
        p.Ficti = req.Ficti;
        p.VideoLink = req.VideoLink;
        p.SpecType = req.SpecType;
        p.Description = req.Description;
        p.UpdatedAt = now;

        if (req.Attr is { Count: > 0 })
        {
            foreach (var a in req.Attr)
            {
                db.Set<StoreProductAttr>().Add(new StoreProductAttr
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = p.Id,
                    AttrName = a.AttrName,
                    AttrValues = a.AttrValues,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }

        if (req.AttrValue is { Count: > 0 })
        {
            foreach (var v in req.AttrValue)
            {
                db.Set<StoreProductAttrValue>().Add(new StoreProductAttrValue
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    ProductId = p.Id,
                    Suk = v.Suk,
                    Stock = v.Stock,
                    Price = v.Price,
                    Cost = v.Cost,
                    OtPrice = v.OtPrice,
                    Image = v.Image,
                    BarCode = v.BarCode,
                    Weight = v.Weight,
                    Volume = v.Volume,
                    Unique = Guid.NewGuid().ToString("N")[..16],
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return p.Id;
    }

    public async Task DeleteProductAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreProduct>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "商品不存在");
    }

    public async Task SetProductShowAsync(Guid id, bool isShow, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreProduct>()
            .Where(x => x.TenantId == tenantId && x.Id == id && !x.IsDel)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsShow, isShow).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "商品不存在");
    }

    public async Task UpdateProductStockAsync(Guid[] idList, int num, int type, CancellationToken ct)
    {
        Validation.Ids(idList);
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        if (type == 1)
        {
            await db.Set<StoreProduct>()
                .Where(x => x.TenantId == tenantId && idList.Contains(x.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Stock, x => x.Stock + num).SetProperty(x => x.UpdatedAt, now), ct);
        }
        else
        {
            await db.Set<StoreProduct>()
                .Where(x => x.TenantId == tenantId && idList.Contains(x.Id))
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Stock, x => Math.Max(0, x.Stock - num)).SetProperty(x => x.UpdatedAt, now), ct);
        }
    }

    public async Task UpdateProductFictiAsync(Guid id, int num, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreProduct>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Ficti, num).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "商品不存在");
    }

    public async Task<Guid> ImportProductAsync(string url, CancellationToken ct)
    {
        Validation.Text(url, 512, "url");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        var host = Uri.TryCreate(url, UriKind.Absolute, out var u) ? u.Host : "external";
        var p = new StoreProduct
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            StoreName = $"导入商品 ({host})",
            StoreInfo = url,
            Price = 99m,
            Stock = 100,
            IsShow = false,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Set<StoreProduct>().Add(p);
        await db.SaveChangesAsync(ct);
        return p.Id;
    }

    public async Task<Page<AdminProductRuleDto>> GetRuleListAsync(string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreProductRule>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(keywords))
            query = query.Where(x => x.RuleName.Contains(keywords));

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminProductRuleDto(x.Id, x.RuleName, x.RuleValue))
            .ToListAsync(ct);
        return new Page<AdminProductRuleDto>(items, total, page, size);
    }

    public async Task<AdminProductRuleDto> GetRuleInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<StoreProductRule>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminProductRuleDto(x.Id, x.RuleName, x.RuleValue))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "规格模板不存在");
    }

    public async Task<AdminProductRuleDto> SaveRuleAsync(AdminProductRuleRequest req, CancellationToken ct)
    {
        Validation.Text(req.RuleName, 64, "ruleName");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        StoreProductRule entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<StoreProductRule>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "规格模板不存在");
            entity.RuleName = req.RuleName;
            entity.RuleValue = req.RuleValue;
            entity.UpdatedAt = now;
        }
        else
        {
            entity = new StoreProductRule
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RuleName = req.RuleName,
                RuleValue = req.RuleValue,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Set<StoreProductRule>().Add(entity);
        }
        await db.SaveChangesAsync(ct);
        return new AdminProductRuleDto(entity.Id, entity.RuleName, entity.RuleValue);
    }

    public Task DeleteRulesAsync(string ids, CancellationToken ct)
    {
        var parsed = ParseGuids(ids);
        var tenantId = currentUser.Snapshot.TenantId;
        return db.Set<StoreProductRule>().Where(x => x.TenantId == tenantId && parsed.Contains(x.Id)).ExecuteDeleteAsync(ct);
    }

    public async Task<Page<ProductReplyDto>> GetReplyListAsync(Guid? productId, int? isReply, string? nickname, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreProductReply>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDel);
        if (productId.HasValue && productId.Value != Guid.Empty) query = query.Where(x => x.ProductId == productId.Value);
        if (isReply.HasValue) query = query.Where(x => x.IsReply == (isReply.Value == 1));
        if (!string.IsNullOrWhiteSpace(nickname)) query = query.Where(x => x.Nickname.Contains(nickname));

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new ProductReplyDto(x.Id, x.ProductScore, x.ServiceScore, x.Comment, x.Pics, x.MerchantReplyContent, x.MerchantReplyTime, x.Nickname, x.Avatar, x.Sku, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<ProductReplyDto>(items, total, page, size);
    }

    public async Task<ProductReplyDto> GetReplyInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<StoreProductReply>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Id == id && !x.IsDel)
            .Select(x => new ProductReplyDto(x.Id, x.ProductScore, x.ServiceScore, x.Comment, x.Pics, x.MerchantReplyContent, x.MerchantReplyTime, x.Nickname, x.Avatar, x.Sku, x.CreatedAt))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "评论不存在");
    }

    public async Task<Guid> SaveReplyAsync(AdminProductReplySaveRequest req, CancellationToken ct)
    {
        Validation.Text(req.Comment, 512, "comment");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        StoreProductReply entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<StoreProductReply>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "评论不存在");
        }
        else
        {
            entity = new StoreProductReply { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<StoreProductReply>().Add(entity);
        }

        entity.ProductId = req.ProductId;
        entity.ProductScore = Math.Clamp(req.ProductScore, 1, 5);
        entity.ServiceScore = Math.Clamp(req.ServiceScore, 1, 5);
        entity.Comment = req.Comment;
        entity.Pics = req.Pics ?? "[]";
        entity.Nickname = req.Nickname ?? "官方评价";
        entity.Avatar = req.Avatar ?? string.Empty;
        entity.Sku = req.Sku ?? string.Empty;
        entity.UpdatedAt = now;

        await db.SaveChangesAsync(ct);
        return entity.Id;
    }

    public async Task ReplyCommentAsync(AdminProductReplyCommentRequest req, CancellationToken ct)
    {
        Validation.Text(req.MerchantReplyContent, 512, "merchantReplyContent");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        var affected = await db.Set<StoreProductReply>()
            .Where(x => x.TenantId == tenantId && x.Id == req.Id && !x.IsDel)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.MerchantReplyContent, req.MerchantReplyContent)
                .SetProperty(x => x.MerchantReplyTime, now)
                .SetProperty(x => x.IsReply, true)
                .SetProperty(x => x.UpdatedAt, now), ct);
        if (affected == 0) throw new AppException(404, "评论不存在");
    }

    public async Task DeleteReplyAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreProductReply>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "评论不存在");
    }

    private static Guid[] ParseGuids(string ids)
    {
        var parsed = ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : throw new AppException(400, "无效的 ID"))
            .ToArray();
        Validation.Ids(parsed);
        return parsed;
    }
}
