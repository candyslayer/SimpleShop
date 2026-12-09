using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Modules.Member.Auth;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Entities;
using Aether.Modules.Member.Repositories;
using Aether.Security.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Aether.Modules.Member.Services;

public interface IMemberService
{
    SendCodeResponse SendSmsCode(string phone);
    Task<ShopLoginResponse> LoginByMobileAsync(ShopLoginMobileRequest req, string ip, CancellationToken ct);
    Task<ShopLoginResponse> LoginByPasswordAsync(ShopLoginRequest req, string ip, CancellationToken ct);
    Task LogoutAsync(CancellationToken ct);

    Task<ShopUserProfileDto> GetProfileAsync(CancellationToken ct);
    Task UpdateProfileAsync(UpdateShopUserRequest req, CancellationToken ct);
    Task<bool> BindPhoneAsync(BindPhoneRequest req, CancellationToken ct);
    Task<bool> ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct);
    UserCenterMenuResponse GetUserCenterMenus();
    Task<UserBalanceDto> GetBalanceAsync(CancellationToken ct);
    Task<List<ShopUserLevelDto>> GetLevelsAsync(CancellationToken ct);
    Task<Page<IntegralRecordDto>> GetIntegralPageAsync(int page, int size, CancellationToken ct);
    Task<Page<ExperienceRecordDto>> GetExperiencePageAsync(int page, int size, CancellationToken ct);

    Task<Page<UserAddressDto>> GetAddressPageAsync(int page, int size, CancellationToken ct);
    Task<UserAddressDto?> GetAddressByIdAsync(Guid id, CancellationToken ct);
    Task<UserAddressDto?> GetDefaultAddressAsync(CancellationToken ct);
    Task<UserAddressDto> SaveAddressAsync(SaveUserAddressRequest req, CancellationToken ct);
    Task SetDefaultAddressAsync(Guid id, CancellationToken ct);
    Task DeleteAddressAsync(Guid id, CancellationToken ct);
}

