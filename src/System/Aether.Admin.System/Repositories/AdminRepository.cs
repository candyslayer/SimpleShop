using Aether.Common.DTOs;
using Aether.Framework.Auditing;
using Aether.Security.Models;
using Aether.System.DTOs;

namespace Aether.System.Repositories;

public interface IAdminRepository
{
    Task<Page<UserDto>> UsersAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct);
    Task<UserDto> SaveUserAsync(AuthorizationSnapshot actor, Guid? id, UserRequest request, string? hash, CancellationToken ct);
    Task DeleteUserAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct);
    Task<List<DepartmentDto>> DepartmentsAsync(AuthorizationSnapshot actor, CancellationToken ct);
    Task<DepartmentDto> SaveDepartmentAsync(AuthorizationSnapshot actor, Guid? id, DepartmentRequest request, CancellationToken ct);
    Task DeleteDepartmentAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct);
    Task<List<CatalogDto>> CatalogAsync(Guid tenant, string kind, CancellationToken ct);
    Task<CatalogDto> SaveCatalogAsync(Guid tenant, string kind, Guid? id, CatalogRequest request, CancellationToken ct);
    Task DeleteCatalogAsync(Guid tenant, string kind, Guid id, CancellationToken ct);
    Task<List<MenuDto>> MenusAsync(AuthorizationSnapshot actor, bool assignedOnly, CancellationToken ct);
    Task<MenuDto> SaveMenuAsync(Guid tenant, Guid? id, MenuRequest request, CancellationToken ct);
    Task DeleteMenuAsync(Guid tenant, Guid id, CancellationToken ct);
    Task<GrantDto> GrantsAsync(Guid tenant, Guid role, CancellationToken ct);
    Task SetGrantsAsync(Guid tenant, Guid role, GrantRequest request, CancellationToken ct);
    Task<Page<AuditDto>> AuditsAsync(
        Guid tenant,
        int page,
        int size,
        string? method = null,
        string? endpoint = null,
        int? result = null,
        string? traceId = null,
        string? ip = null,
        DateTimeOffset? startTime = null,
        DateTimeOffset? endTime = null,
        CancellationToken ct = default);
}

public sealed class AdminRepository(
    IUserRepository users,
    IDepartmentRepository departments,
    IOrganizationRepository organizations,
    IPostRepository posts,
    IRoleRepository roles,
    IMenuRepository menus,
    IPermissionRepository permissions,
    ISystemAuditRepository audits) : IAdminRepository, IAuditRepository
{
    public Task<Page<UserDto>> UsersAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct)
        => users.UsersAsync(actor, page, size, search, ct);

    public Task<UserDto> SaveUserAsync(AuthorizationSnapshot actor, Guid? id, UserRequest request, string? hash, CancellationToken ct)
        => users.SaveUserAsync(actor, id, request, hash, ct);

    public Task DeleteUserAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
        => users.DeleteUserAsync(actor, id, ct);

    public Task<List<DepartmentDto>> DepartmentsAsync(AuthorizationSnapshot actor, CancellationToken ct)
        => departments.DepartmentsAsync(actor, ct);

    public Task<DepartmentDto> SaveDepartmentAsync(AuthorizationSnapshot actor, Guid? id, DepartmentRequest request, CancellationToken ct)
        => departments.SaveDepartmentAsync(actor, id, request, ct);

    public Task DeleteDepartmentAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
        => departments.DeleteDepartmentAsync(actor, id, ct);

    public Task<List<CatalogDto>> CatalogAsync(Guid tenant, string kind, CancellationToken ct) => kind switch
    {
        "roles" => roles.RolesAsync(tenant, ct),
        "posts" => posts.PostsAsync(tenant, ct),
        "organizations" => organizations.OrganizationsAsync(tenant, ct),
        _ => throw new ArgumentException("Unknown catalog.")
    };

    public Task<CatalogDto> SaveCatalogAsync(Guid tenant, string kind, Guid? id, CatalogRequest request, CancellationToken ct) => kind switch
    {
        "roles" => roles.SaveRoleAsync(tenant, id, request, ct),
        "posts" => posts.SavePostAsync(tenant, id, request, ct),
        "organizations" => organizations.SaveOrganizationAsync(tenant, id, request, ct),
        _ => throw new ArgumentException("Unknown catalog.")
    };

    public Task DeleteCatalogAsync(Guid tenant, string kind, Guid id, CancellationToken ct) => kind switch
    {
        "roles" => roles.DeleteRoleAsync(tenant, id, ct),
        "posts" => posts.DeletePostAsync(tenant, id, ct),
        "organizations" => organizations.DeleteOrganizationAsync(tenant, id, ct),
        _ => throw new ArgumentException("Unknown catalog.")
    };

    public Task<List<MenuDto>> MenusAsync(AuthorizationSnapshot actor, bool assignedOnly, CancellationToken ct)
        => menus.MenusAsync(actor, assignedOnly, ct);

    public Task<MenuDto> SaveMenuAsync(Guid tenant, Guid? id, MenuRequest request, CancellationToken ct)
        => menus.SaveMenuAsync(tenant, id, request, ct);

    public Task DeleteMenuAsync(Guid tenant, Guid id, CancellationToken ct)
        => menus.DeleteMenuAsync(tenant, id, ct);

    public Task<GrantDto> GrantsAsync(Guid tenant, Guid role, CancellationToken ct)
        => permissions.GrantsAsync(tenant, role, ct);

    public Task SetGrantsAsync(Guid tenant, Guid role, GrantRequest request, CancellationToken ct)
        => permissions.SetGrantsAsync(tenant, role, request, ct);

    public Task<Page<AuditDto>> AuditsAsync(
        Guid tenant,
        int page,
        int size,
        string? method = null,
        string? endpoint = null,
        int? result = null,
        string? traceId = null,
        string? ip = null,
        DateTimeOffset? startTime = null,
        DateTimeOffset? endTime = null,
        CancellationToken ct = default)
        => audits.AuditsAsync(tenant, page, size, method, endpoint, result, traceId, ip, startTime, endTime, ct);

    public Task AppendAsync(AuditEntry entry, CancellationToken ct)
        => audits.AppendAsync(entry, ct);
}
