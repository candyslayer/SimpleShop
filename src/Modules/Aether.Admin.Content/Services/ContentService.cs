using System.Text;
using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Content.Dtos;
using Aether.Modules.Content.Entities;
using Aether.Modules.Content.Options;
using Aether.Modules.Member.Auth;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Entities;
using Aether.Security.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Content.Services;

public interface IContentService
{
    // Article
    Task<List<ArticleCategoryDto>> GetArticleCategoriesAsync(CancellationToken ct);
    Task<Page<ArticleListItemDto>> GetArticleListAsync(Guid cid, int page, int size, CancellationToken ct);
    Task<List<ArticleListItemDto>> GetHotArticlesAsync(CancellationToken ct);
    Task<List<ArticleListItemDto>> GetBannerArticlesAsync(CancellationToken ct);
    Task<ArticleDetailDto> GetArticleInfoAsync(Guid id, CancellationToken ct);

    // City / Store / Logistics
    Task<List<CityTreeDto>> GetCityTreeAsync(CancellationToken ct);
    Task<Page<StorePickupDto>> GetStoreListAsync(string? latitude, string? longitude, int page, int size, CancellationToken ct);
    Task<List<ExpressCompanyDto>> GetLogisticsAsync(CancellationToken ct);

    // Upload & QrCode
    Task<FileResultDto> UploadImageAsync(IFormFile file, string model, int pid, CancellationToken ct);
    QrCodeResultDto GetQrCode(QrCodeGetRequest req);
    QrCodeResultDto ImageToBase64(string url);

    // Service
    Task<List<ServiceStaffDto>> GetServiceListAsync(CancellationToken ct);
    Task<Page<ServiceMessageDto>> GetServiceRecordAsync(Guid toUid, int page, int size, CancellationToken ct);

    // WeChat
    WechatAuthorizeUrlResponse GetWechatAuthorizeUrl(string? redirectUri);
    Task<ShopLoginResponse> WechatAuthorizeLoginAsync(string code, CancellationToken ct);
    Task<ShopLoginResponse> WechatProgramLoginAsync(string code, WechatProgramLoginRequest req, string ip, CancellationToken ct);
    WechatJsConfigResponse GetWechatJsConfig(string? url);
    WechatLogoResponse GetWechatLogo();
    WechatInfoDto GetWechatInfo(Guid id);
}

