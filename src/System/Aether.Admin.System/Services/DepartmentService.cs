using Aether.Common.Exceptions;
using Aether.Common.Tree;
using Aether.Common.Validation;
using Aether.Security.Interfaces;
using Aether.System.DTOs;
using Aether.System.Repositories;

namespace Aether.System.Services;

public interface IDepartmentService
{
    Task<List<DepartmentDto>> DepartmentsAsync(CancellationToken ct);
    Task<DepartmentDto> SaveDepartmentAsync(Guid? id, DepartmentRequest request, CancellationToken ct);
    Task DeleteDepartmentAsync(Guid id, CancellationToken ct);
}

public sealed class DepartmentService(IDepartmentRepository repository, ICurrentUser current) : IDepartmentService
{
    public async Task<List<DepartmentDto>> DepartmentsAsync(CancellationToken ct)
    {
        var list = await repository.DepartmentsAsync(current.Snapshot, ct);
        return TreeHelper.BuildTree(
            list,
            d => d.Id,
            d => d.ParentId,
            (parent, child) => parent.Children.Add(child)
        );
    }

    public Task<DepartmentDto> SaveDepartmentAsync(Guid? id, DepartmentRequest r, CancellationToken ct)
    {
        Validation.Text(r.Name, 100, "name");
        if (r.OrganizationId == Guid.Empty) throw new AppException(400, "Organization is required.");
        return repository.SaveDepartmentAsync(current.Snapshot, id, r, ct);
    }

    public Task DeleteDepartmentAsync(Guid id, CancellationToken ct) => repository.DeleteDepartmentAsync(current.Snapshot, id, ct);
}

public interface IOrganizationService
{
    Task<List<CatalogDto>> OrganizationsAsync(CancellationToken ct);
    Task<CatalogDto> SaveOrganizationAsync(Guid? id, CatalogRequest request, CancellationToken ct);
    Task DeleteOrganizationAsync(Guid id, CancellationToken ct);
}

public sealed class OrganizationService(IOrganizationRepository repository, ICurrentUser current) : IOrganizationService
{
    public Task<List<CatalogDto>> OrganizationsAsync(CancellationToken ct) => repository.OrganizationsAsync(current.Snapshot.TenantId, ct);

    public Task<CatalogDto> SaveOrganizationAsync(Guid? id, CatalogRequest r, CancellationToken ct)
    {
        Validation.Text(r.Name, 100, "name");
        Validation.Text(r.Code, 64, "code");
        return repository.SaveOrganizationAsync(current.Snapshot.TenantId, id, r, ct);
    }

    public Task DeleteOrganizationAsync(Guid id, CancellationToken ct) => repository.DeleteOrganizationAsync(current.Snapshot.TenantId, id, ct);
}
