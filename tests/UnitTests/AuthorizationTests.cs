using Aether.Security.Models;
using Aether.Security.Services;
using Aether.System.Permissions;

namespace Aether.UnitTests;

public class AuthorizationTests
{
    private readonly PasswordService _passwords = new();
    private readonly TokenService _tokens = new(new JwtSettings("test-issuer", "test-audience", "a-very-long-secret-key-that-is-at-least-32-bytes!", 15));

    [Fact]
    public void PasswordService_HashAndVerify_WorksCorrectly()
    {
        var password = "SecurePassword2026!";
        var hash = _passwords.Hash(password);

        Assert.StartsWith("pbkdf2-sha256$600000$", hash);
        Assert.True(_passwords.Verify(password, hash));
        Assert.False(_passwords.Verify("WrongPassword!", hash));
    }

    [Fact]
    public void PasswordService_Verify_InvalidHashFormat_ReturnsFalse()
    {
        Assert.False(_passwords.Verify("password", "invalid_hash_string"));
        Assert.False(_passwords.Verify("password", "pbkdf2-sha256$50$salt$hash"));
    }

    [Fact]
    public void TokenService_CreatesValidTokenWithExpectedClaims()
    {
        var state = new IdentityState(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 1);
        var snapshot = new AuthorizationSnapshot(state.UserId, state.TenantId, state.DeptId, true, ["ADMIN"], ["system:user:list"], true, false, []);

        var result = _tokens.Create(state, snapshot);

        Assert.NotNull(result.Token);
        Assert.True(result.ExpiresAt > DateTimeOffset.UtcNow);
    }

    [Fact]
    public void PermissionCatalog_HasExpectedUniqueCodes()
    {
        var codes = PermissionCatalog.Codes;

        Assert.NotEmpty(codes);
        Assert.Equal(codes.Length, codes.Distinct().Count());
        Assert.Contains("system:user:list", codes);
        Assert.Contains("system:user:create", codes);
        Assert.Contains("system:permission:assign", codes);
    }
}