public sealed class ContentService(
    AppDbContext db,
    IShopCurrentUser currentUser,
    IShopTenantResolver tenantResolver,
    IShopTokenService tokenService,
    IPasswordService passwordService,
    ShopStorageOptions storageOptions) : IContentService
{
    public Task<List<ArticleCategoryDto>> GetArticleCategoriesAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        return db.Set<ShopArticleCategory>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status)
            .OrderByDescending(x => x.Sort)
            .Select(x => new ArticleCategoryDto(x.Id, x.Name, x.Sort))
            .ToListAsync(ct);
    }

    public async Task<Page<ArticleListItemDto>> GetArticleListAsync(Guid cid, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var query = db.Set<ShopArticle>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status);

        if (cid != Guid.Empty)
            query = query.Where(x => x.CategoryId == cid);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.Sort)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new ArticleListItemDto(x.Id, x.CategoryId, x.Title, x.Author, x.ImageInput, x.Synopsis, x.Visit, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<ArticleListItemDto>(items, total, page, size);
    }

    public Task<List<ArticleListItemDto>> GetHotArticlesAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        return db.Set<ShopArticle>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status && x.IsHot)
            .OrderByDescending(x => x.Visit)
            .Take(10)
            .Select(x => new ArticleListItemDto(x.Id, x.CategoryId, x.Title, x.Author, x.ImageInput, x.Synopsis, x.Visit, x.CreatedAt))
            .ToListAsync(ct);
    }

    public Task<List<ArticleListItemDto>> GetBannerArticlesAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        return db.Set<ShopArticle>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status && x.IsBanner)
            .OrderByDescending(x => x.Sort)
            .Take(5)
            .Select(x => new ArticleListItemDto(x.Id, x.CategoryId, x.Title, x.Author, x.ImageInput, x.Synopsis, x.Visit, x.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<ArticleDetailDto> GetArticleInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var article = await db.Set<ShopArticle>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == id && x.Status, ct)
            ?? throw new AppException(404, "文章不存在");

        await db.Set<ShopArticle>()
            .Where(x => x.TenantId == tenantId && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Visit, x => x.Visit + 1), ct);

        return new ArticleDetailDto(
            article.Id, article.CategoryId, article.Title, article.Author,
            article.ImageInput, article.Synopsis, article.Content, article.Visit + 1, article.CreatedAt);
    }

    public async Task<List<CityTreeDto>> GetCityTreeAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var cities = await db.Set<ShopCity>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.IsShow)
            .OrderBy(x => x.CityId)
            .ToListAsync(ct);

        if (cities.Count == 0)
        {
            return
            [
                new(110000, 0, "北京市", [new(110100, 110000, "北京市", [new(110101, 110100, "东城区", []), new(110105, 110100, "朝阳区", [])])]),
                new(310000, 0, "上海市", [new(310100, 310000, "上海市", [new(310101, 310100, "黄浦区", []), new(310115, 310100, "浦东新区", [])])])
            ];
        }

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

    public async Task<Page<StorePickupDto>> GetStoreListAsync(string? latitude, string? longitude, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        var query = db.Set<ShopStore>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.IsShow && !x.IsDel);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderBy(x => x.Name)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new StorePickupDto(x.Id, x.Name, x.Introduction, x.Phone, x.Address, x.DetailedAddress, x.Image, x.Latitude, x.Longitude, x.DayTime))
            .ToListAsync(ct);
        return new Page<StorePickupDto>(items, total, page, size);
    }

    public Task<List<ExpressCompanyDto>> GetLogisticsAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        return db.Set<ShopExpress>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.IsShow)
            .OrderBy(x => x.Sort)
            .Select(x => new ExpressCompanyDto(x.Id, x.Code, x.Name))
            .ToListAsync(ct);
    }

    public async Task<FileResultDto> UploadImageAsync(IFormFile file, string model, int pid, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            throw new AppException(400, "请选择要上传的图片");

        if (file.Length > storageOptions.MaxFileSizeBytes)
            throw new AppException(400, "图片大小超出限制");

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!storageOptions.AllowedImageExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            throw new AppException(400, "不支持的图片格式");

        var sub = string.IsNullOrWhiteSpace(model) ? "common" : model;
        var folder = Path.Combine(storageOptions.ResolveBaseDirectory(), sub);
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(folder, fileName);

        await using (var stream = File.Create(fullPath))
        {
            await file.CopyToAsync(stream, ct);
        }

        var url = $"{storageOptions.NormalizedRequestPath}/{sub}/{fileName}";
        return new FileResultDto(fileName, ext.TrimStart('.'), file.Length, url, file.ContentType);
    }

    public QrCodeResultDto GetQrCode(QrCodeGetRequest req)
    {
        var payload = $"{req.Path ?? "/pages/index/index"}?scene={req.Scene ?? ""}";
        var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes($"MOCK_QRCODE:{payload}"));
        return new QrCodeResultDto($"data:text/plain;base64,{base64}");
    }

    public QrCodeResultDto ImageToBase64(string url)
    {
        Validation.Text(url, 1024, "url");
        var base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes($"MOCK_BASE64_IMAGE:{url}"));
        return new QrCodeResultDto($"data:text/plain;base64,{base64}");
    }

    public Task<List<ServiceStaffDto>> GetServiceListAsync(CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        return db.Set<ShopServiceStaff>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Status)
            .Select(x => new ServiceStaffDto(x.Id, x.UserId, x.Nickname, x.Avatar, x.Online))
            .ToListAsync(ct);
    }

    public async Task<Page<ServiceMessageDto>> GetServiceRecordAsync(Guid toUid, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        var query = db.Set<ShopServiceMessage>()
            .AsNoTracking()
            .Where(x => x.TenantId == actor.TenantId
                        && ((x.FromUid == actor.UserId && x.ToUid == toUid)
                            || (x.FromUid == toUid && x.ToUid == actor.UserId)));

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new ServiceMessageDto(x.Id, x.FromUid, x.ToUid, x.Msn, x.MsnType, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<ServiceMessageDto>(items, total, page, size);
    }

    public WechatAuthorizeUrlResponse GetWechatAuthorizeUrl(string? redirectUri)
        => new($"https://open.weixin.qq.com/connect/oauth2/authorize?appid=mock_appid&redirect_uri={Uri.EscapeDataString(redirectUri ?? "")}&response_type=code&scope=snsapi_userinfo#wechat_redirect");

    public Task<ShopLoginResponse> WechatAuthorizeLoginAsync(string code, CancellationToken ct)
    {
        Validation.Text(code, 128, "code");
        return LoginOrCreateWechatUserAsync($"wx_{code}", "微信用户", "", 1, null, "wechat", "", ct);
    }

    public Task<ShopLoginResponse> WechatProgramLoginAsync(string code, WechatProgramLoginRequest req, string ip, CancellationToken ct)
    {
        Validation.Text(code, 128, "code");
        return LoginOrCreateWechatUserAsync($"mp_{code}", req.NickName, req.Avatar, req.Sex, req.SpreadSpid, "routine", ip, ct);
    }

    public WechatJsConfigResponse GetWechatJsConfig(string? url) => new(
        "mock_wx_appid",
        DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
        Guid.NewGuid().ToString("N")[..16],
        "mock_signature",
        ["updateAppMessageShareData", "updateTimelineShareData", "chooseWXPay"]);

    public WechatLogoResponse GetWechatLogo() => new("/assets/logo.png");

    public WechatInfoDto GetWechatInfo(Guid id) => new(id, "SimpleShop 小程序", "mock_wx_appid");

    private async Task<ShopLoginResponse> LoginOrCreateWechatUserAsync(
        string accountKey, string nickname, string avatar, int sex, Guid? spreadUid, string loginType, string ip, CancellationToken ct)
    {
        var tenantId = tenantResolver.ResolveTenantId();
        var user = await db.Set<ShopUser>()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Account == accountKey && !x.IsLogoff, ct);

        if (user is null)
        {
            user = new ShopUser
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Account = accountKey,
                Nickname = string.IsNullOrWhiteSpace(nickname) ? "微信用户" : nickname,
                Avatar = avatar,
                Sex = sex,
                PasswordHash = passwordService.Hash(Guid.NewGuid().ToString("N")),
                SecurityStamp = Guid.NewGuid(),
                UserType = loginType,
                LoginType = loginType,
                AddIp = ip,
                LastIp = ip,
                LastLoginTime = DateTimeOffset.UtcNow,
                SpreadUid = spreadUid,
                SpreadTime = spreadUid.HasValue ? DateTimeOffset.UtcNow : null,
                Status = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Set<ShopUser>().Add(user);
            await db.SaveChangesAsync(ct);
        }

        var (token, expires) = tokenService.Create(user);
        var profile = new ShopUserProfileDto(
            user.Id, user.Account, user.Nickname, user.Avatar, user.Phone, user.RealName, user.Birthday,
            user.NowMoney, user.BrokeragePrice, user.Integral, user.Experience, user.SignNum,
            user.Level, user.IsPromoter, user.PayCount, user.SpreadCount, user.Sex);
        return new ShopLoginResponse(token, expires, profile);
    }
}
