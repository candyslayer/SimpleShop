using System.Security.Claims;
using System.Text;
using Aether.Common.Exceptions;
using Aether.Data.Context;
using Aether.Modules.Member.Entities;
using Aether.Security.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Aether.Modules.Member.Auth;

public static class ShopAuthConstants
{
    public const string Scheme = "ShopBearer";
    public const string Policy = "ShopCustomer";
    public static readonly Guid FallbackTenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
}

public sealed record ShopUserIdentity(Guid UserId, Guid TenantId, Guid SecurityStamp, string Account, string Nickname, string Phone);

public interface IShopCurrentUser
{
    bool IsAuthenticated { get; }
    ShopUserIdentity Identity { get; }
    void Set(ShopUserIdentity identity);
}

public sealed class ShopCurrentUser : IShopCurrentUser
{
    private ShopUserIdentity? _identity;
    public bool IsAuthenticated => _identity is not null;
    public ShopUserIdentity Identity => _identity ?? throw new AppException(401, "请先登录");
    public void Set(ShopUserIdentity identity) => _identity = identity;
}

public interface IShopTenantResolver
{
    Guid ResolveTenantId();
}

public sealed class ShopTenantResolver(
    IShopCurrentUser currentUser,
    IHttpContextAccessor httpContextAccessor,
    IConfiguration configuration) : IShopTenantResolver
{
    public Guid ResolveTenantId()
    {
        if (currentUser.IsAuthenticated)
        {
            return currentUser.Identity.TenantId;
        }

        var header = httpContextAccessor.HttpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();
        if (Guid.TryParse(header, out var tenantId) && tenantId != Guid.Empty)
        {
            return tenantId;
        }

        var configured = configuration["Shop:DefaultTenantId"];
        if (Guid.TryParse(configured, out var defaultTenantId) && defaultTenantId != Guid.Empty)
        {
            return defaultTenantId;
        }

        return ShopAuthConstants.FallbackTenantId;
    }
}

public interface IShopTokenService
{
    (string Token, DateTimeOffset ExpiresAt) Create(ShopUser user);
}

public sealed class ShopTokenService(JwtSettings settings) : IShopTokenService
{
    public (string Token, DateTimeOffset ExpiresAt) Create(ShopUser user)
    {
        var expires = DateTimeOffset.UtcNow.AddMinutes(settings.LifetimeMinutes);
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("userId", user.Id.ToString()),
            new("tenantId", user.TenantId.ToString()),
            new("stamp", user.SecurityStamp.ToString()),
            new("userType", "shop"),
            new("jti", Guid.NewGuid().ToString())
        };
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Subject = new ClaimsIdentity(claims),
            IssuedAt = DateTime.UtcNow,
            NotBefore = DateTime.UtcNow,
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
                SecurityAlgorithms.HmacSha256)
        });
        return (token, expires);
    }
}

public static class ShopAuthExtensions
{
    public static IServiceCollection AddShopAuthentication(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<IShopCurrentUser, ShopCurrentUser>();
        services.AddScoped<IShopTenantResolver, ShopTenantResolver>();
        services.AddSingleton<IShopTokenService, ShopTokenService>();

        services.AddAuthentication()
            .AddJwtBearer(ShopAuthConstants.Scheme, _ => { });

        services.AddOptions<JwtBearerOptions>(ShopAuthConstants.Scheme)
            .Configure<JwtSettings>((options, settings) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Key)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = "sub"
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        if (principal is null || principal.FindFirst("userType")?.Value != "shop")
                        {
                            context.Fail("Invalid shop token.");
                            return;
                        }

                        if (!Guid.TryParse(principal.FindFirst("sub")?.Value, out var userId) ||
                            !Guid.TryParse(principal.FindFirst("tenantId")?.Value, out var tenantId) ||
                            !Guid.TryParse(principal.FindFirst("stamp")?.Value, out var stamp))
                        {
                            context.Fail("Invalid shop token claims.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                        var user = await db.Set<ShopUser>()
                            .AsNoTracking()
                            .Where(x => x.TenantId == tenantId && x.Id == userId && x.Status == 1 && !x.IsLogoff)
                            .Select(x => new { x.Id, x.TenantId, x.SecurityStamp, x.Account, x.Nickname, x.Phone })
                            .FirstOrDefaultAsync(context.HttpContext.RequestAborted);

                        if (user is null || user.SecurityStamp != stamp)
                        {
                            context.Fail("Shop user session revoked.");
                            return;
                        }

                        var currentUser = context.HttpContext.RequestServices.GetRequiredService<IShopCurrentUser>();
                        currentUser.Set(new ShopUserIdentity(user.Id, user.TenantId, user.SecurityStamp, user.Account, user.Nickname, user.Phone));
                    }
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(ShopAuthConstants.Policy, policy =>
                policy.AddAuthenticationSchemes(ShopAuthConstants.Scheme).RequireAuthenticatedUser());

        return services;
    }

    public static RouteHandlerBuilder RequireShopAuth(this RouteHandlerBuilder builder)
        => builder.RequireAuthorization(ShopAuthConstants.Policy);
}
