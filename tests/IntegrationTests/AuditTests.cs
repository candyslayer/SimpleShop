using Aether.Common.DTOs;
using Aether.Framework.Auditing;
using Aether.Security.Models;
using Aether.Security.Services;
using Aether.System.DTOs;
using Aether.System.Repositories;
using Aether.System.Services;

namespace Aether.IntegrationTests;

public class AuditTests
{
    private sealed class MockAuditRepository : ISystemAuditRepository
    {
        public readonly List<AuditEntry> Appended = [];

        public Task AppendAsync(AuditEntry entry, CancellationToken ct)
        {
            Appended.Add(entry);
            return Task.CompletedTask;
        }

        public Task<Page<AuditDto>> AuditsAsync(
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
            var query = Appended.Where(x => x.TenantId == tenant);
            if (!string.IsNullOrWhiteSpace(method))
                query = query.Where(x => x.Method == method.Trim().ToUpperInvariant());
            if (!string.IsNullOrWhiteSpace(endpoint))
                query = query.Where(x => x.Endpoint.Contains(endpoint.Trim(), StringComparison.OrdinalIgnoreCase));
            if (result.HasValue)
                query = query.Where(x => x.Result == result.Value);
            if (!string.IsNullOrWhiteSpace(traceId))
                query = query.Where(x => x.TraceId.Contains(traceId.Trim(), StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrWhiteSpace(ip))
                query = query.Where(x => x.Ip.Contains(ip.Trim(), StringComparison.Ordinal));

            var dtos = query.Select((x, i) => new AuditDto(
                i + 1L, x.UserId, x.Method, x.Endpoint, x.Parameters, x.Ip, x.TraceId, x.Result, x.DurationMs, DateTimeOffset.UtcNow, x.ExecutionLogs
            )).ToList();
            return Task.FromResult(new Page<AuditDto>(dtos, dtos.Count, page, size));
        }
    }

    [Fact]
    public async Task AuditService_AuditsAsync_ReturnsPagedLogs()
    {
        var repo = new MockAuditRepository();
        var tenantId = Guid.NewGuid();
        var current = new CurrentUser();
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), tenantId, Guid.NewGuid(), true, ["ADMIN"], ["*"], true, false, []));

        await repo.AppendAsync(new AuditEntry(tenantId, Guid.NewGuid(), "GET", "/api/users", "{}", "127.0.0.1", "trace-1", 200, 15, "[16:11:00 INF] Executed endpoint 'HTTP: GET /api/users'"), CancellationToken.None);
        await repo.AppendAsync(new AuditEntry(tenantId, Guid.NewGuid(), "POST", "/api/roles", "{}", "127.0.0.2", "trace-2", 201, 22), CancellationToken.None);

        var service = new AuditService(repo, current);
        var page = await service.AuditsAsync(1, 20, ct: CancellationToken.None);

        Assert.Equal(2L, page.Total);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal("[16:11:00 INF] Executed endpoint 'HTTP: GET /api/users'", page.Items[0].ExecutionLogs);

        var filtered = await service.AuditsAsync(1, 20, method: "get", endpoint: "/users", result: 200, traceId: "trace-1", ip: "127.0.0.1", ct: CancellationToken.None);
        Assert.Equal(1L, filtered.Total);
        Assert.Single(filtered.Items);
        Assert.Equal("/api/users", filtered.Items[0].Endpoint);
    }
}
