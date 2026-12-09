namespace Aether.System.Options;

public sealed record AvatarStorageOptions(
    string LocalPath,
    string RequestPath,
    long MaxFileSizeBytes,
    string[] AllowedExtensions)
{
    public static AvatarStorageOptions Default { get; } = new(
        "uploads/avatars",
        "/api/files/avatars",
        2 * 1024 * 1024,
        [".jpg", ".jpeg", ".png", ".webp", ".gif"]);

    public string NormalizedRequestPath =>
        string.IsNullOrWhiteSpace(RequestPath)
            ? "/api/files/avatars"
            : "/" + RequestPath.Trim('/');
}
