using Aether.Common.DTOs;
using Aether.Framework.Endpoints;
using Aether.Framework.Permissions;
using Aether.Security.Interfaces;
using Aether.System.DTOs;
using Aether.System.Options;
using Aether.System.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using static Aether.Framework.Endpoints.EndpointHelper;

namespace Aether.System.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/auth").WithTags("Authentication");
        g.MapPost("/login", async (LoginRequest request, AuthService service, CancellationToken ct) => Ok(await service.LoginAsync(request, ct))).RequireRateLimiting("login");
        g.MapGet("/menus", async (IMenuService service, CancellationToken ct) => Ok(await service.MenusAsync(true, ct))).RequireAuthorization();
        g.MapGet("/permissions", (ICurrentUser user) => Ok(user.Snapshot.Permissions)).RequireAuthorization();
        g.MapGet("/profile", async (IProfileService service, CancellationToken ct) => Ok(await service.GetProfileAsync(ct))).RequireAuthorization();
        g.MapPut("/profile", async (UpdateProfileRequest request, IProfileService service, CancellationToken ct) => Ok(await service.UpdateProfileAsync(request, ct))).RequireAuthorization();
        g.MapPut("/profile/password", async (ChangePasswordRequest request, IProfileService service, CancellationToken ct) => { await service.ChangePasswordAsync(request, ct); return Done(); }).RequireAuthorization();
        g.MapPost("/profile/avatar", async (IFormFile file, IProfileService service, CancellationToken ct) => Ok(await service.UploadAvatarAsync(file, ct))).RequireAuthorization().DisableAntiforgery();

        var avatarPath = app.ServiceProvider.GetRequiredService<AvatarStorageOptions>().NormalizedRequestPath;
        app.MapGet($"{avatarPath}/{{fileName}}", (string fileName, IProfileService service) => service.GetAvatarFile(fileName)).WithTags("Files").AllowAnonymous();
        return app;
    }
}

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/users").WithTags("Users").RequireAuthorization();
        g.MapGet("", async (IUserService service, CancellationToken ct, int page = 1, int size = 20, string? search = null) => Ok(await service.UsersAsync(page, size, search, ct))).RequirePermission("system:user:list");
        g.MapPost("", async (UserRequest request, IUserService service, CancellationToken ct) => TypedResults.Created("/api/users", new ApiResponse<UserDto>(0, "Created", await service.SaveUserAsync(null, request, ct)))).RequirePermission("system:user:create");
        g.MapPut("/{id:guid}", async (Guid id, UserRequest request, IUserService service, CancellationToken ct) => Ok(await service.SaveUserAsync(id, request, ct))).RequirePermission("system:user:update");
        g.MapDelete("/{id:guid}", async (Guid id, IUserService service, CancellationToken ct) => { await service.DeleteUserAsync(id, ct); return Done(); }).RequirePermission("system:user:delete");
        return app;
    }
}

public static class DepartmentEndpoints
{
    public static IEndpointRouteBuilder MapDeptEndpoints(this IEndpointRouteBuilder app) => MapDepartmentEndpoints(app);

    public static IEndpointRouteBuilder MapDepartmentEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/api/depts").WithTags("Departments").RequireAuthorization();
        g.MapGet("/tree", async (IDepartmentService service, CancellationToken ct) => Ok(await service.DepartmentsAsync(ct))).RequirePermission("system:dept:list");
        g.MapPost("", async (DepartmentRequest request, IDepartmentService service, CancellationToken ct) => Ok(await service.SaveDepartmentAsync(null, request, ct))).RequirePermission("system:dept:create", true);
        g.MapPut("/{id:guid}", async (Guid id, DepartmentRequest request, IDepartmentService service, CancellationToken ct) => Ok(await service.SaveDepartmentAsync(id, request, ct))).RequirePermission("system:dept:update", true);
        g.MapDelete("/{id:guid}", async (Guid id, IDepartmentService service, CancellationToken ct) => { await service.DeleteDepartmentAsync(id, ct); return Done(); }).RequirePermission("system:dept:delete", true);
        return app;
    }
}
