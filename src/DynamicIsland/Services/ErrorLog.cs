using System.Diagnostics;
using System.IO;

namespace DynamicIsland.Services;

/// <summary>Logs errors in %AppData%\DynamicIsland\logs: one file per day, for the last 7 days.</summary>
public sealed class ErrorLog
{
    public const int KeptDays = 7;

    private readonly string _directory;
    private readonly TimeProvider _time;
    private readonly object _lock = new();

    public ErrorLog() : this(AppInfo.LogsFolder, TimeProvider.System)
    {
    }

    public ErrorLog(string directory, TimeProvider time)
    {
        _directory = directory;
        _time = time;
    }

    /// <summary>It never fails: if it can't write, the error is lost, but the app goes on.</summary>
    public void Write(string source, Exception exception)
    {
        DateTimeOffset now = _time.GetLocalNow();

        // Several threads can fail at once.
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(_directory);
                File.AppendAllText(PathFor(now), $"[{now:HH:mm:ss}] {AppInfo.NameAndVersion} · {source}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
                DeleteOld(now);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Debug.WriteLine($"Couldn't log the error: {ex.Message}");
            }
        }
    }

    public string PathFor(DateTimeOffset day) => Path.Combine(_directory, $"{day:yyyy-MM-dd}.log");

    private void DeleteOld(DateTimeOffset now)
    {
        string oldestKept = Path.GetFileName(PathFor(now.AddDays(1 - KeptDays)));

        // The names are dates: alphabetical order is chronological order.
        foreach (string file in Directory.GetFiles(_directory, "????-??-??.log"))
        {
            if (string.CompareOrdinal(Path.GetFileName(file), oldestKept) < 0)
                File.Delete(file);
        }
    }
}
