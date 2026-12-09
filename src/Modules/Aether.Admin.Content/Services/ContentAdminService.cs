using System.Text;
using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Content.Dtos;
using Aether.Modules.Content.Entities;
using Aether.Modules.Content.Options;
using Aether.Modules.Order.Entities;
using Aether.Modules.Product.Entities;
using Aether.Security.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Content.Services;

public interface IContentAdminService
{
    // Article
    Task<Page<ArticleListItemDto>> GetArticleListAsync(Guid? cid, string? keywords, int page, int size, CancellationToken ct);
    Task<ArticleDetailDto> GetArticleInfoAsync(Guid id, CancellationToken ct);
    Task<ArticleDetailDto> SaveArticleAsync(AdminArticleRequest req, CancellationToken ct);
    Task DeleteArticleAsync(Guid id, CancellationToken ct);
    Task BindArticleProductAsync(AdminArticleBindProductRequest req, CancellationToken ct);

    // City
    Task<Page<AdminCityDto>> GetCityListAsync(int? parentId, string? name, int page, int size, CancellationToken ct);
    Task<List<CityTreeDto>> GetCityTreeAsync(CancellationToken ct);
    Task<AdminCityDto> GetCityInfoAsync(Guid id, CancellationToken ct);
    Task UpdateCityAsync(AdminCityUpdateRequest req, CancellationToken ct);
    Task UpdateCityStatusAsync(Guid id, bool status, CancellationToken ct);

    // Customer Service
    Task<Page<ServiceStaffDto>> GetServiceListAsync(string? keywords, int page, int size, CancellationToken ct);
    Task<ServiceStaffDto> GetServiceInfoAsync(Guid id, CancellationToken ct);
    Task<ServiceStaffDto> SaveServiceAsync(AdminServiceStaffRequest req, CancellationToken ct);
    Task DeleteServiceAsync(Guid id, CancellationToken ct);
    Task<Page<AdminServiceLogDto>> GetServiceLogListAsync(Guid? uid, Guid? toUid, int page, int size, CancellationToken ct);

    // Attachment & Upload
    Task<Page<AdminAttachmentDto>> GetAttachmentListAsync(Guid? pid, string? attType, int page, int size, CancellationToken ct);
    Task<AdminAttachmentDto> GetAttachmentInfoAsync(Guid id, CancellationToken ct);
    Task<AdminAttachmentDto> SaveAttachmentAsync(AdminAttachmentSaveRequest req, CancellationToken ct);
    Task DeleteAttachmentsAsync(string ids, CancellationToken ct);
    Task MoveAttachmentsAsync(AdminAttachmentMoveRequest req, CancellationToken ct);
    Task<FileResultDto> UploadAdminFileAsync(IFormFile multipart, string model, Guid? pid, bool isImage, CancellationToken ct);

    // Store & Staff & Verify Order
    Task<Page<StorePickupDto>> GetStoreListAsync(int? status, string? keywords, int page, int size, CancellationToken ct);
    Task<StorePickupDto> GetStoreInfoAsync(Guid id, CancellationToken ct);
    Task<StorePickupDto> SaveStoreAsync(AdminStoreRequest req, CancellationToken ct);
    Task DeleteStoreAsync(Guid id, CancellationToken ct);
    Task UpdateStoreStatusAsync(Guid id, bool status, CancellationToken ct);
    Task<AdminStoreCountDto> GetStoreCountAsync(CancellationToken ct);

    Task<Page<AdminStoreStaffDto>> GetStoreStaffListAsync(Guid? storeId, int page, int size, CancellationToken ct);
    Task<AdminStoreStaffDto> GetStoreStaffInfoAsync(Guid id, CancellationToken ct);
    Task<AdminStoreStaffDto> SaveStoreStaffAsync(AdminStoreStaffRequest req, CancellationToken ct);
    Task DeleteStoreStaffAsync(Guid id, CancellationToken ct);
    Task UpdateStoreStaffStatusAsync(Guid id, bool status, CancellationToken ct);
    Task<Page<AdminStoreOrderDto>> GetStoreOrderListAsync(string? keywords, int page, int size, CancellationToken ct);