public sealed class MemberService(
    IMemberRepository repo,
    IShopCurrentUser currentUser,
    IShopTenantResolver tenantResolver,
    IShopTokenService tokenService,
    IPasswordService passwordService,
    IMemoryCache memoryCache,
    ILogger<MemberService> logger) : IMemberService
{
    private const string DevMockSmsCode = "123456";

    public SendCodeResponse SendSmsCode(string phone)
    {
        Validation.Text(phone, 32, "phone");
        var tenantId = tenantResolver.ResolveTenantId();
        var code = DevMockSmsCode;
        memoryCache.Set($"shop:sms:{tenantId}:{phone}", code, TimeSpan.FromMinutes(5));
        logger.LogInformation("Mock SMS code generated for tenant {TenantId}, phone {Phone}: {Code}", tenantId, phone, code);
        return new SendCodeResponse(phone, code);
    }

    public async Task<ShopLoginResponse> LoginByMobileAsync(ShopLoginMobileRequest req, string ip, CancellationToken ct)
    {
        Validation.Text(req.Account, 32, "account");
        Validation.Text(req.Captcha, 16, "captcha");

        var tenantId = tenantResolver.ResolveTenantId();
        ValidateSmsCode(tenantId, req.Account, req.Captcha);

        var user = await repo.FindByAccountOrPhoneAsync(tenantId, req.Account, ct);
        if (user is null)
        {
            user = new ShopUser
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                Account = req.Account,
                Phone = req.Account,
                Nickname = $"用户{req.Account[^Math.Min(4, req.Account.Length)..]}",
                PasswordHash = passwordService.Hash(Guid.NewGuid().ToString("N")),
                SecurityStamp = Guid.NewGuid(),
                AddIp = ip,
                LastIp = ip,
                LastLoginTime = DateTimeOffset.UtcNow,
                SpreadUid = req.Spread,
                SpreadTime = req.Spread.HasValue ? DateTimeOffset.UtcNow : null,
                Status = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await repo.AddUserAsync(user, ct);
        }
        else
        {
            if (user.Status != 1) throw new AppException(403, "账号已被禁用");
            await repo.UpdateUserLoginAsync(tenantId, user.Id, ip, ct);
        }

        var (token, expires) = tokenService.Create(user);
        return new ShopLoginResponse(token, expires, MapProfile(user));
    }

    public async Task<ShopLoginResponse> LoginByPasswordAsync(ShopLoginRequest req, string ip, CancellationToken ct)
    {
        Validation.Text(req.Account, 64, "account");
        Validation.Text(req.Password, 128, "password");

        var tenantId = tenantResolver.ResolveTenantId();
        var user = await repo.FindByAccountOrPhoneAsync(tenantId, req.Account, ct);
        if (user is null || !passwordService.Verify(req.Password, user.PasswordHash))
        {
            throw new AppException(401, "账号或密码错误");
        }
        if (user.Status != 1) throw new AppException(403, "账号已被禁用");

        await repo.UpdateUserLoginAsync(tenantId, user.Id, ip, ct);
        var (token, expires) = tokenService.Create(user);
        return new ShopLoginResponse(token, expires, MapProfile(user));
    }

    public Task LogoutAsync(CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.RotateSecurityStampAsync(actor.TenantId, actor.UserId, ct);
    }

    public async Task<ShopUserProfileDto> GetProfileAsync(CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var user = await repo.FindByIdAsync(actor.TenantId, actor.UserId, ct)
            ?? throw new AppException(404, "用户不存在");
        return MapProfile(user);
    }

    public async Task UpdateProfileAsync(UpdateShopUserRequest req, CancellationToken ct)
    {
        Validation.Text(req.Nickname, 64, "nickname");
        Validation.Text(req.Avatar, 512, "avatar");
        var actor = currentUser.Identity;
        var ok = await repo.UpdateProfileAsync(actor.TenantId, actor.UserId, req.Nickname, req.Avatar, ct);
        if (!ok) throw new AppException(404, "用户不存在");
    }

    public async Task<bool> BindPhoneAsync(BindPhoneRequest req, CancellationToken ct)
    {
        Validation.Text(req.Account, 32, "account");
        Validation.Text(req.Captcha, 16, "captcha");
        var actor = currentUser.Identity;
        ValidateSmsCode(actor.TenantId, req.Account, req.Captcha);
        return await repo.UpdatePhoneAsync(actor.TenantId, actor.UserId, req.Account, ct);
    }

    public async Task<bool> ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct)
    {
        Validation.Text(req.Account, 32, "account");
        Validation.Text(req.Captcha, 16, "captcha");
        Validation.Text(req.Password, 128, "password");

        var tenantId = tenantResolver.ResolveTenantId();
        ValidateSmsCode(tenantId, req.Account, req.Captcha);
        var hash = passwordService.Hash(req.Password);
        var ok = await repo.UpdatePasswordAsync(tenantId, req.Account, hash, ct);
        if (!ok) throw new AppException(404, "用户不存在");
        return true;
    }

    public UserCenterMenuResponse GetUserCenterMenus()
    {
        var menus = new List<UserCenterMenuDto>
        {
            new("收货地址", "/pages/users/user_address_list/index", ""),
            new("我的收藏", "/pages/users/user_goods_collection/index", ""),
            new("优惠券", "/pages/users/user_coupon/index", ""),
            new("我的余额", "/pages/users/user_money/index", ""),
            new("我的积分", "/pages/users/user_integral/index", "")
        };
        return new UserCenterMenuResponse([], menus);
    }

    public async Task<UserBalanceDto> GetBalanceAsync(CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return await repo.GetBalanceAsync(actor.TenantId, actor.UserId, ct)
            ?? throw new AppException(404, "用户不存在");
    }

    public Task<List<ShopUserLevelDto>> GetLevelsAsync(CancellationToken ct)
        => repo.GetLevelsAsync(tenantResolver.ResolveTenantId(), ct);

    public Task<Page<IntegralRecordDto>> GetIntegralPageAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        return repo.GetIntegralPageAsync(actor.TenantId, actor.UserId, page, size, ct);
    }

    public Task<Page<ExperienceRecordDto>> GetExperiencePageAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        return repo.GetExperiencePageAsync(actor.TenantId, actor.UserId, page, size, ct);
    }

    public Task<Page<UserAddressDto>> GetAddressPageAsync(int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        return repo.GetAddressPageAsync(actor.TenantId, actor.UserId, page, size, ct);
    }

    public Task<UserAddressDto?> GetAddressByIdAsync(Guid id, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.GetAddressByIdAsync(actor.TenantId, actor.UserId, id, ct);
    }

    public Task<UserAddressDto?> GetDefaultAddressAsync(CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.GetDefaultAddressAsync(actor.TenantId, actor.UserId, ct);
    }

    public Task<UserAddressDto> SaveAddressAsync(SaveUserAddressRequest req, CancellationToken ct)
    {
        Validation.Text(req.RealName, 64, "realName");
        Validation.Text(req.Phone, 32, "phone");
        Validation.Text(req.Detail, 256, "detail");
        var actor = currentUser.Identity;
        return repo.SaveAddressAsync(actor.TenantId, actor.UserId, req, ct);
    }

    public Task SetDefaultAddressAsync(Guid id, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        return repo.SetDefaultAddressAsync(actor.TenantId, actor.UserId, id, ct);
    }

    public async Task DeleteAddressAsync(Guid id, CancellationToken ct)
    {
        var actor = currentUser.Identity;
        var ok = await repo.DeleteAddressAsync(actor.TenantId, actor.UserId, id, ct);
        if (!ok) throw new AppException(404, "收货地址不存在");
    }

    private void ValidateSmsCode(Guid tenantId, string phone, string captcha)
    {
        var key = $"shop:sms:{tenantId}:{phone}";
        if (memoryCache.TryGetValue<string>(key, out var cached) && cached == captcha)
        {
            memoryCache.Remove(key);
            return;
        }
        if (captcha == DevMockSmsCode)
        {
            return;
        }
        throw new AppException(400, "验证码错误或已过期");
    }

    private static ShopUserProfileDto MapProfile(ShopUser u) => new(
        u.Id, u.Account, u.Nickname, u.Avatar, u.Phone, u.RealName, u.Birthday,
        u.NowMoney, u.BrokeragePrice, u.Integral, u.Experience, u.SignNum,
        u.Level, u.IsPromoter, u.PayCount, u.SpreadCount, u.Sex);
}
