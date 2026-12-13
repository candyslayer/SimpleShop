using Aether.Common.Exceptions;
using Aether.Common.Tree;
using Aether.Common.Validation;
using Aether.Framework.Permissions;
using Aether.Security.Interfaces;
using Aether.System.DTOs;
using Aether.System.Permissions;
using Aether.System.Repositories;

namespace Aether.System.Services;

public interface IPostService
{
    Task<List<CatalogDto>> PostsAsync(CancellationToken ct);
    Task<CatalogDto> SavePostAsync(Guid? id, CatalogRequest request, CancellationToken ct);
    Task DeletePostAsync(Guid id, CancellationToken ct);
}

public sealed class PostService(IPostRepository repository, ICurrentUser current) : IPostService
{
    public Task<List<CatalogDto>> PostsAsync(CancellationToken ct) => repository.PostsAsync(current.Snapshot.TenantId, ct);

    public Task<CatalogDto> SavePostAsync(Guid? id, CatalogRequest r, CancellationToken ct)
    {
        Validation.Text(r.Name, 100, "name");
        Validation.Text(r.Code, 64, "code");
        return repository.SavePostAsync(current.Snapshot.TenantId, id, r, ct);
    }

    public Task DeletePostAsync(Guid id, CancellationToken ct) => repository.DeletePostAsync(current.Snapshot.TenantId, id, ct);
}

public interface IRoleService
{
    Task<List<CatalogDto>> RolesAsync(CancellationToken ct);
    Task<CatalogDto> SaveRoleAsync(Guid? id, CatalogRequest request, CancellationToken ct);
    Task DeleteRoleAsync(Guid id, CancellationToken ct);
}

public sealed class RoleService(IRoleRepository repository, ICurrentUser current) : IRoleService
{
    public Task<List<CatalogDto>> RolesAsync(CancellationToken ct) => repository.RolesAsync(current.Snapshot.TenantId, ct);

    public Task<CatalogDto> SaveRoleAsync(Guid? id, CatalogRequest r, CancellationToken ct)
    {
        Validation.Text(r.Name, 100, "name");
        Validation.Text(r.Code, 64, "code");
        return repository.SaveRoleAsync(current.Snapshot.TenantId, id, r, ct);
    }

    public Task DeleteRoleAsync(Guid id, CancellationToken ct) => repository.DeleteRoleAsync(current.Snapshot.TenantId, id, ct);
}

public interface IMenuService
{
    Task<List<MenuDto>> MenusAsync(bool assignedOnly, CancellationToken ct);
    Task<MenuDto> SaveMenuAsync(Guid? id, MenuRequest request, CancellationToken ct);
    Task DeleteMenuAsync(Guid id, CancellationToken ct);
}

public sealed class MenuService(IMenuRepository repository, ICurrentUser current, IPermissionRegistry permissionRegistry) : IMenuService
{
    public async Task<List<MenuDto>> MenusAsync(bool assignedOnly, CancellationToken ct)
    {
        var list = await repository.MenusAsync(current.Snapshot, assignedOnly, ct);
        return TreeHelper.BuildTree(
            list,
            m => m.Id,
            m => m.ParentId,
            (parent, child) => parent.Children.Add(child)
        );
    }

    public Task<MenuDto> SaveMenuAsync(Guid? id, MenuRequest r, CancellationToken ct)
    {
        Validation.Text(r.Name, 100, "name");
        if (!Enum.IsDefined(r.Type) || r.Path?.Length > 256 || r.Component?.Length > 256)
            throw new AppException(400, "Invalid menu.");
        if (r.PermissionCode is { Length: > 0 } && !permissionRegistry.GetAllPermissions().Contains(r.PermissionCode))
            throw new AppException(400, "Unknown permission code.");
        return repository.SaveMenuAsync(current.Snapshot.TenantId, id, r, ct);
    }

    public Task DeleteMenuAsync(Guid id, CancellationToken ct) => repository.DeleteMenuAsync(current.Snapshot.TenantId, id, ct);
}
