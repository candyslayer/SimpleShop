using Aether.Common.Exceptions;
using Aether.Security.Interfaces;
using Aether.Security.Models;

namespace Aether.Security.Services;

public sealed class CurrentUser : ICurrentUser
{
    private AuthorizationSnapshot? _snapshot;
    public AuthorizationSnapshot Snapshot => _snapshot ?? throw new AppException(401, "Authentication required.");
    public void Set(AuthorizationSnapshot snapshot) => _snapshot = snapshot;
}
