using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Security.Models;
using Aether.Security.Services;
using Aether.System.DTOs;
using Aether.System.Repositories;
using Aether.System.Services;

namespace Aether.IntegrationTests;

public class DepartmentTests
{
    private sealed class MockDepartmentRepository : IDepartmentRepository
    {
        public readonly List<DepartmentDto> Store = [];

        public Task<List<DepartmentDto>> DepartmentsAsync(AuthorizationSnapshot actor, CancellationToken ct)
            => Task.FromResult(Store);

        public Task<DepartmentDto> SaveDepartmentAsync(AuthorizationSnapshot actor, Guid? id, DepartmentRequest request, CancellationToken ct)
        {
            var dept = new DepartmentDto(id ?? Guid.NewGuid(), request.Name, request.OrganizationId, request.ParentId, "/" + (id ?? Guid.NewGuid()) + "/", request.LeaderId, request.Sort, request.Status, request.Version, []);
            Store.Add(dept);
            return Task.FromResult(dept);
        }

        public Task DeleteDepartmentAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
        {
            Store.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task DepartmentService_SaveDepartment_RequiresOrganization()
    {
        var repo = new MockDepartmentRepository();
        var current = new CurrentUser();
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, ["ADMIN"], ["*"], true, false, []));
        var service = new DepartmentService(repo, current);

        var request = new DepartmentRequest("Engineering", Guid.Empty);
        var ex = await Assert.ThrowsAsync<AppException>(() => service.SaveDepartmentAsync(null, request, CancellationToken.None));
        Assert.Equal(400, ex.Status);
    }

    [Fact]
    public async Task DepartmentService_DepartmentsAsync_BuildsTree()
    {
        var repo = new MockDepartmentRepository();
        var orgId = Guid.NewGuid();
        var rootId = Guid.NewGuid();
        var childId = Guid.NewGuid();

        repo.Store.Add(new DepartmentDto(rootId, "Root Dept", orgId, null, "/" + rootId + "/", null, 0, true, 1, []));
        repo.Store.Add(new DepartmentDto(childId, "Child Dept", orgId, rootId, "/" + rootId + "/" + childId + "/", null, 0, true, 1, []));

        var current = new CurrentUser();
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), Guid.NewGuid(), rootId, true, ["ADMIN"], ["*"], true, false, []));
        var service = new DepartmentService(repo, current);

        var tree = await service.DepartmentsAsync(CancellationToken.None);

        Assert.Single(tree);
        Assert.Equal("Root Dept", tree[0].Name);
        Assert.Single(tree[0].Children);
        Assert.Equal("Child Dept", tree[0].Children[0].Name);
    }
}
