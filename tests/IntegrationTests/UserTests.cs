using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Framework.Caching;
using Aether.Security.Models;
using Aether.Security.Services;
using Aether.System.DTOs;
using Aether.System.Repositories;
using Aether.System.Services;

namespace Aether.IntegrationTests;

public class UserTests
{
    private sealed class MockUserRepository : IUserRepository
    {
        public readonly List<UserDto> Store = [];

        public Task<Page<UserDto>> UsersAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct)
            => Task.FromResult(new Page<UserDto>(Store, Store.Count, page, size));

        public Task<UserDto> SaveUserAsync(AuthorizationSnapshot actor, Guid? id, UserRequest request, string? hash, CancellationToken ct)
        {
            var user = new UserDto(id ?? Guid.NewGuid(), request.Username, request.Nickname, request.DeptId, request.Email, request.Mobile, request.Status, request.Version, request.RoleIds, request.PostIds);
            Store.Add(user);
            return Task.FromResult(user);
        }

        public Task DeleteUserAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
        {
            Store.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }

        public Task<bool> HasUsersInDepartmentAsync(Guid tenantId, Guid deptId, CancellationToken ct)
            => Task.FromResult(Store.Any(x => x.DeptId == deptId));
    }

    [Fact]
    public async Task UserService_SaveUser_RequiresPasswordForNewUser()
    {
        var repo = new MockUserRepository();
        var current = new CurrentUser();
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, ["ADMIN"], ["*"], true, false, []));
        var passwords = new PasswordService();
        var cache = new RedisAuthorizationCache(null);
        var service = new UserService(repo, current, passwords, cache);

        var request = new UserRequest("testuser", null, "Nickname", Guid.NewGuid(), [], []);
        var ex = await Assert.ThrowsAsync<AppException>(() => service.SaveUserAsync(null, request, CancellationToken.None));
        Assert.Equal(400, ex.Status);
    }

    [Fact]
    public async Task UserService_SaveUser_SuccessWithValidPassword()
    {
        var repo = new MockUserRepository();
        var current = new CurrentUser();
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), true, ["ADMIN"], ["*"], true, false, []));
        var passwords = new PasswordService();
        var cache = new RedisAuthorizationCache(null);
        var service = new UserService(repo, current, passwords, cache);

        var request = new UserRequest("testuser", "ValidPassword2026!", "Nickname", Guid.NewGuid(), [], []);
        var result = await service.SaveUserAsync(null, request, CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal("testuser", result.Username);
        Assert.Single(repo.Store);
    }
}
