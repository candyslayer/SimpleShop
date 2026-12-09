using Aether.Common.DTOs;
using Aether.Data.Context;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Member.Repositories;

public interface IMemberRepository
{
    Task<ShopUser?> FindByAccountOrPhoneAsync(Guid tenantId, string accountOrPhone, CancellationToken ct);
    Task<ShopUser?> FindByIdAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task AddUserAsync(ShopUser user, CancellationToken ct);
    Task UpdateUserLoginAsync(Guid tenantId, Guid userId, string ip, CancellationToken ct);
    Task RotateSecurityStampAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<bool> UpdateProfileAsync(Guid tenantId, Guid userId, string nickname, string avatar, CancellationToken ct);
    Task<bool> UpdatePhoneAsync(Guid tenantId, Guid userId, string phone, CancellationToken ct);
    Task<bool> UpdatePasswordAsync(Guid tenantId, string phone, string passwordHash, CancellationToken ct);
    Task<UserBalanceDto?> GetBalanceAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<List<ShopUserLevelDto>> GetLevelsAsync(Guid tenantId, CancellationToken ct);
    Task<Page<IntegralRecordDto>> GetIntegralPageAsync(Guid tenantId, Guid userId, int page, int size, CancellationToken ct);
    Task<Page<ExperienceRecordDto>> GetExperiencePageAsync(Guid tenantId, Guid userId, int page, int size, CancellationToken ct);

    Task<Page<UserAddressDto>> GetAddressPageAsync(Guid tenantId, Guid userId, int page, int size, CancellationToken ct);
    Task<UserAddressDto?> GetAddressByIdAsync(Guid tenantId, Guid userId, Guid id, CancellationToken ct);
    Task<UserAddressDto?> GetDefaultAddressAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<UserAddressDto> SaveAddressAsync(Guid tenantId, Guid userId, SaveUserAddressRequest req, CancellationToken ct);
    Task SetDefaultAddressAsync(Guid tenantId, Guid userId, Guid id, CancellationToken ct);
    Task<bool> DeleteAddressAsync(Guid tenantId, Guid userId, Guid id, CancellationToken ct);
}

