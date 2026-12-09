using System.Diagnostics;
using System.Text.Json;
using Aether.Framework.Auditing;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Aether.Framework.Auditing;

public sealed class AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
{
    private static readonly string[] SensitiveKeys = ["password", "token", "secret", "credential", "key", "authorization"];

    public async Task InvokeAsync(HttpContext context, IAuditRepository audit)
    {
        var started = Stopwatch.GetTimestamp();
        string? executionLogs;
        using (AuditLogContext.BeginScope())
        {
            await next(context);
            executionLogs = AuditLogContext.Snapshot();
        }
        if (!context.Request.Path.StartsWithSegments("/api")) return;
        if (!Guid.TryParse(context.User.FindFirst("tenantId")?.Value, out var tenant)) return;
        Guid? user = Guid.TryParse(context.User.FindFirst("sub")?.Value, out var id) ? id : null;

        var parameters = context.Request.RouteValues.ToDictionary(
            x => x.Key,
            x => IsSensitive(x.Key) ? "***" : (x.Value?.ToString() ?? ""));

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            var path = context.Request.Path.Value?[..Math.Min(context.Request.Path.Value.Length, 512)] ?? "";
            var method = context.Request.Method;
            var ip = context.Connection.RemoteIpAddress?.ToString() ?? "";
            var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
            var statusCode = context.Response.StatusCode;
            var durationMs = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            var paramJson = JsonSerializer.Serialize(parameters, FrameworkJsonContext.Default.DictionaryStringString);

            await audit.AppendAsync(new AuditEntry(tenant, user, method, path, paramJson, ip, traceId, statusCode, durationMs, executionLogs), timeout.Token);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Audit persistence failed for trace {TraceId}", context.TraceIdentifier);
        }
    }

    private static bool IsSensitive(string key)
    {
        foreach (var sensitive in SensitiveKeys)
        {
            if (key.Contains(sensitive, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
}
