using Aether.Common.Exceptions;
using Aether.Security.Models;
using Aether.Security.Services;
using Aether.System.DTOs;
using Aether.System.Repositories;
using Aether.System.Services;

namespace Aether.IntegrationTests;

public class RoleTests
{
    private sealed class MockRoleRepository : IRoleRepository
    {
        public readonly List<CatalogDto> Store = [];

        public Task<List<CatalogDto>> RolesAsync(Guid tenantId, CancellationToken ct) => Task.FromResult(Store);

        public Task<CatalogDto> SaveRoleAsync(Guid tenantId, Guid? id, CatalogRequest request, CancellationToken ct)
        {
            if (request.Code.Equals("ADMIN", StringComparison.OrdinalIgnoreCase))
                throw new AppException(409, "ADMIN is reserved.");

            var role = new CatalogDto(id ?? Guid.NewGuid(), request.Name, request.Code, 0, request.Status, request.Version);
            Store.Add(role);
            return Task.FromResult(role);
        }

        public Task DeleteRoleAsync(Guid tenantId, Guid id, CancellationToken ct)
        {
            Store.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task RoleService_SaveRole_PreventsAdminCode()
    {
        var repo = new MockRoleRepository();
        var current = new CurrentUser();
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, ["ADMIN"], ["*"], true, false, []));
        var service = new RoleService(repo, current);

        var request = new CatalogRequest("SuperAdmin", "ADMIN");
        var ex = await Assert.ThrowsAsync<AppException>(() => service.SaveRoleAsync(null, request, CancellationToken.None));
        Assert.Equal(409, ex.Status);
    }

    [Fact]
    public async Task RoleService_SaveRole_AcceptsCustomRole()
    {
        var repo = new MockRoleRepository();
        var current = new CurrentUser();
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, ["ADMIN"], ["*"], true, false, []));
        var service = new RoleService(repo, current);

        var request = new CatalogRequest("Auditor", "AUDITOR");
        var result = await service.SaveRoleAsync(null, request, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("AUDITOR", result.Code);
    }
}
