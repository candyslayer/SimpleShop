using System.Text.Json.Serialization;
using Aether.Common.DTOs;
using Aether.Modules.Inventory.Dtos;
using Aether.System.DTOs;

namespace Aether.Host;

[JsonSerializable(typeof(LoginRequest))]
[JsonSerializable(typeof(UserRequest))]
[JsonSerializable(typeof(DepartmentRequest))]
[JsonSerializable(typeof(CatalogRequest))]
[JsonSerializable(typeof(MenuRequest))]
[JsonSerializable(typeof(GrantRequest))]
[JsonSerializable(typeof(ApiResponse<LoginResponse>))]
[JsonSerializable(typeof(ApiResponse<Page<UserDto>>))]
[JsonSerializable(typeof(ApiResponse<UserDto>))]
[JsonSerializable(typeof(ApiResponse<List<DepartmentDto>>))]
[JsonSerializable(typeof(ApiResponse<DepartmentDto>))]
[JsonSerializable(typeof(ApiResponse<List<CatalogDto>>))]
[JsonSerializable(typeof(ApiResponse<CatalogDto>))]
[JsonSerializable(typeof(ApiResponse<List<MenuDto>>))]
[JsonSerializable(typeof(ApiResponse<MenuDto>))]
[JsonSerializable(typeof(ApiResponse<GrantDto>))]
[JsonSerializable(typeof(ApiResponse<Page<AuditDto>>))]
[JsonSerializable(typeof(ApiResponse<string[]>))]
[JsonSerializable(typeof(ApiResponse<string>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(CreateInventoryItemRequest))]
[JsonSerializable(typeof(UpdateInventoryItemRequest))]
[JsonSerializable(typeof(ApiResponse<InventoryItemDto>))]
[JsonSerializable(typeof(ApiResponse<Page<InventoryItemDto>>))]
[JsonSerializable(typeof(HealthDto))]
[JsonSerializable(typeof(ApiResponse<TenantDto>))]
[JsonSerializable(typeof(ProvisionTenantRequest))]
[JsonSerializable(typeof(ApiResponse<ProvisionTenantResponse>))]
[JsonSerializable(typeof(UpdateProfileRequest))]
[JsonSerializable(typeof(ChangePasswordRequest))]
[JsonSerializable(typeof(ApiResponse<ProfileDto>))]
[JsonSerializable(typeof(ApiResponse<AvatarUploadResponse>))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
internal partial class ApiJsonContext : JsonSerializerContext;
