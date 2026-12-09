namespace Aether.Framework.Auditing;

public sealed record AuditEntry(
    Guid TenantId,
    Guid? UserId,
    string Method,
    string Endpoint,
    string Parameters,
    string Ip,
    string TraceId,
    int Result,
    long DurationMs,
    string? ExecutionLogs = null);

public interface IAuditRepository
{
    Task AppendAsync(AuditEntry entry, CancellationToken ct);
}