public sealed class MemberRepository(AppDbContext db) : IMemberRepository
{
    public Task<ShopUser?> FindByAccountOrPhoneAsync(Guid tenantId, string accountOrPhone, CancellationToken ct) =>
        db.Set<ShopUser>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && !x.IsLogoff && (x.Account == accountOrPhone || x.Phone == accountOrPhone), ct);

    public Task<ShopUser?> FindByIdAsync(Guid tenantId, Guid userId, CancellationToken ct) =>
        db.Set<ShopUser>()
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.TenantId == tenantId && !x.IsLogoff && x.Id == userId, ct);

    public async Task AddUserAsync(ShopUser user, CancellationToken ct)
    {
        db.Set<ShopUser>().Add(user);
        await db.SaveChangesAsync(ct);
    }

    public Task UpdateUserLoginAsync(Guid tenantId, Guid userId, string ip, CancellationToken ct) =>
        db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.LastIp, ip)
                .SetProperty(x => x.LastLoginTime, DateTimeOffset.UtcNow)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);

    public Task RotateSecurityStampAsync(Guid tenantId, Guid userId, CancellationToken ct) =>
        db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.SecurityStamp, Guid.NewGuid())
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);

    public async Task<bool> UpdateProfileAsync(Guid tenantId, Guid userId, string nickname, string avatar, CancellationToken ct)
    {
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == userId && !x.IsLogoff)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Nickname, nickname)
                .SetProperty(x => x.Avatar, avatar)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        return affected > 0;
    }

    public async Task<bool> UpdatePhoneAsync(Guid tenantId, Guid userId, string phone, CancellationToken ct)
    {
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && x.Id == userId && !x.IsLogoff)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Phone, phone)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        return affected > 0;
    }

    public async Task<bool> UpdatePasswordAsync(Guid tenantId, string phone, string passwordHash, CancellationToken ct)
    {
        var affected = await db.Set<ShopUser>()
            .Where(x => x.TenantId == tenantId && (x.Phone == phone || x.Account == phone) && !x.IsLogoff)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.PasswordHash, passwordHash)
                .SetProperty(x => x.SecurityStamp, Guid.NewGuid())
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        return affected > 0;
    }

    public async Task<UserBalanceDto?> GetBalanceAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        var user = await db.Set<ShopUser>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.Id == userId)
            .Select(x => new { x.NowMoney, x.BrokeragePrice })
            .FirstOrDefaultAsync(ct);
        if (user is null) return null;

        var rechargeSum = await db.Set<ShopUserBill>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Category == "now_money" && x.Type == "recharge" && x.Status == 1)
            .SumAsync(x => (decimal?)x.Number, ct) ?? 0m;

        var spendSum = await db.Set<ShopUserBill>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Category == "now_money" && x.Pm == 0 && x.Status == 1)
            .SumAsync(x => (decimal?)x.Number, ct) ?? 0m;

        return new UserBalanceDto(user.NowMoney, rechargeSum, spendSum, user.BrokeragePrice);
    }

    public Task<List<ShopUserLevelDto>> GetLevelsAsync(Guid tenantId, CancellationToken ct) =>
        db.Set<ShopUserLevel>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && !x.IsDel && x.IsShow)
            .OrderBy(x => x.Grade)
            .Select(x => new ShopUserLevelDto(x.Id, x.Name, x.Experience, x.Grade, x.Discount, x.Icon))
            .ToListAsync(ct);

    public async Task<Page<IntegralRecordDto>> GetIntegralPageAsync(Guid tenantId, Guid userId, int page, int size, CancellationToken ct)
    {
        var query = db.Set<ShopUserIntegralRecord>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Status == 1);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new IntegralRecordDto(x.Id, x.LinkId, x.LinkType, x.Type, x.Title, x.Integral, x.Balance, x.Mark, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<IntegralRecordDto>(items, total, page, size);
    }

    public async Task<Page<ExperienceRecordDto>> GetExperiencePageAsync(Guid tenantId, Guid userId, int page, int size, CancellationToken ct)
    {
        var query = db.Set<ShopUserExperienceRecord>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Status == 1);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new ExperienceRecordDto(x.Id, x.LinkId, x.LinkType, x.Type, x.Title, x.Experience, x.Balance, x.Mark, x.CreatedAt))
            .ToListAsync(ct);
        return new Page<ExperienceRecordDto>(items, total, page, size);
    }

    public async Task<Page<UserAddressDto>> GetAddressPageAsync(Guid tenantId, Guid userId, int page, int size, CancellationToken ct)
    {
        var query = db.Set<ShopUserAddress>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && !x.IsDel);

        var total = await query.LongCountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.IsDefault)
            .ThenByDescending(x => x.CreatedAt)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new UserAddressDto(
                x.Id, x.RealName, x.Phone, x.Province, x.City, x.CityId,
                x.District, x.Detail, x.PostCode, x.Longitude, x.Latitude, x.IsDefault))
            .ToListAsync(ct);
        return new Page<UserAddressDto>(items, total, page, size);
    }

    public Task<UserAddressDto?> GetAddressByIdAsync(Guid tenantId, Guid userId, Guid id, CancellationToken ct) =>
        db.Set<ShopUserAddress>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == id && !x.IsDel)
            .Select(x => new UserAddressDto(
                x.Id, x.RealName, x.Phone, x.Province, x.City, x.CityId,
                x.District, x.Detail, x.PostCode, x.Longitude, x.Latitude, x.IsDefault))
            .FirstOrDefaultAsync(ct);

    public Task<UserAddressDto?> GetDefaultAddressAsync(Guid tenantId, Guid userId, CancellationToken ct) =>
        db.Set<ShopUserAddress>()
            .AsNoTracking()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && !x.IsDel && x.IsDefault)
            .Select(x => new UserAddressDto(
                x.Id, x.RealName, x.Phone, x.Province, x.City, x.CityId,
                x.District, x.Detail, x.PostCode, x.Longitude, x.Latitude, x.IsDefault))
            .FirstOrDefaultAsync(ct);

    public async Task<UserAddressDto> SaveAddressAsync(Guid tenantId, Guid userId, SaveUserAddressRequest req, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        if (req.IsDefault)
        {
            await db.Set<ShopUserAddress>()
                .Where(x => x.TenantId == tenantId && x.UserId == userId && !x.IsDel && x.IsDefault)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDefault, false), ct);
        }

        ShopUserAddress entity;
        if (req.Id.HasValue && req.Id.Value != Guid.Empty)
        {
            entity = await db.Set<ShopUserAddress>()
                .FirstOrDefaultAsync(x => x.TenantId == tenantId && x.UserId == userId && x.Id == req.Id.Value && !x.IsDel, ct)
                ?? throw new Common.Exceptions.AppException(404, "收货地址不存在");
            entity.RealName = req.RealName;
            entity.Phone = req.Phone;
            entity.Province = req.Address.Province;
            entity.City = req.Address.City;
            entity.CityId = req.Address.CityId;
            entity.District = req.Address.District;
            entity.Detail = req.Detail;
            entity.IsDefault = req.IsDefault;
            entity.UpdatedAt = DateTimeOffset.UtcNow;
        }
        else
        {
            entity = new ShopUserAddress
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                UserId = userId,
                RealName = req.RealName,
                Phone = req.Phone,
                Province = req.Address.Province,
                City = req.Address.City,
                CityId = req.Address.CityId,
                District = req.Address.District,
                Detail = req.Detail,
                IsDefault = req.IsDefault,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            db.Set<ShopUserAddress>().Add(entity);
        }

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        return new UserAddressDto(
            entity.Id, entity.RealName, entity.Phone, entity.Province, entity.City, entity.CityId,
            entity.District, entity.Detail, entity.PostCode, entity.Longitude, entity.Latitude, entity.IsDefault);
    }

    public async Task SetDefaultAddressAsync(Guid tenantId, Guid userId, Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Set<ShopUserAddress>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && !x.IsDel && x.IsDefault)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDefault, false), ct);

        var affected = await db.Set<ShopUserAddress>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == id && !x.IsDel)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsDefault, true)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        if (affected == 0) throw new Common.Exceptions.AppException(404, "收货地址不存在");

        await tx.CommitAsync(ct);
    }

    public async Task<bool> DeleteAddressAsync(Guid tenantId, Guid userId, Guid id, CancellationToken ct)
    {
        var affected = await db.Set<ShopUserAddress>()
            .Where(x => x.TenantId == tenantId && x.UserId == userId && x.Id == id && !x.IsDel)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.IsDel, true)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
        return affected > 0;
    }
}
