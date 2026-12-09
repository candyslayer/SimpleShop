using System.Threading.RateLimiting;
using Aether.Common.DTOs;
using Aether.Data.Context;
using Aether.Data.DependencyInjection;
using Aether.Framework.Auditing;
using Aether.Framework.Caching;
using Aether.Framework.DependencyInjection;
using Aether.Framework.Exceptions;
using Aether.Host;
using Aether.Modules.Content;
using Aether.Modules.Content.Options;
using Aether.Modules.Inventory;
using Aether.Modules.Marketing;
using Aether.Modules.Member;
using Aether.Modules.Order;
using Aether.Modules.Platform;
using Aether.Modules.Product;
using Aether.Security.Extensions;
using Aether.Security.Models;
using Aether.System;
using Aether.System.Options;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateSlimBuilder(args);
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.AddUserSecrets("aether-admin-local-development", reloadOnChange: false);
    builder.Configuration.AddEnvironmentVariables();
    builder.Configuration.AddCommandLine(args);
}

var database = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("ConnectionStrings__Database is required.");
var jwt = new JwtSettings(
    builder.Configuration["Jwt:Issuer"] ?? "aether-admin",
    builder.Configuration["Jwt:Audience"] ?? "aether-admin",
    builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("Jwt__Key is required."));

builder.Host.UseSerilog((_, configuration) => configuration
    .Destructure.With<ScalarLogPolicy>()
    .WriteTo.Console()
    .WriteTo.Sink(new AuditLogSink())
    .Enrich.FromLogContext());
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default));
builder.Services.AddOpenApi();

// Framework, Security & Data Registration
builder.Services.AddAetherData(database, Aether.Host.Persistence.Compiled.AppDbContextModel.Instance);
var redisConfiguration = builder.Configuration.GetConnectionString("Redis");
builder.Services.AddAetherFramework(redisConfiguration);
builder.Services.AddAetherAuthentication(jwt);

// Modular registrations
var avatarSection = builder.Configuration.GetSection("AvatarStorage");
var allowedAvatarExtensions = avatarSection.GetSection("AllowedExtensions")
    .GetChildren()
    .Select(c => c.Value)
    .Where(v => !string.IsNullOrWhiteSpace(v))
    .Cast<string>()
    .ToArray();
builder.Services.AddSingleton(new AvatarStorageOptions(
    avatarSection["LocalPath"] ?? AvatarStorageOptions.Default.LocalPath,
    avatarSection["RequestPath"] ?? AvatarStorageOptions.Default.RequestPath,
    long.TryParse(avatarSection["MaxFileSizeBytes"], out var maxAvatarBytes) && maxAvatarBytes > 0
        ? maxAvatarBytes
        : AvatarStorageOptions.Default.MaxFileSizeBytes,
    allowedAvatarExtensions.Length > 0 ? allowedAvatarExtensions : AvatarStorageOptions.Default.AllowedExtensions));
var shopStorageSection = builder.Configuration.GetSection("ShopStorage");
var allowedShopExtensions = shopStorageSection.GetSection("AllowedImageExtensions")
    .GetChildren()
    .Select(c => c.Value)
    .Where(v => !string.IsNullOrWhiteSpace(v))
    .Cast<string>()
    .ToArray();
builder.Services.AddSingleton(new ShopStorageOptions(
    shopStorageSection["LocalPath"] ?? ShopStorageOptions.Default.LocalPath,
    shopStorageSection["RequestPath"] ?? ShopStorageOptions.Default.RequestPath,
    long.TryParse(shopStorageSection["MaxFileSizeBytes"], out var maxShopBytes) && maxShopBytes > 0
        ? maxShopBytes
        : ShopStorageOptions.Default.MaxFileSizeBytes,
    allowedShopExtensions.Length > 0 ? allowedShopExtensions : ShopStorageOptions.Default.AllowedImageExtensions));
builder.Services.AddSystemModule();
builder.Services.AddInventoryModule();
builder.Services.AddMemberModule();
builder.Services.AddProductModule();
builder.Services.AddMarketingModule();
builder.Services.AddOrderModule();
builder.Services.AddContentModule();
builder.Services.AddPlatformModule();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("postgresql")
    .AddCheck<RedisHealthCheck>("redis");

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

builder.Services.AddOpenTelemetry().ConfigureResource(r => r.AddService("Aether.Admin"))
    .WithTracing(t =>
    {
        t.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation();
        if (builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is not null) t.AddOtlpExporter();
    })
    .WithMetrics(m =>
    {
        m.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddRuntimeInstrumentation();
        if (builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is not null) m.AddOtlpExporter();
    });

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseMiddleware<AuditMiddleware>();
app.UseMiddleware<ExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready");

// Modular Minimal API endpoints
app.MapSystemModule();
app.MapInventoryModule();
app.MapMemberModule();
app.MapProductModule();
app.MapMarketingModule();
app.MapOrderModule();
app.MapContentModule();
app.MapPlatformModule();

app.Run();

public partial class Program;
