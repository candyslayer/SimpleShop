# Security Architecture Reference

## 1. Request Authentication & Session Validation Flow

1. Client sends `Authorization: Bearer <jwt>`.
2. `JwtBearerEvents.OnTokenValidated` resolves `IUserSessionValidator` (`UserSessionValidator`).
3. `UserSessionValidator` checks `RedisAuthorizationCache` (`IdentityState` 30s TTL) or queries `IIdentityRepository.FindActiveAsync(tenantId, userId)` (verifying `Tenant.Status`, `Tenant.ExpireTime`, `User.Status`, `Department.Status`, `Organization.Status`, and `SecurityStamp`).
4. `AuthorizationSnapshot` is loaded from `RedisAuthorizationCache` (`aether:permission:{tenant}:{permVer}:{user}:{stamp}`, 5m TTL) or `IIdentityRepository.GetAuthorizationAsync` (under `RepeatableRead` transaction).
5. `ICurrentUser.Set(snapshot)` populates the scoped `CurrentUser` for Services and `PermissionFilter`.

## 2. Permission Contributor Pattern (`InventoryPermissions.cs`)

```csharp
public static class InventoryPermissions
{
    public const string Query = "inventory:query";
    public const string Create = "inventory:create";
    public const string Update = "inventory:update";
    public const string Delete = "inventory:delete";

    public static readonly string[] All = [Query, Create, Update, Delete];
}

public sealed class InventoryPermissionContributor : IPermissionDefinitionContributor
{
    public IEnumerable<string> GetPermissions() => InventoryPermissions.All;
}
```
