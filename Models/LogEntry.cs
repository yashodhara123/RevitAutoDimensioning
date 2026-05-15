namespace RevitAutoDimensioningTool.Models;

public enum LogLevel { Info, Warning, Error }

public sealed class LogEntry
{
    public DateTime Timestamp { get; init; } = DateTime.Now;
    public LogLevel Level { get; init; }
    public string Message { get; init; } = string.Empty;

    public static LogEntry Info(string msg) => new() { Level = LogLevel.Info, Message = msg };
    public static LogEntry Warning(string msg) => new() { Level = LogLevel.Warning, Message = msg };
    public static LogEntry Error(string msg) => new() { Level = LogLevel.Error, Message = msg };

    public override string ToString() => $"[{Timestamp:HH:mm:ss}] [{Level}] {Message}";
}
