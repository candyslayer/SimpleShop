using Aether.System.Enums;

namespace Aether.System.DTOs;

public sealed record LoginRequest(string TenantCode, string Username, string Password);
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, Guid UserId, Guid TenantId, Guid DeptId, string[] Roles, string[] Permissions);
public sealed record UserRequest(string Username, string? Password, string Nickname, Guid DeptId, Guid[] RoleIds, Guid[] PostIds, string? Email = null, string? Mobile = null, bool Status = true, long Version = 1);
public sealed record UserDto(Guid Id, string Username, string Nickname, Guid DeptId, string? Email, string? Mobile, bool Status, long Version, Guid[] RoleIds, Guid[] PostIds);
public sealed record DepartmentRequest(string Name, Guid OrganizationId, Guid? ParentId = null, Guid? LeaderId = null, int Sort = 0, bool Status = true, long Version = 1);
public sealed record DepartmentDto(Guid Id, string Name, Guid OrganizationId, Guid? ParentId, string TreePath, Guid? LeaderId, int Sort, bool Status, long Version, List<DepartmentDto> Children);
public sealed record CatalogRequest(string Name, string Code, int Sort = 0, bool Status = true, long Version = 1);
public sealed record CatalogDto(Guid Id, string Name, string Code, int Sort, bool Status, long Version);
public sealed record MenuRequest(string Name, MenuType Type, Guid? ParentId = null, string? Path = null, string? Component = null, string? PermissionCode = null, int Sort = 0, bool Visible = true, bool Status = true, long Version = 1, string? Icon = null);
public sealed record MenuDto(Guid Id, string Name, MenuType Type, Guid? ParentId, string? Path, string? Component, string? PermissionCode, int Sort, bool Visible, bool Status, long Version, List<MenuDto> Children, string? Icon = null);
public sealed record GrantRequest(Guid[] MenuIds, DataScopeType ScopeType, Guid[] DepartmentIds);
public sealed record GrantDto(Guid[] MenuIds, DataScopeType ScopeType, Guid[] DepartmentIds);
public sealed record AuditDto(long Id, Guid? UserId, string Method, string Endpoint, string Parameters, string Ip, string TraceId, int Result, long DurationMs, DateTimeOffset CreatedAt, string? ExecutionLogs = null);
public sealed record HealthDto(string Status);
public sealed record TenantDto(Guid Id, string Name, string Code, bool Status, DateTimeOffset? ExpireTime, long PermissionVersion, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt);
public sealed record ProvisionTenantRequest(string Name, string Code, string AdminPassword, string AdminUsername = "admin", string AdminNickname = "Administrator", DateTimeOffset? ExpireTime = null);
public sealed record ProvisionTenantResponse(Guid TenantId, string Name, string Code, Guid AdminUserId, string AdminUsername);
public sealed record ProfileDto(Guid Id, string Username, string Nickname, string? Mobile, string? Email, string? Avatar, int Gender, long Version);
public sealed record UpdateProfileRequest(string Nickname, string? Mobile = null, string? Email = null, int Gender = 0, long Version = 1);
public sealed record AvatarUploadResponse(string AvatarUrl, long Version);
public sealed record ChangePasswordRequest(string OldPassword, string NewPassword);
