using RevitAutoDimensioningTool.Interfaces;
using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.Services;

public sealed class LoggerService : ILoggerService
{
    private readonly List<LogEntry> _logs = new();

    public event EventHandler<LogEntry>? LogAdded;

    public void LogInfo(string message) => Append(LogEntry.Info(message));
    public void LogWarning(string message) => Append(LogEntry.Warning(message));

    public void LogError(string message, Exception? ex = null)
    {
        var full = ex is null ? message : $"{message} — {ex.Message}";
        Append(LogEntry.Error(full));
    }

    public IReadOnlyList<LogEntry> GetLogs() => _logs.AsReadOnly();

    public void Clear() => _logs.Clear();

    private void Append(LogEntry entry)
    {
        _logs.Add(entry);
        LogAdded?.Invoke(this, entry);
    }
}
