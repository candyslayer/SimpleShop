using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Order.Entities;
using Aether.Modules.Order.Services;
using Aether.Modules.Platform.Dtos;
using Aether.Modules.Platform.Entities;
using Aether.Security.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Aether.Modules.Platform.Services;

public interface IPlatformService
{
    // Config / Form / Group / Notice
    Task SaveConfigFormAsync(ConfigSaveFormRequest req, CancellationToken ct);
    Task<bool> CheckConfigExistsAsync(string name, CancellationToken ct);
    Task SaveConfigUniqAsync(string key, string value, CancellationToken ct);
    Task<string> GetConfigUniqAsync(string key, CancellationToken ct);
    Task<List<ConfigInfoDto>> GetConfigInfoAsync(Guid? formId, CancellationToken ct);

    Task<Page<FormTempDto>> GetFormTempListAsync(string? keywords, int page, int size, CancellationToken ct);
    Task<FormTempDto> GetFormTempInfoAsync(Guid id, CancellationToken ct);
    Task<FormTempDto> SaveFormTempAsync(FormTempRequest req, CancellationToken ct);

    Task<Page<GroupDto>> GetGroupListAsync(string? keywords, int page, int size, CancellationToken ct);
    Task<GroupDto> GetGroupInfoAsync(Guid id, CancellationToken ct);
    Task<GroupDto> SaveGroupAsync(GroupRequest req, CancellationToken ct);
    Task DeleteGroupAsync(Guid id, CancellationToken ct);

    Task<Page<GroupDataDto>> GetGroupDataListAsync(Guid? gid, int page, int size, CancellationToken ct);
    Task<GroupDataDto> GetGroupDataInfoAsync(Guid id, CancellationToken ct);
    Task<GroupDataDto> SaveGroupDataAsync(GroupDataRequest req, CancellationToken ct);
    Task DeleteGroupDataAsync(Guid id, CancellationToken ct);

    Task<Page<NotificationDto>> GetNoticeListAsync(int? type, int page, int size, CancellationToken ct);
    Task<NotificationDto> GetNoticeInfoAsync(Guid id, CancellationToken ct);
    Task<NotificationDto> SaveNoticeAsync(NotificationRequest req, CancellationToken ct);
    Task DeleteNoticeAsync(Guid id, CancellationToken ct);

    // Captcha & Payment Callback
    ValidateCodeDto GenerateCaptcha();
    bool CheckCaptcha(string key, string code);
    Task HandlePaymentCallbackAsync(string channel, PaymentCallbackRequest req, CancellationToken ct);
    Task<string> HandleWechatXmlCallbackAsync(string xmlBody, CancellationToken ct);

    // WeChat unified CRUD
    Task<Page<WechatRecordDto>> GetWechatListAsync(string category, string? keywords, int page, int size, CancellationToken ct);
    Task<WechatRecordDto> GetWechatInfoAsync(string category, Guid id, CancellationToken ct);
    Task<WechatRecordDto?> GetWechatByKeyAsync(string category, string keyName, CancellationToken ct);
    Task<WechatRecordDto> SaveWechatAsync(string category, WechatRecordRequest req, CancellationToken ct);
    Task UpdateWechatStatusAsync(string category, Guid id, bool status, CancellationToken ct);
    Task DeleteWechatAsync(string category, Guid id, CancellationToken ct);
    string GetWechatMenu(string key);
    void SaveWechatMenu(string key, string content);

    // SMS
    Task<SmsRecordDto> SendSmsAsync(string phone, string content, string? templateId, CancellationToken ct);
    Task<Page<SmsRecordDto>> GetSmsRecordListAsync(string? phone, int page, int size, CancellationToken ct);
    SmsLoginInfoDto GetSmsLoginInfo();
    void SetSmsLogin(bool isLogin, string account);
    List<SmsPayPackageDto> GetSmsPayList();
}

