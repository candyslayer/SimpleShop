using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Modules.__Module__.Dtos;
using Aether.Modules.__Module__.Entities;
using Aether.Modules.__Module__.Repositories;
using Aether.Modules.__Module__.Services;
using Aether.Security.Models;
using Aether.Security.Services;

namespace Aether.IntegrationTests;

public class __Entity__Tests
{
    private sealed class Mock__Entity__Repository : I__Entity__Repository
    {
        public readonly List<__Entity__> Items = [];

        public Task<Page<__Entity__Dto>> GetPageAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct)
        {
            var query = Items.Where(i => i.TenantId == actor.TenantId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(i => i.Code.Contains(search, StringComparison.OrdinalIgnoreCase) || i.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
            }
            var list = query.Select(i => new __Entity__Dto(i.Id, i.Code, i.Name, i.DeptId, i.CreatedBy, i.Status, i.Version)).ToList();
            return Task.FromResult(new Page<__Entity__Dto>(list, list.Count, page, size));
        }

        public Task<__Entity__Dto?> GetByIdAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
        {
            var item = Items.FirstOrDefault(i => i.TenantId == actor.TenantId && i.Id == id);
            return Task.FromResult(item is null ? null : new __Entity__Dto(item.Id, item.Code, item.Name, item.DeptId, item.CreatedBy, item.Status, item.Version));
        }

        public Task<__Entity__Dto> CreateAsync(AuthorizationSnapshot actor, Create__Entity__Request request, CancellationToken ct)
        {
            var item = new __Entity__
            {
                Id = Guid.NewGuid(),
                TenantId = actor.TenantId,
                Code = request.Code,
                Name = request.Name,
                DeptId = request.DeptId,
                CreatedBy = actor.UserId,
                Status = true,
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            Items.Add(item);
            return Task.FromResult(new __Entity__Dto(item.Id, item.Code, item.Name, item.DeptId, item.CreatedBy, item.Status, 1));
        }

        public Task<__Entity__Dto> UpdateAsync(AuthorizationSnapshot actor, Guid id, Update__Entity__Request request, CancellationToken ct)
        {
            var item = Items.FirstOrDefault(i => i.TenantId == actor.TenantId && i.Id == id && i.Version == request.Version);
            if (item is null) throw new AppException(409, "Conflict or not found.");
            item.Name = request.Name;
            item.DeptId = request.DeptId;
            item.Status = request.Status;
            item.Version++;
            return Task.FromResult(new __Entity__Dto(item.Id, item.Code, item.Name, item.DeptId, item.CreatedBy, item.Status, item.Version));
        }

        public Task DeleteAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
        {
            var item = Items.FirstOrDefault(i => i.TenantId == actor.TenantId && i.Id == id);
            if (item is null) throw new AppException(404, "Not found.");
            Items.Remove(item);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task CreateAndIsolateByTenant_WorksCorrectly()
    {
        var repo = new Mock__Entity__Repository();
        var current = new CurrentUser();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();
        var deptId = Guid.NewGuid();

        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), tenant1, deptId, true, ["ADMIN"], ["*"], true, false, []));
        var service = new __Entity__Service(repo, current);

        var created = await service.CreateAsync(new Create__Entity__Request("CAT-01", "Electronics", deptId), CancellationToken.None);
        Assert.Equal("CAT-01", created.Code);

        // Switch to another tenant -> must not see tenant1's item
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), tenant2, deptId, true, ["ADMIN"], ["*"], true, false, []));
        var page = await service.GetPageAsync(1, 10, null, CancellationToken.None);
        Assert.Equal(0, page.Total);
    }
}
