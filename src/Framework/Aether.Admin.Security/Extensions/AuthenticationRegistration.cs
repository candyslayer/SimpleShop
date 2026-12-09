using System.Text;
using Aether.Security.Interfaces;
using Aether.Security.Models;
using Aether.Security.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;

namespace Aether.Security.Extensions;

public static class AuthenticationRegistration
{
    public static IServiceCollection AddAetherAuthentication(this IServiceCollection services, JwtSettings settings)
    {
        if (Encoding.UTF8.GetByteCount(settings.Key) < 32 || settings.LifetimeMinutes is < 1 or > 60)
            throw new InvalidOperationException("JWT key must be at least 32 bytes; lifetime must be 1-60 minutes.");

        services.AddSingleton(settings);
        services.AddSingleton<IPasswordService, PasswordService>();
        services.AddSingleton<ITokenService, TokenService>();
        services.AddScoped<ICurrentUser, CurrentUser>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new()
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
                NameClaimType = "sub",
                RoleClaimType = "roles"
            };
            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = async context =>
                {
                    var principal = context.Principal;
                    if (principal is null)
                    {
                        context.Fail("Missing principal.");
                        return;
                    }
                    var validator = context.HttpContext.RequestServices.GetService<IUserSessionValidator>();
                    if (validator is not null)
                    {
                        var currentUser = context.HttpContext.RequestServices.GetRequiredService<ICurrentUser>();
                        var valid = await validator.ValidateAndResolveAsync(principal, currentUser, context.HttpContext.RequestAborted);
                        if (!valid)
                        {
                            context.Fail("Identity invalid or revoked.");
                        }
                    }
                }
            };
        });
        services.AddAuthorization();
        return services;
    }
}
