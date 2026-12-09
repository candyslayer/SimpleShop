namespace Aether.Modules.Content.Options;

public sealed record ShopStorageOptions(
    string LocalPath,
    string RequestPath,
    long MaxFileSizeBytes,
    string[] AllowedImageExtensions)
{
    public static ShopStorageOptions Default { get; } = new(
        "uploads/shop",
        "/api/files/shop",
        10 * 1024 * 1024,
        [".jpg", ".jpeg", ".png", ".webp", ".gif"]);

    public string NormalizedRequestPath =>
        string.IsNullOrWhiteSpace(RequestPath)
            ? "/api/files/shop"
            : "/" + RequestPath.Trim('/');

    public string ResolveBaseDirectory()
    {
        var configured = string.IsNullOrWhiteSpace(LocalPath) ? "uploads/shop" : LocalPath;
        return Path.IsPathRooted(configured)
            ? configured
            : Path.Combine(AppContext.BaseDirectory, configured);
    }
}
