using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Framework.Permissions;
using Aether.Security.Interfaces;
using Aether.System.DTOs;
using Aether.System.Enums;
using Aether.System.Repositories;

namespace Aether.System.Services;

public interface IRolePermissionService
{
    Task<GrantDto> GrantsAsync(Guid roleId, CancellationToken ct);
    Task SetGrantsAsync(Guid roleId, GrantRequest request, CancellationToken ct);
}

public sealed class RolePermissionService(IPermissionRepository repository, ICurrentUser current) : IRolePermissionService
{
    public Task<GrantDto> GrantsAsync(Guid roleId, CancellationToken ct) => repository.GrantsAsync(current.Snapshot.TenantId, roleId, ct);

    public Task SetGrantsAsync(Guid roleId, GrantRequest r, CancellationToken ct)
    {
        Validation.Ids(r.MenuIds);
        Validation.Ids(r.DepartmentIds);
        if (!Enum.IsDefined(r.ScopeType)) throw new AppException(400, "Invalid data scope.");
        if (r.ScopeType != DataScopeType.Custom && r.DepartmentIds.Length != 0) throw new AppException(400, "Only CUSTOM accepts departments.");
        return repository.SetGrantsAsync(current.Snapshot.TenantId, roleId, r, ct);
    }
}

public interface ITenantService
{
    Task<TenantDto> GetCurrentTenantAsync(Guid tenantId, CancellationToken ct);
    Task<ProvisionTenantResponse> ProvisionTenantAsync(ProvisionTenantRequest request, CancellationToken ct);
    Task LockTenantAsync(Guid tenantId, CancellationToken ct);
    Task CommitTenantAsync(Guid tenantId, ITenantTransaction tx, CancellationToken ct);
    Task<ITenantTransaction> BeginTransactionAsync(CancellationToken ct);
    Task ValidateDepartmentIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidateRoleIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidatePostIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidateOrganizationIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidateUserIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
    Task ValidateMenuIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct);
}

public sealed class TenantService(ITenantRepository repository, IPasswordService passwords, IPermissionRegistry permissions) : ITenantService
{
    public Task<TenantDto> GetCurrentTenantAsync(Guid tenantId, CancellationToken ct) => repository.GetCurrentTenantAsync(tenantId, ct);

    public Task<ProvisionTenantResponse> ProvisionTenantAsync(ProvisionTenantRequest request, CancellationToken ct)
    {
        Validation.Text(request.Name, 100, "name");
        Validation.Text(request.Code, 64, "code");
        if (request.Code.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch != '_' && ch != '-'))
            throw new AppException(400, "Tenant code may only contain ASCII letters, digits, '_' or '-'.");
        Validation.Text(request.AdminUsername, 64, "adminUsername");
        Validation.Text(request.AdminNickname, 100, "adminNickname");
        if (request.AdminPassword is null || request.AdminPassword.Length < 12 || request.AdminPassword.Length > 256)
            throw new AppException(400, "Password length must be 12-256.");
        var hash = passwords.Hash(request.AdminPassword);
        return repository.ProvisionTenantAsync(request, hash, permissions.GetAllPermissions(), ct);
    }

    public Task LockTenantAsync(Guid tenantId, CancellationToken ct) => repository.LockTenantAsync(tenantId, ct);
    public Task CommitTenantAsync(Guid tenantId, ITenantTransaction tx, CancellationToken ct) => repository.CommitTenantAsync(tenantId, tx, ct);
    public Task<ITenantTransaction> BeginTransactionAsync(CancellationToken ct) => repository.BeginTransactionAsync(ct);
    public Task ValidateDepartmentIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct) => repository.ValidateDepartmentIdsAsync(tenantId, ids, ct);
    public Task ValidateRoleIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct) => repository.ValidateRoleIdsAsync(tenantId, ids, ct);
    public Task ValidatePostIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct) => repository.ValidatePostIdsAsync(tenantId, ids, ct);
    public Task ValidateOrganizationIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct) => repository.ValidateOrganizationIdsAsync(tenantId, ids, ct);
    public Task ValidateUserIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct) => repository.ValidateUserIdsAsync(tenantId, ids, ct);
    public Task ValidateMenuIdsAsync(Guid tenantId, Guid[] ids, CancellationToken ct) => repository.ValidateMenuIdsAsync(tenantId, ids, ct);
}

public interface IAuditService
{
    Task<Page<AuditDto>> AuditsAsync(
        int page,
        int size,
        string? method = null,
        string? endpoint = null,
        int? result = null,
        string? traceId = null,
        string? ip = null,
        DateTimeOffset? startTime = null,
        DateTimeOffset? endTime = null,
        CancellationToken ct = default);
}

public sealed class AuditService(ISystemAuditRepository repository, ICurrentUser current) : IAuditService
{
    public Task<Page<AuditDto>> AuditsAsync(
        int page,
        int size,
        string? method = null,
        string? endpoint = null,
        int? result = null,
        string? traceId = null,
        string? ip = null,
        DateTimeOffset? startTime = null,
        DateTimeOffset? endTime = null,
        CancellationToken ct = default)
    {
        Validation.Paging(page, size);
        return repository.AuditsAsync(current.Snapshot.TenantId, page, size, method, endpoint, result, traceId, ip, startTime, endTime, ct);
    }
}
