using System.Security.Claims;
using Aether.Security.Models;

namespace Aether.Security.Interfaces;

public interface ICurrentUser
{
    AuthorizationSnapshot Snapshot { get; }
    void Set(AuthorizationSnapshot snapshot);
}

public interface IPasswordService
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface ITokenService
{
    TokenResult Create(IdentityState state, AuthorizationSnapshot snapshot);
}

public interface IUserSessionValidator
{
    Task<bool> ValidateAndResolveAsync(ClaimsPrincipal principal, ICurrentUser currentUser, CancellationToken ct);
}
