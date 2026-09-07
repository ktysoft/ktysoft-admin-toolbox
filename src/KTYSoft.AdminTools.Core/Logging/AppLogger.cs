using System.Text;

namespace KTYSoft.AdminTools.Core.Logging;

public enum LogLevel
{
    Debug = 0,
    Information = 1,
    Warning = 2,
    Error = 3,
    Critical = 4
}

/// <summary>
/// Uygulamanın dosya tabanlı günlük sistemidir (TASK-022).
/// Hassas kullanıcı verisi loglanmaz.
/// </summary>
public sealed class AppLogger
{
    private readonly string _directory;
    private readonly object _lock = new();

    public AppLogger(string directory)
    {
        _directory = directory;
        Directory.CreateDirectory(directory);
    }

    public void Debug(string message) => Write(LogLevel.Debug, message, null);
    public void Information(string message) => Write(LogLevel.Information, message, null);
    public void Warning(string message) => Write(LogLevel.Warning, message, null);
    public void Error(string message, Exception? exception = null) => Write(LogLevel.Error, message, exception);
    public void Critical(string message, Exception? exception = null) => Write(LogLevel.Critical, message, exception);

    private void Write(LogLevel level, string message, Exception? exception)
    {
        try
        {
            var fileName = $"admintoolbox-{DateTime.Now:yyyyMMdd}.log";
            var path = Path.Combine(_directory, fileName);
            var line = new StringBuilder();
            line.Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff"))
                .Append("] [").Append(level.ToString().ToUpperInvariant()).Append("] ")
                .Append(message);
            if (exception != null)
            {
                line.AppendLine().Append("    ").Append(exception);
            }

            lock (_lock)
            {
                File.AppendAllText(path, line.ToString() + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch
        {
            // Loglama hatası uygulamayı çöktürmemelidir.
        }
    }
}