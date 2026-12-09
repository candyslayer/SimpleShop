using System.Security.Claims;
using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Framework.Caching;
using Aether.Security.Interfaces;
using Aether.Security.Models;
using Aether.System.DTOs;
using Aether.System.Repositories;

namespace Aether.System.Services;

public sealed class PermissionService(IIdentityRepository identities, IAuthorizationCache cache)
{
    public async Task<AuthorizationSnapshot> ResolveAsync(IdentityState state, CancellationToken ct)
    {
        var snapshot = await cache.GetAsync(state, ct);
        if (snapshot is not null) return snapshot;
        snapshot = await identities.GetAuthorizationAsync(state, ct);
        await cache.SetAsync(state, snapshot, ct);
        return snapshot;
    }
}

public sealed class AuthService(IIdentityRepository identities, PermissionService permissions, IPasswordService passwords, ITokenService tokens)
{
    private static readonly string DummyHash = "pbkdf2-sha256$600000$AAAAAAAAAAAAAAAAAAAAAA==$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=";

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        Validation.Text(request.TenantCode, 64, "tenantCode");
        Validation.Text(request.Username, 64, "username");
        Validation.Text(request.Password, 256, "password");
        var identity = await identities.FindLoginAsync(request.TenantCode, request.Username, ct);
        var valid = passwords.Verify(request.Password, identity?.PasswordHash ?? DummyHash);
        if (identity is null || !valid) throw new AppException(401, "Invalid tenant or credentials.");
        var snapshot = await permissions.ResolveAsync(identity.State, ct);
        var token = tokens.Create(identity.State, snapshot);
        return new(token.Token, token.ExpiresAt, snapshot.UserId, snapshot.TenantId, snapshot.DeptId, snapshot.Roles, snapshot.Permissions);
    }
}

public sealed class UserSessionValidator(IIdentityRepository identities, PermissionService permissions, IAuthorizationCache cache) : IUserSessionValidator
{
    public async Task<bool> ValidateAndResolveAsync(ClaimsPrincipal principal, ICurrentUser currentUser, CancellationToken ct)
    {
        if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var user) ||
            !Guid.TryParse(principal.FindFirst("tenantId")?.Value, out var tenant) ||
            !Guid.TryParse(principal.FindFirst("stamp")?.Value, out var stamp))
        {
            return false;
        }

        var identity = await cache.GetIdentityAsync(tenant, user, ct);
        if (identity is null)
        {
            identity = await identities.FindActiveAsync(tenant, user, ct);
            if (identity is null)
            {
                return false;
            }
            await cache.SetIdentityAsync(identity, ct);
        }

        if (identity.SecurityStamp != stamp)
        {
            return false;
        }

        var snapshot = await permissions.ResolveAsync(identity, ct);
        currentUser.Set(snapshot);
        return true;
    }
}

public sealed class AdminService(
    IUserService users,
    IDepartmentService departments,
    IOrganizationService organizations,
    IPostService posts,
    IRoleService roles,
    IMenuService menus,
    IRolePermissionService grants,
    IAuditService audits)
{
    public Task<Page<UserDto>> UsersAsync(int page, int size, string? search, CancellationToken ct)
        => users.UsersAsync(page, size, search, ct);

    public Task<UserDto> SaveUserAsync(Guid? id, UserRequest r, CancellationToken ct)
        => users.SaveUserAsync(id, r, ct);

    public Task DeleteUserAsync(Guid id, CancellationToken ct)
        => users.DeleteUserAsync(id, ct);

    public Task<List<DepartmentDto>> DepartmentsAsync(CancellationToken ct)
        => departments.DepartmentsAsync(ct);

    public Task<DepartmentDto> SaveDepartmentAsync(Guid? id, DepartmentRequest r, CancellationToken ct)
        => departments.SaveDepartmentAsync(id, r, ct);

    public Task DeleteDepartmentAsync(Guid id, CancellationToken ct)
        => departments.DeleteDepartmentAsync(id, ct);

    public Task<List<CatalogDto>> CatalogAsync(string kind, CancellationToken ct) => kind switch
    {
        "roles" => roles.RolesAsync(ct),
        "posts" => posts.PostsAsync(ct),
        "organizations" => organizations.OrganizationsAsync(ct),
        _ => throw new AppException(400, "Unknown catalog.")
    };

    public Task<CatalogDto> SaveCatalogAsync(string kind, Guid? id, CatalogRequest r, CancellationToken ct) => kind switch
    {
        "roles" => roles.SaveRoleAsync(id, r, ct),
        "posts" => posts.SavePostAsync(id, r, ct),
        "organizations" => organizations.SaveOrganizationAsync(id, r, ct),
        _ => throw new AppException(400, "Unknown catalog.")
    };

    public Task DeleteCatalogAsync(string kind, Guid id, CancellationToken ct) => kind switch
    {
        "roles" => roles.DeleteRoleAsync(id, ct),
        "posts" => posts.DeletePostAsync(id, ct),
        "organizations" => organizations.DeleteOrganizationAsync(id, ct),
        _ => throw new AppException(400, "Unknown catalog.")
    };

    public Task<List<MenuDto>> MenusAsync(bool assignedOnly, CancellationToken ct)
        => menus.MenusAsync(assignedOnly, ct);

    public Task<MenuDto> SaveMenuAsync(Guid? id, MenuRequest r, CancellationToken ct)
        => menus.SaveMenuAsync(id, r, ct);

    public Task DeleteMenuAsync(Guid id, CancellationToken ct)
        => menus.DeleteMenuAsync(id, ct);

    public Task<GrantDto> GrantsAsync(Guid role, CancellationToken ct)
        => grants.GrantsAsync(role, ct);

    public Task SetGrantsAsync(Guid role, GrantRequest r, CancellationToken ct)
        => grants.SetGrantsAsync(role, r, ct);

    public Task<Page<AuditDto>> AuditsAsync(int page, int size, CancellationToken ct)
        => audits.AuditsAsync(page, size, ct: ct);
}
