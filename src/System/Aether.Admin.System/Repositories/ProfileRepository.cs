using Aether.Common.Exceptions;
using Aether.System.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IProfileRepository
{
    Task<ProfileDto> GetProfileAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task<ProfileDto> UpdateProfileAsync(Guid tenantId, Guid userId, UpdateProfileRequest request, CancellationToken ct);
    Task<(string? OldAvatar, long NewVersion)> UpdateAvatarAsync(Guid tenantId, Guid userId, string avatarUrl, CancellationToken ct);
    Task<string> GetPasswordHashAsync(Guid tenantId, Guid userId, CancellationToken ct);
    Task UpdatePasswordAsync(Guid tenantId, Guid userId, string newPasswordHash, CancellationToken ct);
}

public sealed class ProfileRepository(SystemDb db) : IProfileRepository
{
    public async Task<ProfileDto> GetProfileAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        return await db.Users.AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.Id == userId)
            .Select(u => new ProfileDto(u.Id, u.Username, u.Nickname, u.Mobile, u.Email, u.Avatar, u.Gender, u.Version))
            .SingleOrDefaultAsync(ct) ?? throw new AppException(404, "User not found.");
    }

    public async Task<ProfileDto> UpdateProfileAsync(Guid tenantId, Guid userId, UpdateProfileRequest r, CancellationToken ct)
    {
        var affected = await db.Users
            .Where(u => u.TenantId == tenantId && u.Id == userId && u.Version == r.Version)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.Nickname, r.Nickname)
                .SetProperty(u => u.Mobile, r.Mobile)
                .SetProperty(u => u.Email, r.Email)
                .SetProperty(u => u.Gender, r.Gender)
                .SetProperty(u => u.Version, u => u.Version + 1)
                .SetProperty(u => u.UpdatedAt, DateTimeOffset.UtcNow), ct);

        if (affected == 0)
            throw new AppException(409, "Resource changed or does not exist; reload and retry.");

        return await GetProfileAsync(tenantId, userId, ct);
    }

    public async Task<(string? OldAvatar, long NewVersion)> UpdateAvatarAsync(Guid tenantId, Guid userId, string avatarUrl, CancellationToken ct)
    {
        var current = await db.Users.AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.Id == userId)
            .Select(u => new { u.Avatar, u.Version })
            .SingleOrDefaultAsync(ct) ?? throw new AppException(404, "User not found.");

        var affected = await db.Users
            .Where(u => u.TenantId == tenantId && u.Id == userId && u.Version == current.Version)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.Avatar, avatarUrl)
                .SetProperty(u => u.Version, u => u.Version + 1)
                .SetProperty(u => u.UpdatedAt, DateTimeOffset.UtcNow), ct);

        if (affected == 0)
            throw new AppException(409, "Resource changed or does not exist; reload and retry.");

        return (current.Avatar, current.Version + 1);
    }

    public async Task<string> GetPasswordHashAsync(Guid tenantId, Guid userId, CancellationToken ct)
    {
        return await db.Users.AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.Id == userId)
            .Select(u => u.PasswordHash)
            .SingleOrDefaultAsync(ct) ?? throw new AppException(404, "User not found.");
    }

    public async Task UpdatePasswordAsync(Guid tenantId, Guid userId, string newPasswordHash, CancellationToken ct)
    {
        var newStamp = Guid.NewGuid();
        var affected = await db.Users
            .Where(u => u.TenantId == tenantId && u.Id == userId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.PasswordHash, newPasswordHash)
                .SetProperty(u => u.SecurityStamp, newStamp)
                .SetProperty(u => u.Version, u => u.Version + 1)
                .SetProperty(u => u.UpdatedAt, DateTimeOffset.UtcNow), ct);

        if (affected == 0)
            throw new AppException(404, "User not found.");
    }
}
