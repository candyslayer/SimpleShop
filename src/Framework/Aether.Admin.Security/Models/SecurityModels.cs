namespace Aether.Security.Models;

public sealed record IdentityState(Guid UserId, Guid TenantId, Guid DeptId, Guid SecurityStamp, long PermissionVersion);

public sealed record AuthorizationSnapshot(Guid UserId, Guid TenantId, Guid DeptId, bool IsAdministrator, string[] Roles, string[] Permissions, bool All, bool Self, Guid[] DepartmentIds);

public sealed record LoginIdentity(IdentityState State, string PasswordHash);

public sealed record TokenResult(string Token, DateTimeOffset ExpiresAt);

public sealed record JwtSettings(string Issuer, string Audience, string Key, int LifetimeMinutes = 15);
