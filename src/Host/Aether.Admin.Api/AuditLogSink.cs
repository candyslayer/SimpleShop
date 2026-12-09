using Aether.Framework.Auditing;
using Serilog.Core;
using Serilog.Events;

namespace Aether.Host;

internal sealed class AuditLogSink : ILogEventSink
{
    public void Emit(LogEvent logEvent)
    {
        var level = logEvent.Level switch
        {
            LogEventLevel.Verbose => "VRB",
            LogEventLevel.Debug => "DBG",
            LogEventLevel.Information => "INF",
            LogEventLevel.Warning => "WRN",
            LogEventLevel.Error => "ERR",
            LogEventLevel.Fatal => "FTL",
            _ => "INF"
        };

        var message = logEvent.RenderMessage();
        var line = $"[{logEvent.Timestamp.LocalDateTime:HH:mm:ss} {level}] {message}";
        if (logEvent.Exception is not null)
        {
            line = $"{line} | {logEvent.Exception.GetType().Name}: {logEvent.Exception.Message}";
        }

        AuditLogContext.Append(line);
    }
}
