using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Modules.__Module__.Dtos;
using Aether.Modules.__Module__.Repositories;
using Aether.Security.Interfaces;

namespace Aether.Modules.__Module__.Services;

public interface I__Entity__Service
{
    Task<Page<__Entity__Dto>> GetPageAsync(int page, int size, string? search, CancellationToken ct);
    Task<__Entity__Dto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<__Entity__Dto> CreateAsync(Create__Entity__Request request, CancellationToken ct);
    Task<__Entity__Dto> UpdateAsync(Guid id, Update__Entity__Request request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public sealed class __Entity__Service(I__Entity__Repository repository, ICurrentUser current) : I__Entity__Service
{
    public Task<Page<__Entity__Dto>> GetPageAsync(int page, int size, string? search, CancellationToken ct)
    {
        Validation.Paging(page, size);
        if (search?.Length > 64) throw new AppException(400, "Search term too long.");
        return repository.GetPageAsync(current.Snapshot, page, size, search, ct);
    }

    public Task<__Entity__Dto?> GetByIdAsync(Guid id, CancellationToken ct)
        => repository.GetByIdAsync(current.Snapshot, id, ct);

    public Task<__Entity__Dto> CreateAsync(Create__Entity__Request r, CancellationToken ct)
    {
        Validation.Text(r.Code, 64, "code");
        Validation.Text(r.Name, 100, "name");
        if (r.DeptId == Guid.Empty) throw new AppException(400, "Department is required.");
        return repository.CreateAsync(current.Snapshot, r, ct);
    }

    public Task<__Entity__Dto> UpdateAsync(Guid id, Update__Entity__Request r, CancellationToken ct)
    {
        Validation.Text(r.Name, 100, "name");
        if (r.DeptId == Guid.Empty) throw new AppException(400, "Department is required.");
        return repository.UpdateAsync(current.Snapshot, id, r, ct);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct)
        => repository.DeleteAsync(current.Snapshot, id, ct);
}
