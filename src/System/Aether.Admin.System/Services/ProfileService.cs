using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Framework.Caching;
using Aether.Security.Interfaces;
using Aether.System.DTOs;
using Aether.System.Options;
using Aether.System.Repositories;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

namespace Aether.System.Services;

public interface IProfileService
{
    Task<ProfileDto> GetProfileAsync(CancellationToken ct);
    Task<ProfileDto> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken ct);
    Task<AvatarUploadResponse> UploadAvatarAsync(IFormFile file, CancellationToken ct);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct);
    IResult GetAvatarFile(string fileName);
}

public sealed class ProfileService(
    IProfileRepository repository,
    ICurrentUser current,
    IPasswordService passwords,
    IAuthorizationCache cache,
    AvatarStorageOptions options,
    IHostEnvironment environment) : IProfileService
{
    public Task<ProfileDto> GetProfileAsync(CancellationToken ct)
    {
        var actor = current.Snapshot;
        return repository.GetProfileAsync(actor.TenantId, actor.UserId, ct);
    }

    public Task<ProfileDto> UpdateProfileAsync(UpdateProfileRequest request, CancellationToken ct)
    {
        Validation.Text(request.Nickname, 100, "nickname");
        var mobile = string.IsNullOrWhiteSpace(request.Mobile) ? null : request.Mobile.Trim();
        if (mobile?.Length > 32)
            throw new AppException(400, "Mobile number is too long.");
        var email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        if (email?.Length > 254)
            throw new AppException(400, "Email is too long.");
        if (email is not null && !global::System.Net.Mail.MailAddress.TryCreate(email, out _))
            throw new AppException(400, "Invalid email format.");
        if (request.Gender is < 0 or > 2)
            throw new AppException(400, "Gender must be 0, 1, or 2.");

        var actor = current.Snapshot;
        return repository.UpdateProfileAsync(
            actor.TenantId,
            actor.UserId,
            new UpdateProfileRequest(request.Nickname.Trim(), mobile, email, request.Gender, request.Version),
            ct);
    }

    public async Task<AvatarUploadResponse> UploadAvatarAsync(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0)
            throw new AppException(400, "Avatar file is required.");
        if (file.Length > options.MaxFileSizeBytes)
            throw new AppException(400, $"Avatar file exceeds max size of {options.MaxFileSizeBytes / (1024 * 1024)} MB.");

        var ext = Path.GetExtension(file.FileName)?.ToLowerInvariant() ?? "";
        if (string.IsNullOrEmpty(ext) || !options.AllowedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase))
            throw new AppException(400, "Unsupported avatar file format.");

        var dir = ResolveStorageDirectory();
        Directory.CreateDirectory(dir);

        var actor = current.Snapshot;
        var fileName = $"{actor.UserId:N}_{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(dir, fileName);

        await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await file.CopyToAsync(stream, ct);
        }

        var avatarUrl = $"{options.NormalizedRequestPath}/{fileName}";
        try
        {
            var (oldAvatar, newVersion) = await repository.UpdateAvatarAsync(actor.TenantId, actor.UserId, avatarUrl, ct);
            TryDeleteOldAvatar(dir, oldAvatar);
            return new AvatarUploadResponse(avatarUrl, newVersion);
        }
        catch
        {
            if (File.Exists(fullPath))
                File.Delete(fullPath);
            throw;
        }
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.OldPassword) || request.OldPassword.Length > 256)
            throw new AppException(400, "Current password is required.");
        if (string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length < 12 || request.NewPassword.Length > 256)
            throw new AppException(400, "Password length must be 12-256.");
        if (request.OldPassword == request.NewPassword)
            throw new AppException(400, "New password must be different from current password.");

        var actor = current.Snapshot;
        var currentHash = await repository.GetPasswordHashAsync(actor.TenantId, actor.UserId, ct);
        if (!passwords.Verify(request.OldPassword, currentHash))
            throw new AppException(400, "Current password is incorrect.");

        var newHash = passwords.Hash(request.NewPassword);
        await repository.UpdatePasswordAsync(actor.TenantId, actor.UserId, newHash, ct);
        await cache.InvalidateIdentityAsync(actor.TenantId, actor.UserId, ct);
    }

    public IResult GetAvatarFile(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            return Results.NotFound();

        var safeName = Path.GetFileName(fileName);
        if (!string.Equals(safeName, fileName, StringComparison.Ordinal) || safeName.Contains(".."))
            return Results.NotFound();

        var fullPath = Path.Combine(ResolveStorageDirectory(), safeName);
        if (!File.Exists(fullPath))
            return Results.NotFound();

        var contentType = Path.GetExtension(safeName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            ".gif" => "image/gif",
            _ => "application/octet-stream"
        };

        return Results.File(fullPath, contentType);
    }

    private string ResolveStorageDirectory()
    {
        var configured = string.IsNullOrWhiteSpace(options.LocalPath) ? "uploads/avatars" : options.LocalPath;
        return Path.IsPathRooted(configured)
            ? configured
            : Path.GetFullPath(Path.Combine(environment.ContentRootPath, configured));
    }

    private void TryDeleteOldAvatar(string dir, string? oldAvatar)
    {
        if (string.IsNullOrWhiteSpace(oldAvatar)) return;
        var prefix = options.NormalizedRequestPath + "/";
        if (!oldAvatar.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) return;

        var oldName = Path.GetFileName(oldAvatar[prefix.Length..]);
        if (string.IsNullOrWhiteSpace(oldName)) return;

        var oldPath = Path.Combine(dir, oldName);
        if (File.Exists(oldPath))
        {
            try { File.Delete(oldPath); } catch { /* best-effort cleanup */ }
        }
    }
}
