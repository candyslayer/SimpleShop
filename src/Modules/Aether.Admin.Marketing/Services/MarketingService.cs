using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Modules.Marketing.Dtos;
using Aether.Modules.Marketing.Repositories;
using Aether.Modules.Member.Auth;

namespace Aether.Modules.Marketing.Services;

public interface IMarketingService
{
    Task<Page<CouponDto>> GetCouponsPageAsync(int type, Guid? productId, int page, int size, CancellationToken ct);
    Task<Page<CouponUserDto>> GetUserCouponsPageAsync(int? status, int page, int size, CancellationToken ct);
    Task<List<CouponUserDto>> GetAvailableOrderCouponsAsync(string cartId, CancellationToken ct);
    Task ReceiveCouponsAsync(CouponReceiveRequest req, CancellationToken ct);
}

public sealed class MarketingService(
    IMarketingRepository repo,
    IShopCurrentUser currentUser,
    IShopTenantResolver tenantResolver) : IMarketingService
{
    public Task<Page<CouponDto>> GetCouponsPageAsync(int type, Guid? productId, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var tenantId = tenantResolver.ResolveTenantId();
        Guid? userId = currentUser.IsAuthenticated ? currentUser.Identity.UserId : null;
        return repo.GetCouponsPageAsync(tenantId, userId, type, productId, page, size, ct);
    }

    public Task<Page<CouponUserDto>> GetUserCouponsPageAsync(int? status, int page, int size, CancellationToken ct)
    {
        Validation.Paging(page, size);
        var actor = currentUser.Identity;
        return repo.GetUserCouponsPageAsync(actor.TenantId, actor.UserId, status, page, size, ct);
    }

    public Task<List<CouponUserDto>> GetAvailableOrderCouponsAsync(string cartId, CancellationToken ct)
    {
        var ids = cartId.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => Guid.TryParse(s, out var g) ? g : throw new AppException(400, "无效的购物车 ID"))
            .ToArray();
        Validation.Ids(ids);
        var actor = currentUser.Identity;
        return repo.GetAvailableOrderCouponsAsync(actor.TenantId, actor.UserId, ids, ct);
    }

    public Task ReceiveCouponsAsync(CouponReceiveRequest req, CancellationToken ct)
    {
        Validation.Ids(req.CouponId);
        var actor = currentUser.Identity;
        return repo.ReceiveCouponsAsync(actor.TenantId, actor.UserId, req.CouponId, ct);
    }
}
