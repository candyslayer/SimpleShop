using Aether.Common.DTOs;
using Aether.Framework.Auditing;
using Aether.System.DTOs;
using Aether.System.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface ISystemAuditRepository : IAuditRepository
{
    Task<Page<AuditDto>> AuditsAsync(
        Guid tenant,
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

public sealed class AuditRepository(SystemDb db) : ISystemAuditRepository
{
    public async Task<Page<AuditDto>> AuditsAsync(
        Guid tenant,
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
        var query = db.AuditLogs.AsNoTracking().Where(a => a.TenantId == tenant);

        if (!string.IsNullOrWhiteSpace(method))
        {
            var methodUpper = method.Trim().ToUpperInvariant();
            query = query.Where(a => a.Method == methodUpper);
        }

        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            var endpointLower = endpoint.Trim().ToLowerInvariant();
            query = query.Where(a => a.Endpoint.ToLower().Contains(endpointLower));
        }

        if (result.HasValue)
        {
            query = query.Where(a => a.Result == result.Value);
        }

        if (!string.IsNullOrWhiteSpace(traceId))
        {
            var traceLower = traceId.Trim().ToLowerInvariant();
            query = query.Where(a => a.TraceId.ToLower().Contains(traceLower));
        }

        if (!string.IsNullOrWhiteSpace(ip))
        {
            var ipTrimmed = ip.Trim();
            query = query.Where(a => a.Ip.Contains(ipTrimmed));
        }

        if (startTime.HasValue)
        {
            var startUtc = startTime.Value.ToUniversalTime();
            query = query.Where(a => a.CreatedAt >= startUtc);
        }

        if (endTime.HasValue)
        {
            var endUtc = endTime.Value.ToUniversalTime();
            query = query.Where(a => a.CreatedAt <= endUtc);
        }

        var total = await query.CountAsync(ct);
        var logs = await query
            .OrderByDescending(a => a.CreatedAt)
            .ThenBy(a => a.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(a => new AuditDto(
                a.Id,
                a.UserId,
                a.Method,
                a.Endpoint,
                a.Parameters,
                a.Ip,
                a.TraceId,
                a.Result,
                a.DurationMs,
                a.CreatedAt,
                a.ExecutionLogs))
            .ToListAsync(ct);

        return new Page<AuditDto>(logs, total, page, size);
    }

    public async Task AppendAsync(AuditEntry entry, CancellationToken ct)
    {
        var log = new AuditLog
        {
            TenantId = entry.TenantId,
            UserId = entry.UserId,
            Method = entry.Method,
            Endpoint = entry.Endpoint,
            Parameters = entry.Parameters,
            Ip = entry.Ip,
            TraceId = entry.TraceId,
            Result = entry.Result,
            DurationMs = entry.DurationMs,
            ExecutionLogs = entry.ExecutionLogs,
            CreatedAt = DateTimeOffset.UtcNow
        };
        await db.AuditLogs.AddAsync(log, ct);
        await db.SaveChangesAsync(ct);
    }
}