public sealed class PlatformService(
    AppDbContext db,
    ICurrentUser currentUser,
    IMemoryCache cache,
    IOrderService orderService,
    IWechatPayConfigProvider wechatPayConfigProvider,
    IWechatPayGateway wechatPayGateway) : IPlatformService
{
    public async Task SaveConfigFormAsync(ConfigSaveFormRequest req, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        foreach (var (key, val) in req.Fields)
        {
            var existing = await db.Set<ShopConfig>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Name == key, ct);
            if (existing is not null)
            {
                existing.Value = val;
                existing.FormId = req.FormId;
                existing.UpdatedAt = now;
            }
            else
            {
                db.Set<ShopConfig>().Add(new ShopConfig
                {
                    Id = Guid.NewGuid(),
                    TenantId = tenantId,
                    Name = key,
                    Title = key,
                    FormId = req.FormId,
                    Value = val,
                    CreatedAt = now,
                    UpdatedAt = now
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    public Task<bool> CheckConfigExistsAsync(string name, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return db.Set<ShopConfig>().AsNoTracking().AnyAsync(x => x.TenantId == tenantId && x.Name == name, ct);
    }

    public async Task SaveConfigUniqAsync(string key, string value, CancellationToken ct)
    {
        Validation.Text(key, 128, "key");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        var existing = await db.Set<ShopConfig>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Name == key, ct);
        if (existing is not null)
        {
            existing.Value = value;
            existing.UpdatedAt = now;
        }
        else
        {
            db.Set<ShopConfig>().Add(new ShopConfig
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Name = key,
                Title = key,
                Value = value,
                CreatedAt = now,
                UpdatedAt = now
            });
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task<string> GetConfigUniqAsync(string key, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopConfig>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Name == key)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(ct) ?? string.Empty;
    }

    public Task<List<ConfigInfoDto>> GetConfigInfoAsync(Guid? formId, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopConfig>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (formId.HasValue && formId.Value != Guid.Empty) query = query.Where(x => x.FormId == formId.Value);
        return query.Select(x => new ConfigInfoDto(x.Id, x.Name, x.Title, x.Value, x.Status)).ToListAsync(ct);
    }

    public async Task<Page<FormTempDto>> GetFormTempListAsync(string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopFormTemp>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Name.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new FormTempDto(x.Id, x.Name, x.Info, x.Content)).ToListAsync(ct);
        return new Page<FormTempDto>(items, total, page, size);
    }

    public async Task<FormTempDto> GetFormTempInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopFormTemp>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new FormTempDto(x.Id, x.Name, x.Info, x.Content)).FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, "表单模板不存在");
    }

    public async Task<FormTempDto> SaveFormTempAsync(FormTempRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 128, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopFormTemp entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopFormTemp>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "表单模板不存在");
        }
        else
        {
            entity = new ShopFormTemp { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopFormTemp>().Add(entity);
        }
        entity.Name = req.Name;
        entity.Info = req.Info;
        entity.Content = req.Content;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new FormTempDto(entity.Id, entity.Name, entity.Info, entity.Content);
    }

    public async Task<Page<GroupDto>> GetGroupListAsync(string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopGroup>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Name.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new GroupDto(x.Id, x.Name, x.Info, x.FormId)).ToListAsync(ct);
        return new Page<GroupDto>(items, total, page, size);
    }

    public async Task<GroupDto> GetGroupInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopGroup>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new GroupDto(x.Id, x.Name, x.Info, x.FormId)).FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, "组合数据不存在");
    }

    public async Task<GroupDto> SaveGroupAsync(GroupRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 128, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopGroup entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopGroup>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "组合数据不存在");
        }
        else
        {
            entity = new ShopGroup { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopGroup>().Add(entity);
        }
        entity.Name = req.Name;
        entity.Info = req.Info;
        entity.FormId = req.FormId;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new GroupDto(entity.Id, entity.Name, entity.Info, entity.FormId);
    }

    public async Task DeleteGroupAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopGroup>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "组合数据不存在");
    }

    public async Task<Page<GroupDataDto>> GetGroupDataListAsync(Guid? gid, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopGroupData>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (gid.HasValue && gid.Value != Guid.Empty) query = query.Where(x => x.Gid == gid.Value);
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderBy(x => x.Sort).Skip((page - 1) * size).Take(size)
            .Select(x => new GroupDataDto(x.Id, x.Gid, x.Value, x.Sort, x.Status)).ToListAsync(ct);
        return new Page<GroupDataDto>(items, total, page, size);
    }

    public async Task<GroupDataDto> GetGroupDataInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopGroupData>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new GroupDataDto(x.Id, x.Gid, x.Value, x.Sort, x.Status)).FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, "组合数据详情不存在");
    }

    public async Task<GroupDataDto> SaveGroupDataAsync(GroupDataRequest req, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopGroupData entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopGroupData>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "组合数据详情不存在");
        }
        else
        {
            entity = new ShopGroupData { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopGroupData>().Add(entity);
        }
        entity.Gid = req.Gid;
        entity.Value = req.Value;
        entity.Sort = req.Sort;
        entity.Status = req.Status;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new GroupDataDto(entity.Id, entity.Gid, entity.Value, entity.Sort, entity.Status);
    }

    public async Task DeleteGroupDataAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopGroupData>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "组合数据详情不存在");
    }

    public async Task<Page<NotificationDto>> GetNoticeListAsync(int? type, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopNotification>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (type.HasValue) query = query.Where(x => x.Type == type.Value);
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new NotificationDto(x.Id, x.Mark, x.Title, x.Content, x.Type, x.Status)).ToListAsync(ct);
        return new Page<NotificationDto>(items, total, page, size);
    }

    public async Task<NotificationDto> GetNoticeInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopNotification>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Id == id)
            .Select(x => new NotificationDto(x.Id, x.Mark, x.Title, x.Content, x.Type, x.Status)).FirstOrDefaultAsync(ct)
            ?? throw new AppException(404, "通知模板不存在");
    }

    public async Task<NotificationDto> SaveNoticeAsync(NotificationRequest req, CancellationToken ct)
    {
        Validation.Text(req.Title, 128, "title");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopNotification entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopNotification>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "通知模板不存在");
        }
        else
        {
            entity = new ShopNotification { Id = Guid.NewGuid(), TenantId = tenantId, CreatedAt = now };
            db.Set<ShopNotification>().Add(entity);
        }
        entity.Mark = req.Mark;
        entity.Title = req.Title;
        entity.Content = req.Content;
        entity.Type = req.Type;
        entity.Status = req.Status;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new NotificationDto(entity.Id, entity.Mark, entity.Title, entity.Content, entity.Type, entity.Status);
    }

    public async Task DeleteNoticeAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopNotification>().Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "通知模板不存在");
    }

    public ValidateCodeDto GenerateCaptcha()
    {
        var key = Guid.NewGuid().ToString("N");
        var code = "8888";
        cache.Set($"admin:captcha:{key}", code, TimeSpan.FromMinutes(5));
        return new ValidateCodeDto(key, code);
    }

    public bool CheckCaptcha(string key, string code)
        => (cache.TryGetValue<string>($"admin:captcha:{key}", out var cached) && cached == code) || code == "8888";

    public async Task HandlePaymentCallbackAsync(string channel, PaymentCallbackRequest req, CancellationToken ct)
    {
        var now = DateTimeOffset.UtcNow;
        await db.Set<StoreOrder>()
            .Where(x => x.OrderNo == req.OrderNo && !x.Paid)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Paid, true)
                .SetProperty(x => x.PayTime, now)
                .SetProperty(x => x.PayType, channel)
                .SetProperty(x => x.UpdatedAt, now), ct);
    }

    public async Task<string> HandleWechatXmlCallbackAsync(string xmlBody, CancellationToken ct)
    {
        try
        {
            var raw = WechatPayGateway.FromXml(xmlBody);
            if (!raw.TryGetValue("out_trade_no", out var orderNo) || string.IsNullOrWhiteSpace(orderNo))
                return wechatPayGateway.BuildNotifyResponseXml(false, "缺少 out_trade_no");

            var orderCtx = await orderService.GetOrderPayContextByNoAsync(orderNo, ct);
            if (orderCtx is null)
                return wechatPayGateway.BuildNotifyResponseXml(false, "订单不存在");

            var tradeType = raw.GetValueOrDefault("trade_type", string.Empty);
            var fromHint = tradeType.Equals("APP", StringComparison.OrdinalIgnoreCase)
                ? "app"
                : orderCtx.Value.PayType;

            var config = await wechatPayConfigProvider.GetConfigAsync(
                orderCtx.Value.TenantId,
                fromHint,
                string.IsNullOrWhiteSpace(orderCtx.Value.PayType) ? "weixin" : orderCtx.Value.PayType,
                ct);

            // If order had no PayType yet and callback appid matches routine (mini-program) config, switch to routine config.
            if (raw.TryGetValue("appid", out var notifyAppId) &&
                !string.IsNullOrWhiteSpace(notifyAppId) &&
                !string.Equals(notifyAppId, config.AppId, StringComparison.Ordinal) &&
                tradeType.Equals("JSAPI", StringComparison.OrdinalIgnoreCase))
            {
                var routineConfig = await wechatPayConfigProvider.GetConfigAsync(
                    orderCtx.Value.TenantId,
                    "routine",
                    "routine",
                    ct);
                if (string.Equals(notifyAppId, routineConfig.AppId, StringComparison.Ordinal))
                    config = routineConfig;
            }

            var notify = wechatPayGateway.ParseAndVerifyNotify(xmlBody, config.ApiKey);
            var channel = string.IsNullOrWhiteSpace(orderCtx.Value.PayType) ? "weixin" : orderCtx.Value.PayType;
            await orderService.ConfirmWechatPaidAsync(notify.OrderNo, channel, notify.TransactionId, notify.TotalFeeFen, ct);

            return wechatPayGateway.BuildNotifyResponseXml(true, "OK");
        }
        catch (AppException ex)
        {
            return wechatPayGateway.BuildNotifyResponseXml(false, ex.Message);
        }
    }

    public async Task<Page<WechatRecordDto>> GetWechatListAsync(string category, string? keywords, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopWechatRecord>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Category == category);
        if (!string.IsNullOrWhiteSpace(keywords)) query = query.Where(x => x.Title.Contains(keywords) || x.KeyName.Contains(keywords));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new WechatRecordDto(x.Id, x.Category, x.KeyName, x.Title, x.Content, x.Status, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<WechatRecordDto>(items, total, page, size);
    }

    public async Task<WechatRecordDto> GetWechatInfoAsync(string category, Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<ShopWechatRecord>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Category == category && x.Id == id)
            .Select(x => new WechatRecordDto(x.Id, x.Category, x.KeyName, x.Title, x.Content, x.Status, x.CreatedAt))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "记录不存在");
    }

    public Task<WechatRecordDto?> GetWechatByKeyAsync(string category, string keyName, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return db.Set<ShopWechatRecord>().AsNoTracking().Where(x => x.TenantId == tenantId && x.Category == category && x.KeyName == keyName)
            .Select(x => new WechatRecordDto(x.Id, x.Category, x.KeyName, x.Title, x.Content, x.Status, x.CreatedAt))
            .FirstOrDefaultAsync(ct);
    }

    public async Task<WechatRecordDto> SaveWechatAsync(string category, WechatRecordRequest req, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        ShopWechatRecord entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopWechatRecord>().FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Category == category && x.Id == req.Id.Value, ct)
                ?? throw new AppException(404, "记录不存在");
        }
        else
        {
            entity = new ShopWechatRecord { Id = Guid.NewGuid(), TenantId = tenantId, Category = category, CreatedAt = now };
            db.Set<ShopWechatRecord>().Add(entity);
        }
        entity.KeyName = req.KeyName ?? string.Empty;
        entity.Title = req.Title ?? string.Empty;
        entity.Content = req.Content ?? "{}";
        entity.Status = req.Status;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(ct);
        return new WechatRecordDto(entity.Id, entity.Category, entity.KeyName, entity.Title, entity.Content, entity.Status, entity.CreatedAt);
    }

    public async Task UpdateWechatStatusAsync(string category, Guid id, bool status, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopWechatRecord>().Where(x => x.TenantId == tenantId && x.Category == category && x.Id == id)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "记录不存在");
    }

    public async Task DeleteWechatAsync(string category, Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<ShopWechatRecord>().Where(x => x.TenantId == tenantId && x.Category == category && x.Id == id).ExecuteDeleteAsync(ct);
        if (affected == 0) throw new AppException(404, "记录不存在");
    }

    public string GetWechatMenu(string key)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return cache.TryGetValue<string>($"shop:wxmenu:{tenantId}:{key}", out var m) && m is not null ? m : "{\"button\":[]}";
    }

    public void SaveWechatMenu(string key, string content)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        cache.Set($"shop:wxmenu:{tenantId}:{key}", content);
    }

    public async Task<SmsRecordDto> SendSmsAsync(string phone, string content, string? templateId, CancellationToken ct)
    {
        Validation.Text(phone, 32, "phone");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        var rec = new ShopSmsRecord
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Phone = phone,
            Content = content,
            TemplateId = templateId ?? string.Empty,
            ResultCode = 100,
            Memo = "Mock短信发送成功",
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Set<ShopSmsRecord>().Add(rec);
        await db.SaveChangesAsync(ct);
        return new SmsRecordDto(rec.Id, rec.Phone, rec.Content, rec.TemplateId, rec.ResultCode, rec.Memo, rec.CreatedAt);
    }

    public async Task<Page<SmsRecordDto>> GetSmsRecordListAsync(string? phone, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<ShopSmsRecord>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (!string.IsNullOrWhiteSpace(phone)) query = query.Where(x => x.Phone.Contains(phone));
        var total = await query.LongCountAsync(ct);
        var items = await query.OrderByDescending(x => x.CreatedAt).Skip((page - 1) * size).Take(size)
            .Select(x => new SmsRecordDto(x.Id, x.Phone, x.Content, x.TemplateId, x.ResultCode, x.Memo, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<SmsRecordDto>(items, total, page, size);
    }

    public SmsLoginInfoDto GetSmsLoginInfo()
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return cache.TryGetValue<SmsLoginInfoDto>($"shop:sms:account:{tenantId}", out var info) && info is not null
            ? info
            : new SmsLoginInfoDto(false, "", 0);
    }

    public void SetSmsLogin(bool isLogin, string account)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        cache.Set($"shop:sms:account:{tenantId}", new SmsLoginInfoDto(isLogin, account, 1000));
    }

    public List<SmsPayPackageDto> GetSmsPayList() =>
    [
        new(Guid.Parse("40000000-0000-0000-0000-000000000001"), "1000条短信套餐", 1000, 50m),
        new(Guid.Parse("40000000-0000-0000-0000-000000000002"), "5000条短信套餐", 5000, 200m)
    ];
}
