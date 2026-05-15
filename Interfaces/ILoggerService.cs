using RevitAutoDimensioningTool.Models;

namespace RevitAutoDimensioningTool.Interfaces;

public interface ILoggerService
{
    event EventHandler<LogEntry>? LogAdded;
    void LogInfo(string message);
    void LogWarning(string message);
    void LogError(string message, Exception? ex = null);
    IReadOnlyList<LogEntry> GetLogs();
    void Clear();
}