    // Express & Shipping
    Task<Page<ExpressCompanyDto>> GetExpressListAsync(string? keywords, int page, int size, CancellationToken ct);
    Task<ExpressCompanyDto> GetExpressInfoAsync(Guid id, CancellationToken ct);
    Task<ExpressCompanyDto> SaveExpressAsync(AdminExpressRequest req, CancellationToken ct);
    Task DeleteExpressAsync(Guid id, CancellationToken ct);

    Task<Page<AdminShippingTemplateDto>> GetShippingTemplateListAsync(string? keywords, int page, int size, CancellationToken ct);
    Task<AdminShippingTemplateDto> GetShippingTemplateInfoAsync(Guid id, CancellationToken ct);
    Task<AdminShippingTemplateDto> SaveShippingTemplateAsync(AdminShippingTemplateRequest req, CancellationToken ct);
    Task DeleteShippingTemplateAsync(Guid id, CancellationToken ct);
    Task<List<AdminShippingRegionDto>> GetShippingRegionListAsync(Guid tempId, CancellationToken ct);
    Task<List<AdminShippingFreeDto>> GetShippingFreeListAsync(Guid tempId, CancellationToken ct);

    // Export
    Task<byte[]> ExportProductsCsvAsync(CancellationToken ct);
}

public sealed class ContentAdminService(AppDbContext db, ICurrentUser currentUser, ShopStorageOptions storageOptions) : IContentAdminService
{
    public async Task<Page<ArticleListItemDto>> GetArticleListAsync(Guid? cid, string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopArticle>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (cid.HasValue && cid.Value != Guid.Empty) query = query.Where(x => x.CategoryId == cid.Value);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Title.Contains(keywords));

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.Sort).ThenByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new ArticleListItemDto(x.Id, x.CategoryId, x.Title, x.Author, x.ImageInput, x.Synopsis, x.Visit, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<ArticleListItemDto>(items, total, page, size);
    }

    public async Task<ArticleDetailDto> GetArticleInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopArticle>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new ArticleDetailDto(x.Id, x.CategoryId, x.Title, x.Author, x.ImageInput, x.Synopsis, x.Content, x.Visit, x.CreatedAt))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "文章不存在");
    }

    public async Task<ArticleDetailDto> SaveArticleAsync(AdminArticleRequest req, CancellationToken ct)
    {
        Validation.Text(req.Title, 256, "title");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopArticle entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopArticle>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "文章不存在");
        }
        else
        {
            entity = new ShopArticle { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopArticle>().Add(entity);
        }
        entity.CategoryId = req.CategoryId;
        entity.Title = req.Title;
        entity.Author = req.Author;
        entity.ImageInput = req.ImageInput;
        entity.Synopsis = req.Synopsis;
        entity.Content = req.Content;
        entity.Sort = req.Sort;
        entity.IsHot = req.IsHot;
        entity.IsBanner = req.IsBanner;
        entity.Status = req.Status;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new ArticleDetailDto(entity.Id, entity.CategoryId, entity.Title, entity.Author, entity.ImageInput, entity.Synopsis, entity.Content, entity.Visit, entity.CreatedAt);
    }

    public async Task DeleteArticleAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopArticle>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "文章不存在");
    }

    public Task BindArticleProductAsync(AdminArticleBindProductRequest req, CancellationToken ct)
        => Task.CompletedTask;

    public async Task<Page<AdminCityDto>> GetCityListAsync(int? parentId, string? name, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopCity>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (parentId.HasValue) query = query.Where(x => x.ParentId == parentId.Value);
        if (!string.IsNullOrWhiteSpace(name)) query = query.Where(x => x.Name.Contains(name));

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(x => x.CityId).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminCityDto(x.Id, x.CityId, x.ParentId, x.Level, x.Name, x.AreaCode, x.IsShow))
            .ToListAsync(ct);
        return new Page<AdminCityDto>(items, total, page, size);
    }

    public async Task<List<CityTreeDto>> GetCityTreeAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var cities = await db.Set<ShopCity>().AsNoTracking().Where(x => x.TenantId == tenantId).OrderBy(x => x.CityId).ToListAsync(ct);
        var map = cities.ToDictionary(c => c.CityId, c => new CityTreeDto(c.CityId, c.ParentId, c.Name, []));
        var roots = new List<CityTreeDto>();
        foreach (var node in map.Values)
        {
            if (node.ParentId != 0 && map.TryGetValue(node.ParentId, out var parent))
                parent.Child.Add(node);
            else
                roots.Add(node);
        }
        return roots;
    }

    public async Task<AdminCityDto> GetCityInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopCity>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminCityDto(x.Id, x.CityId, x.ParentId, x.Level, x.Name, x.AreaCode, x.IsShow))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "城市不存在");
    }

    public async Task UpdateCityAsync(AdminCityUpdateRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 64, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopCity>().Where(x => x.TenantId == tenantId && x.Id == req.Id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Name, req.Name)
                .SetProperty(x => x.AreaCode, req.AreaCode)
                .SetProperty(x => x.IsShow, req.IsShow)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "城市不存在");
    }

    public async Task UpdateCityStatusAsync(Guid id, bool status, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopCity>().Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsShow, status).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "城市不存在");
    }

    public async Task<Page<ServiceStaffDto>> GetServiceListAsync(string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopServiceStaff>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Nickname.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new ServiceStaffDto(x.Id, x.UserId, x.Nickname, x.Avatar, x.Online))
            .ToListAsync(ct);
        return new Page<ServiceStaffDto>(items, total, page, size);
    }

    public async Task<ServiceStaffDto> GetServiceInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopServiceStaff>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new ServiceStaffDto(x.Id, x.UserId, x.Nickname, x.Avatar, x.Online))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "客服不存在");
    }

    public async Task<ServiceStaffDto> SaveServiceAsync(AdminServiceStaffRequest req, CancellationToken ct)
    {
        Validation.Text(req.Nickname, 64, "nickname");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopServiceStaff entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopServiceStaff>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "客服不存在");
        }
        else
        {
            entity = new ShopServiceStaff { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopServiceStaff>().Add(entity);
        }
        entity.UserId = req.UserId;
        entity.Nickname = req.Nickname;
        entity.Avatar = req.Avatar;
        entity.Online = req.Online;
        entity.Status = req.Status;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new ServiceStaffDto(entity.Id, entity.UserId, entity.Nickname, entity.Avatar, entity.Online);
    }

    public async Task DeleteServiceAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopServiceStaff>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "客服不存在");
    }

    public async Task<Page<AdminServiceLogDto>> GetServiceLogListAsync(Guid? uid, Guid? toUid, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopServiceMessage>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (uid.HasValue && uid.Value != Guid.Empty) query = query.Where(x => x.FromUid == uid.Value || x.ToUid == uid.Value);
        if (toUid.HasValue && toUid.Value != Guid.Empty) query = query.Where(x => x.FromUid == toUid.Value || x.ToUid == toUid.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminServiceLogDto(x.Id, x.FromUid, x.ToUid, x.Msn, x.MsnType, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminServiceLogDto>(items, total, page, size);
    }

    public async Task<Page<AdminAttachmentDto>> GetAttachmentListAsync(Guid? pid, string? attType, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopAttachment>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (pid.HasValue) query = query.Where(x => x.Pid == pid.Value);
        if (!string.IsNullOrWhiteSpace(attType)) query = query.Where(x => x.AttType == attType);

        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminAttachmentDto(x.Id, x.Name, x.AttDir, x.SattDir, x.AttSize, x.AttType, x.Pid, x.ImageType, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminAttachmentDto>(items, total, page, size);
    }

    public async Task<AdminAttachmentDto> GetAttachmentInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopAttachment>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminAttachmentDto(x.Id, x.Name, x.AttDir, x.SattDir, x.AttSize, x.AttType, x.Pid, x.ImageType, x.CreatedAt))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "附件不存在");
    }

    public async Task<AdminAttachmentDto> SaveAttachmentAsync(AdminAttachmentSaveRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 128, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopAttachment entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopAttachment>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "附件不存在");
        }
        else
        {
            entity = new ShopAttachment { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopAttachment>().Add(entity);
        }
        entity.Name = req.Name;
        entity.AttDir = req.AttDir;
        entity.SattDir = req.SattDir;
        entity.AttSize = req.AttSize;
        entity.AttType = req.AttType;
        entity.Pid = req.Pid;
        entity.ImageType = req.ImageType;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new AdminAttachmentDto(entity.Id, entity.Name, entity.AttDir, entity.SattDir, entity.AttSize, entity.AttType, entity.Pid, entity.ImageType, entity.CreatedAt);
    }

    public Task DeleteAttachmentsAsync(string ids, CancellationToken ct)
    {
        var parsed = ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : throw new AppException(400, "无效的附件 ID")).ToArray();
        Validation.Ids(parsed);
        var tenantId = currentUser.Snapshot.TenantId;
        return db.Set<ShopAttachment>().Where(x => x.TenantId == tenantId && parsed.Contains(x.Id)).ExecuteDeleteAsync(ct);
    }

    public Task MoveAttachmentsAsync(AdminAttachmentMoveRequest req, CancellationToken ct)
    {
        Validation.Ids(req.AttrId);
        var tenantId = currentUser.Snapshot.TenantId;
        return db.Set<ShopAttachment>()
            .Where(x => x.TenantId == tenantId && req.AttrId.Contains(x.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Pid, req.Pid).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
    }

    public async Task<FileResultDto> UploadAdminFileAsync(IFormFile multipart, string model, Guid? pid, bool isImage, CancellationToken ct)
    {
        if (multipart is null || multipart.Length == 0) throw new AppException(400, "请选择上传文件");
        if (multipart.Length > storageOptions.MaxFileSizeBytes) throw new AppException(400, "文件大小超出限制");

        var ext = Path.GetExtension(multipart.FileName).ToLowerInvariant();
        if (isImage && !storageOptions.AllowedImageExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            throw new AppException(400, "不支持的图片格式");

        var sub = string.IsNullOrWhiteSpace(model) ? "admin" : model;
        var folder = Path.Combine(storageOptions.ResolveBaseDirectory(), sub);
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, fileName);

        await using (var stream = File.Create(fullPath))
        {
            await multipart.CopyToAsync(stream, ct);
        }

        var url = $"{storageOptions.NormalizedRequestPath}/{sub}/{fileName}";
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        db.Set<ShopAttachment>().Add(new ShopAttachment
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = multipart.FileName,
            AttDir = url,
            SattDir = url,
            AttSize = multipart.Length,
            AttType = multipart.ContentType,
            Pid = pid,
            ImageType = 1,
            CreatedAt = now,
            UpdatedAt = now
        });
        await db.SaveChangesAsync(ct);

        return new FileResultDto(fileName, ext.TrimStart('.'), multipart.Length, url, multipart.ContentType);
    }

    public async Task<Page<StorePickupDto>> GetStoreListAsync(int? status, string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopStore>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (status == 0) query = query.Where(x => !x.IsDel && !x.IsShow);
        else if (status == 1) query = query.Where(x => !x.IsDel && x.IsShow);
        else if (status == 2) query = query.Where(x => x.IsDel);
        else query = query.Where(x => !x.IsDel);

        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Name.Contains(keywords) || x.Phone.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new StorePickupDto(x.Id, x.Name, x.Introduction, x.Phone, x.Address, x.DetailedAddress, x.Image, x.Latitude, x.Longitude, x.DayTime, x.IsShow))
            .ToListAsync(ct);
        return new Page<StorePickupDto>(items, total, page, size);
    }

    public async Task<StorePickupDto> GetStoreInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopStore>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new StorePickupDto(x.Id, x.Name, x.Introduction, x.Phone, x.Address, x.DetailedAddress, x.Image, x.Latitude, x.Longitude, x.DayTime, x.IsShow))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "提货点不存在");
    }

    public async Task<StorePickupDto> SaveStoreAsync(AdminStoreRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 128, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopStore entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopStore>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "提货点不存在");
        }
        else
        {
            entity = new ShopStore { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopStore>().Add(entity);
        }
        entity.Name = req.Name;
        entity.Introduction = req.Introduction;
        entity.Phone = req.Phone;
        entity.Address = req.Address;
        entity.DetailedAddress = req.DetailedAddress;
        entity.Image = req.Image;
        entity.Latitude = req.Latitude;
        entity.Longitude = req.Longitude;
        entity.DayTime = req.DayTime;
        entity.IsShow = req.IsShow;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new StorePickupDto(entity.Id, entity.Name, entity.Introduction, entity.Phone, entity.Address, entity.DetailedAddress, entity.Image, entity.Latitude, entity.Longitude, entity.DayTime, entity.IsShow);
    }

    public async Task DeleteStoreAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopStore>().Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDel, true).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "提货点不存在");
    }

    public async Task UpdateStoreStatusAsync(Guid id, bool status, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopStore>().Where(x => x.TenantId == tenantId && x.Id == id && !x.IsDel)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsShow, status).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "提货点不存在");
    }

    public async Task<AdminStoreCountDto> GetStoreCountAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var q = db.Set<ShopStore>().AsNoTracking().Where(x => x.TenantId == tenantId);
        return new AdminStoreCountDto(
            await q.CountAsync(x => !x.IsDel && x.IsShow, ct),
            await q.CountAsync(x => !x.IsDel && !x.IsShow, ct),
            await q.CountAsync(x => x.IsDel, ct));
    }

    public async Task<Page<AdminStoreStaffDto>> GetStoreStaffListAsync(Guid? storeId, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopStoreStaff>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (storeId.HasValue && storeId.Value != Guid.Empty) query = query.Where(x => x.StoreId == storeId.Value);
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminStoreStaffDto(x.Id, x.UserId, x.StoreId, x.StaffName, x.Phone, x.Avatar, x.VerifyStatus, x.Status))
            .ToListAsync(ct);
        return new Page<AdminStoreStaffDto>(items, total, page, size);
    }

    public async Task<AdminStoreStaffDto> GetStoreStaffInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopStoreStaff>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminStoreStaffDto(x.Id, x.UserId, x.StoreId, x.StaffName, x.Phone, x.Avatar, x.VerifyStatus, x.Status))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "核销员不存在");
    }

    public async Task<AdminStoreStaffDto> SaveStoreStaffAsync(AdminStoreStaffRequest req, CancellationToken ct)
    {
        Validation.Text(req.StaffName, 64, "staffName");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopStoreStaff entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopStoreStaff>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "核销员不存在");
        }
        else
        {
            entity = new ShopStoreStaff { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopStoreStaff>().Add(entity);
        }
        entity.UserId = req.UserId;
        entity.StoreId = req.StoreId;
        entity.StaffName = req.StaffName;
        entity.Phone = req.Phone;
        entity.Avatar = req.Avatar;
        entity.VerifyStatus = req.VerifyStatus;
        entity.Status = req.Status;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new AdminStoreStaffDto(entity.Id, entity.UserId, entity.StoreId, entity.StaffName, entity.Phone, entity.Avatar, entity.VerifyStatus, entity.Status);
    }

    public async Task DeleteStoreStaffAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopStoreStaff>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "核销员不存在");
    }

    public async Task UpdateStoreStaffStatusAsync(Guid id, bool status, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopStoreStaff>().Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "核销员不存在");
    }

    public async Task<Page<AdminStoreOrderDto>> GetStoreOrderListAsync(string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreOrder>().AsNoTracking().Where(x => x.TenantId == tenantId && x.ShippingType == 2 && !x.IsDel);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.OrderNo.Contains(keywords) || x.VerifyCode.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminStoreOrderDto(x.Id, x.OrderNo, x.UserId, x.RealName, x.UserPhone, x.PayPrice, x.VerifyCode, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminStoreOrderDto>(items, total, page, size);
    }

    public async Task<Page<ExpressCompanyDto>> GetExpressListAsync(string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopExpress>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Name.Contains(keywords) || x.Code.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(x => x.Sort).Skip((page - 1) * size).Take(size)
            .Select(x => new ExpressCompanyDto(x.Id, x.Code, x.Name, x.Sort, x.IsShow)).ToListAsync(ct);
        return new Page<ExpressCompanyDto>(items, total, page, size);
    }

    public async Task<ExpressCompanyDto> GetExpressInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopExpress>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new ExpressCompanyDto(x.Id, x.Code, x.Name, x.Sort, x.IsShow)).FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, "物流公司不存在");
    }

    public async Task<ExpressCompanyDto> SaveExpressAsync(AdminExpressRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 64, "name");
        Validation.Text(req.Code, 64, "code");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopExpress entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopExpress>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "物流公司不存在");
        }
        else
        {
            entity = new ShopExpress { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopExpress>().Add(entity);
        }
        entity.Code = req.Code;
        entity.Name = req.Name;
        entity.Sort = req.Sort;
        entity.IsShow = req.IsShow;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new ExpressCompanyDto(entity.Id, entity.Code, entity.Name, entity.Sort, entity.IsShow);
    }

    public async Task DeleteExpressAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopExpress>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "物流公司不存在");
    }

    public async Task<Page<AdminShippingTemplateDto>> GetShippingTemplateListAsync(string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopShippingTemplate>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Name.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(x => x.Sort).Skip((page - 1) * size).Take(size)
            .Select(x => new AdminShippingTemplateDto(x.Id, x.Name, x.Type, x.Appoint, x.Sort))
            .ToListAsync(ct);
        return new Page<AdminShippingTemplateDto>(items, total, page, size);
    }

    public async Task<AdminShippingTemplateDto> GetShippingTemplateInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopShippingTemplate>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new AdminShippingTemplateDto(x.Id, x.Name, x.Type, x.Appoint, x.Sort))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "运费模板不存在");
    }

    public async Task<AdminShippingTemplateDto> SaveShippingTemplateAsync(AdminShippingTemplateRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 128, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopShippingTemplate entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopShippingTemplate>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "运费模板不存在");
        }
        else
        {
            entity = new ShopShippingTemplate { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopShippingTemplate>().Add(entity);
        }
        entity.Name = req.Name;
        entity.Type = req.Type;
        entity.Appoint = req.Appoint;
        entity.Sort = req.Sort;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);

        if (req.Regions is not null)
        {
            await db.Set<ShopShippingTemplateRegion>()
                .Where(x => x.TenantId == tenantId && x.TempId == entity.Id)
                .ExecuteDeleteAsync(ct);
            foreach (var r in req.Regions)
            {
                db.Set<ShopShippingTemplateRegion>().Add(new ShopShippingTemplateRegion
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    TempId = entity.Id,
                    CityId = r.CityId,
                    First = r.First,
                    FirstPrice = r.FirstPrice,
                    Renewal = r.Renewal,
                    RenewalPrice = r.RenewalPrice,
                    Type = req.Type,
                    Title = r.Title,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }

        if (req.Frees is not null)
        {
            await db.Set<ShopShippingTemplateFree>()
                .Where(x => x.TenantId == tenantId && x.TempId == entity.Id)
                .ExecuteDeleteAsync(ct);
            foreach (var f in req.Frees)
            {
                db.Set<ShopShippingTemplateFree>().Add(new ShopShippingTemplateFree
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    TempId = entity.Id,
                    CityId = f.CityId,
                    Number = f.Number,
                    Price = f.Price,
                    Type = req.Type,
                    Title = f.Title,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }

        if (req.Regions is not null || req.Frees is not null)
        {
            await db.SaveChangesAsync(ct);
        }

        return new AdminShippingTemplateDto(entity.Id, entity.Name, entity.Type, entity.Appoint, entity.Sort);
    }

    public async Task DeleteShippingTemplateAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopShippingTemplate>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "运费模板不存在");
    }

    public Task<List<AdminShippingRegionDto>> GetShippingRegionListAsync(Guid tempId, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return db.Set<ShopShippingTemplateRegion>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.TempId == tempId)
            .Select(x => new AdminShippingRegionDto(x.Id, x.TempId, x.CityId, x.First, x.FirstPrice, x.Renewal, x.RenewalPrice, x.Type, x.Title))
            .ToListAsync(ct);
    }

    public Task<List<AdminShippingFreeDto>> GetShippingFreeListAsync(Guid tempId, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return db.Set<ShopShippingTemplateFree>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.TempId == tempId)
            .Select(x => new AdminShippingFreeDto(x.Id, x.TempId, x.CityId, x.Number, x.Price, x.Type, x.Title))
            .ToListAsync(ct);
    }

    public async Task<byte[]> ExportProductsCsvAsync(CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var products = await db.Set<StoreProduct>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDel)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new { x.Id, x.StoreName, x.Price, x.Stock, x.Sales, x.IsShow })
            .ToListAsync(ct);

        var sb = new StringBuilder();
        sb.AppendLine("Id,StoreName,Price,Stock,Sales,IsShow");
        foreach (var p in products)
        {
            sb.AppendLine($"\"{p.Id}\",\"{p.StoreName.Replace("\"", "\"\"")}\",{p.Price},{p.Stock},{p.Sales},{p.IsShow}");
        }
        return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
    }
}
