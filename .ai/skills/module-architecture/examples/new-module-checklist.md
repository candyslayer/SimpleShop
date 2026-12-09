# New Business Module Checklist

For a module named `Catalog` (`src/Modules/Aether.Admin.Catalog/`):

- [ ] `src/Modules/Aether.Admin.Catalog/Aether.Admin.Catalog.csproj`
- [ ] `src/Modules/Aether.Admin.Catalog/Entities/ProductCategory.cs`
- [ ] `src/Modules/Aether.Admin.Catalog/Dtos/CatalogDtos.cs`
- [ ] `src/Modules/Aether.Admin.Catalog/Configurations/CatalogConfiguration.cs`
- [ ] `src/Modules/Aether.Admin.Catalog/Permissions/CatalogPermissions.cs`
- [ ] `src/Modules/Aether.Admin.Catalog/Repositories/CategoryRepository.cs`
- [ ] `src/Modules/Aether.Admin.Catalog/Services/CategoryService.cs`
- [ ] `src/Modules/Aether.Admin.Catalog/Endpoints/CategoryEndpoints.cs`
- [ ] `src/Modules/Aether.Admin.Catalog/DependencyInjection.cs`
- [ ] `Aether.Admin.slnx` updated (`dotnet sln Aether.Admin.slnx add ...`)
- [ ] `src/Host/Aether.Admin.Api/Aether.Admin.Api.csproj` references `Aether.Admin.Catalog.csproj`
- [ ] `src/Host/Aether.Admin.Api/Program.cs` calls `AddCatalogModule()` and `MapCatalogModule()`
- [ ] `src/Host/Aether.Admin.Api/AppDbContextFactory.cs` includes `new CatalogEntityConfigurationContributor()`
- [ ] `src/Host/Aether.Admin.Api/ApiJsonContext.cs` includes `[JsonSerializable]` for all DTOs and `ApiResponse<T>` wrappers
- [ ] `dotnet ef migrations add ...`, `dotnet ef dbcontext optimize --nativeaot`, `dotnet ef migrations script --idempotent`
- [ ] `tests/UnitTests` / `tests/IntegrationTests` added
