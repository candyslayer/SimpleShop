using Aether.Common.DTOs;
using Aether.Modules.Member.Auth;
using Aether.Modules.Member.Dtos;
using Aether.Modules.Member.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.Modules.Member.Endpoints;

public static class MemberEndpoints
{
    public static IEndpointRouteBuilder MapMemberEndpoints(this IEndpointRouteBuilder app)
    {
        // 1. Auth
        var auth = app.MapGroup("/api/front").WithTags("ShopAuth");

        auth.MapPost("/sendCode", (string phone, IMemberService service) =>
            Ok(service.SendSmsCode(phone)))
            .AllowAnonymous();

        auth.MapPost("/login/mobile", async (ShopLoginMobileRequest request, HttpContext http, IMemberService service, CancellationToken ct) =>
            Ok(await service.LoginByMobileAsync(request, http.Connection.RemoteIpAddress?.ToString() ?? "", ct)))
            .AllowAnonymous();

        auth.MapPost("/login", async (ShopLoginRequest request, HttpContext http, IMemberService service, CancellationToken ct) =>
            Ok(await service.LoginByPasswordAsync(request, http.Connection.RemoteIpAddress?.ToString() ?? "", ct)))
            .AllowAnonymous();

        auth.MapGet("/logout", async (IMemberService service, CancellationToken ct) =>
        {
            await service.LogoutAsync(ct);
            return Done();
        }).RequireShopAuth();

        auth.MapPost("/register/reset", async (ResetPasswordRequest request, IMemberService service, CancellationToken ct) =>
            Ok(await service.ResetPasswordAsync(request, ct)))
            .AllowAnonymous();

        // 2. User Center
        var user = app.MapGroup("/api/front").WithTags("ShopUser");

        user.MapGet("/user", async (IMemberService service, CancellationToken ct) =>
            Ok(await service.GetProfileAsync(ct)))
            .RequireShopAuth();

        user.MapGet("/userinfo", async (IMemberService service, CancellationToken ct) =>
            Ok(await service.GetProfileAsync(ct)))
            .RequireShopAuth();

        user.MapPost("/user/edit", async (UpdateShopUserRequest request, IMemberService service, CancellationToken ct) =>
        {
            await service.UpdateProfileAsync(request, ct);
            return Done();
        }).RequireShopAuth();

        user.MapPost("/binding", async (BindPhoneRequest request, IMemberService service, CancellationToken ct) =>
            Ok(await service.BindPhoneAsync(request, ct)))
            .RequireShopAuth();

        user.MapGet("/menu/user", (IMemberService service) =>
            Ok(service.GetUserCenterMenus()))
            .RequireShopAuth();

        user.MapGet("/user/balance", async (IMemberService service, CancellationToken ct) =>
            Ok(await service.GetBalanceAsync(ct)))
            .RequireShopAuth();

        user.MapGet("/user/level/grade", async (IMemberService service, CancellationToken ct) =>
            Ok(await service.GetLevelsAsync(ct)))
            .RequireShopAuth();

        user.MapGet("/integral/list", async (IMemberService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetIntegralPageAsync(page, size, ct)))
            .RequireShopAuth();

        user.MapGet("/user/expList", async (IMemberService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetExperiencePageAsync(page, size, ct)))
            .RequireShopAuth();

        // 3. Address
        var addr = app.MapGroup("/api/front/address").WithTags("ShopAddress");

        addr.MapGet("/list", async (IMemberService service, CancellationToken ct, int page = 1, int size = 20) =>
            Ok(await service.GetAddressPageAsync(page, size, ct)))
            .RequireShopAuth();

        addr.MapGet("/detail/{id:guid}", async Task<Results<Ok<ApiResponse<UserAddressDto>>, NotFound>> (Guid id, IMemberService service, CancellationToken ct) =>
        {
            var item = await service.GetAddressByIdAsync(id, ct);
            return item is not null
                ? TypedResults.Ok(new ApiResponse<UserAddressDto>(0, "OK", item))
                : TypedResults.NotFound();
        }).RequireShopAuth();

        addr.MapGet("/default", async (IMemberService service, CancellationToken ct) =>
            Ok(await service.GetDefaultAddressAsync(ct)))
            .RequireShopAuth();

        addr.MapPost("/default/set", async (IdRequest request, IMemberService service, CancellationToken ct) =>
        {
            await service.SetDefaultAddressAsync(request.Id, ct);
            return Done();
        }).RequireShopAuth();

        addr.MapPost("/edit", async (SaveUserAddressRequest request, IMemberService service, CancellationToken ct) =>
            Ok(await service.SaveAddressAsync(request, ct)))
            .RequireShopAuth();

        addr.MapPost("/del", async (IdRequest request, IMemberService service, CancellationToken ct) =>
        {
            await service.DeleteAddressAsync(request.Id, ct);
            return Done();
        }).RequireShopAuth();

        return app;
    }
}
