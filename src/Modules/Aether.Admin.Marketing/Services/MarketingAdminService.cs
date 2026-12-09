using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Data.Context;
using Aether.Modules.Marketing.Dtos;
using Aether.Modules.Marketing.Entities;
using Aether.Security.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Marketing.Services;

public interface IMarketingAdminService
{
    Task<Page<AdminCouponDetailDto>> GetCouponListAsync(string? name, int? type, int? useType, bool? status, int page, int size, CancellationToken ct);
    Task<AdminCouponDetailDto> GetCouponInfoAsync(Guid id, CancellationToken ct);
    Task<Guid> SaveCouponAsync(AdminCouponSaveRequest req, CancellationToken ct);
    Task UpdateCouponStatusAsync(Guid id, bool status, CancellationToken ct);
    Task<Page<AdminCouponUserDto>> GetCouponUserListAsync(Guid? couponId, Guid? uid, string? name, int? status, int page, int size, CancellationToken ct);
    Task SendCouponToUserAsync(Guid couponId, Guid uid, CancellationToken ct);
}

public sealed class MarketingAdminService(AppDbContext db, ICurrentUser currentUser) : IMarketingAdminService
{
    public async Task<Page<AdminCouponDetailDto>> GetCouponListAsync(string? name, int? type, int? useType, bool? status, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreCoupon>().AsNoTracking().Where(x => x.TenantId == tenantId && !x.IsDel);

        if (!string.IsNullOrWhiteSpace(name)) query = query.Where(x => x.Name.Contains(name));
        if (type.HasValue) query = query.Where(x => x.Type == type.Value);
        if (useType.HasValue) query = query.Where(x => x.UseType == useType.Value);
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.Sort).ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminCouponDetailDto(
                x.Id, x.Name, x.Money, x.IsLimited, x.Total, x.LastTotal, x.UseType, x.PrimaryKey,
                x.MinPrice, x.ReceiveStartTime, x.ReceiveEndTime, x.IsFixedTime, x.UseStartTime, x.UseEndTime,
                x.Day, x.Type, x.Sort, x.Status, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminCouponDetailDto>(items, total, page, size);
    }

    public async Task<AdminCouponDetailDto> GetCouponInfoAsync(Guid id, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        return await db.Set<StoreCoupon>().AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Id == id && !x.IsDel)
            .Select(x => new AdminCouponDetailDto(
                x.Id, x.Name, x.Money, x.IsLimited, x.Total, x.LastTotal, x.UseType, x.PrimaryKey,
                x.MinPrice, x.ReceiveStartTime, x.ReceiveEndTime, x.IsFixedTime, x.UseStartTime, x.UseEndTime,
                x.Day, x.Type, x.Sort, x.Status, x.CreatedAt))
            .FirstOrDefaultAsync(ct) ?? throw new AppException(404, "优惠券不存在");
    }

    public async Task<Guid> SaveCouponAsync(AdminCouponSaveRequest req, CancellationToken ct)
    {
        Validation.Text(req.Name, 64, "name");
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        var entity = new StoreCoupon
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Name = req.Name,
            Money = req.Money,
            IsLimited = req.IsLimited,
            Total = req.Total,
            LastTotal = req.Total,
            UseType = req.UseType,
            PrimaryKey = req.PrimaryKey ?? string.Empty,
            MinPrice = req.MinPrice,
            ReceiveStartTime = req.ReceiveStartTime,
            ReceiveEndTime = req.ReceiveEndTime,
            IsFixedTime = req.IsFixedTime,
            UseStartTime = req.UseStartTime,
            UseEndTime = req.UseEndTime,
            Day = req.Day,
            Type = req.Type,
            Sort = req.Sort,
            Status = req.Status,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Set<StoreCoupon>().Add(entity);
        await db.SaveChangesAsync(ct);
        return entity.Id;
    }

    public async Task UpdateCouponStatusAsync(Guid id, bool status, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var affected = await db.Set<StoreCoupon>()
            .Where(x => x.TenantId == tenantId && x.Id == id && !x.IsDel)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Status, status).SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new AppException(404, "优惠券不存在");
    }

    public async Task<Page<AdminCouponUserDto>> GetCouponUserListAsync(Guid? couponId, Guid? uid, string? name, int? status, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = currentUser.Snapshot.TenantId;
        var query = db.Set<StoreCouponUser>().AsNoTracking().Where(x => x.TenantId == tenantId);
        if (couponId.HasValue && couponId.Value != Guid.Empty) query = query.Where(x => x.CouponId == couponId.Value);
        if (uid.HasValue && uid.Value != Guid.Empty) query = query.Where(x => x.UserId == uid.Value);
        if (!string.IsNullOrWhiteSpace(name)) query = query.Where(x => x.Name.Contains(name));
        if (status.HasValue) query = query.Where(x => x.Status == status.Value);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(x => new AdminCouponUserDto(
                x.Id, x.CouponId, x.UserId, x.Name, x.Money, x.MinPrice,
                x.Type, x.Status, x.StartTime, x.EndTime, x.UseTime, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<AdminCouponUserDto>(items, total, page, size);
    }

    public async Task SendCouponToUserAsync(Guid couponId, Guid uid, CancellationToken ct)
    {
        var tenantId = currentUser.Snapshot.TenantId;
        var now = DateTimeOffset.UtcNow;
        var coupon = await db.Set<StoreCoupon>().AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.Id == couponId && !x.IsDel, ct)
            ?? throw new AppException(404, "优惠券不存在");

        var start = coupon.IsFixedTime ? coupon.UseStartTime ?? now : now;
        var end = coupon.IsFixedTime ? coupon.UseEndTime : (coupon.Day > 0 ? now.AddDays(coupon.Day) : null);

        db.Set<StoreCouponUser>().Add(new StoreCouponUser
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            CouponId = coupon.Id,
            UserId = uid,
            Name = coupon.Name,
            Money = coupon.Money,
            MinPrice = coupon.MinPrice,
            Type = "send",
            Status = 0,
            StartTime = start,
            EndTime = end,
            UseType = coupon.UseType,
            PrimaryKey = coupon.PrimaryKey,
            CreatedAt = now,
            UpdatedAt = now
        });
        await db.SaveChangesAsync(ct);
    }
}
