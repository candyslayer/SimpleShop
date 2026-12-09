# Test Conventions & Commands

## 1. Running Tests

```powershell
# Unit tests
dotnet test tests/UnitTests/UnitTests.csproj

# Integration tests
dotnet test tests/IntegrationTests/IntegrationTests.csproj

# Live HTTP + Native AOT integration script (requires running API + PostgreSQL)
./tests/integration.ps1 -BaseUrl http://127.0.0.1:5080 -OtherTenantCode isolation-test
```

## 2. Standard Service Test Setup (`InventoryIntegrationTests.cs`)

```csharp
var repo = new MockInventoryRepository();
var current = new CurrentUser();
var tenantId = Guid.NewGuid();
var deptId = Guid.NewGuid();
current.Set(new AuthorizationSnapshot(Guid.NewGuid(), tenantId, deptId, true, ["ADMIN"], ["*"], true, false, []));
var service = new InventoryService(repo, current);
```
