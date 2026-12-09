using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Framework.Caching;
using Aether.Security.Interfaces;
using Aether.System.DTOs;
using Aether.System.Repositories;

namespace Aether.System.Services;

public interface IUserService
{
    Task<Page<UserDto>> UsersAsync(int page, int size, string? search, CancellationToken ct);
    Task<UserDto> SaveUserAsync(Guid? id, UserRequest request, CancellationToken ct);
    Task DeleteUserAsync(Guid id, CancellationToken ct);
}

public sealed class UserService(IUserRepository repository, ICurrentUser current, IPasswordService passwords, IAuthorizationCache cache) : IUserService
{
    public Task<Page<UserDto>> UsersAsync(int page, int size, string? search, CancellationToken ct)
    {
        Validation.Paging(page, size);
        if (search?.Length > 64) throw new AppException(400, "Search is too long.");
        return repository.UsersAsync(current.Snapshot, page, size, search, ct);
    }

    public async Task<UserDto> SaveUserAsync(Guid? id, UserRequest r, CancellationToken ct)
    {
        Validation.Text(r.Username, 64, "username");
        Validation.Text(r.Nickname, 100, "nickname");
        Validation.Ids(r.RoleIds);
        Validation.Ids(r.PostIds);
        if (r.Email?.Length > 254 || r.Mobile?.Length > 32) throw new AppException(400, "Contact field is too long.");
        if (r.DeptId == Guid.Empty) throw new AppException(400, "Department is required.");
        string? hash = null;
        if (id is null || r.Password is not null)
        {
            if (r.Password is null || r.Password.Length < 12 || r.Password.Length > 256)
                throw new AppException(400, "Password length must be 12-256.");
            hash = passwords.Hash(r.Password);
        }
        var result = await repository.SaveUserAsync(current.Snapshot, id, r, hash, ct);
        if (id is not null)
        {
            await cache.InvalidateIdentityAsync(current.Snapshot.TenantId, id.Value, ct);
        }
        return result;
    }

    public async Task DeleteUserAsync(Guid id, CancellationToken ct)
    {
        await repository.DeleteUserAsync(current.Snapshot, id, ct);
        await cache.InvalidateIdentityAsync(current.Snapshot.TenantId, id, ct);
    }
}
