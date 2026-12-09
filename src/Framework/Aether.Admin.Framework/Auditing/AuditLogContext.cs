using System.Text;

namespace Aether.Framework.Auditing;

public static class AuditLogContext
{
    private const int MaxEntries = 200;
    private const int MaxTotalChars = 16_384;
    private static readonly AsyncLocal<LogBuffer?> Current = new();

    public static IDisposable BeginScope()
    {
        var previous = Current.Value;
        Current.Value = new LogBuffer();
        return new Scope(previous);
    }

    public static void Append(string line)
    {
        var buffer = Current.Value;
        if (buffer is null || string.IsNullOrWhiteSpace(line))
        {
            return;
        }
        buffer.Add(line);
    }

    public static string? Snapshot() => Current.Value?.Build();

    private sealed class LogBuffer
    {
        private readonly Lock _lock = new();
        private readonly List<string> _lines = [];
        private int _totalChars;
        private bool _truncated;

        public void Add(string line)
        {
            lock (_lock)
            {
                if (_truncated)
                {
                    return;
                }

                if (_lines.Count >= MaxEntries || _totalChars + line.Length > MaxTotalChars)
                {
                    _truncated = true;
                    _lines.Add("... [execution logs truncated]");
                    return;
                }

                _lines.Add(line);
                _totalChars += line.Length + 1;
            }
        }

        public string? Build()
        {
            lock (_lock)
            {
                if (_lines.Count == 0)
                {
                    return null;
                }

                var sb = new StringBuilder(_totalChars + 32);
                for (var i = 0; i < _lines.Count; i++)
                {
                    if (i > 0) sb.AppendLine();
                    sb.Append(_lines[i]);
                }
                return sb.ToString();
            }
        }
    }

    private sealed class Scope(LogBuffer? previous) : IDisposable
    {
        public void Dispose() => Current.Value = previous;
    }
}
