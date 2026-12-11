using System.Diagnostics;
using System.IO;

namespace DynamicIsland.Services;

/// <summary>Registra errores en %AppData%\DynamicIsland\logs: un archivo por día, de los últimos 7 días.</summary>
public sealed class ErrorLog
{
    public const int KeptDays = 7;

    private readonly string _directory;
    private readonly TimeProvider _time;
    private readonly object _lock = new();

    public ErrorLog() : this(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name, "logs"), TimeProvider.System)
    {
    }

    public ErrorLog(string directory, TimeProvider time)
    {
        _directory = directory;
        _time = time;
    }

    /// <summary>Nunca falla: si no se puede escribir, el error se pierde, pero la app sigue.</summary>
    public void Write(string source, Exception exception)
    {
        DateTimeOffset now = _time.GetLocalNow();

        // Varios hilos pueden fallar a la vez.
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
                Debug.WriteLine($"No se pudo registrar el error: {ex.Message}");
            }
        }
    }

    public string PathFor(DateTimeOffset day) => Path.Combine(_directory, $"{day:yyyy-MM-dd}.log");

    private void DeleteOld(DateTimeOffset now)
    {
        string oldestKept = Path.GetFileName(PathFor(now.AddDays(1 - KeptDays)));

        // Los nombres son fechas: el orden alfabético es el cronológico.
        foreach (string file in Directory.GetFiles(_directory, "????-??-??.log"))
        {
            if (string.CompareOrdinal(Path.GetFileName(file), oldestKept) < 0)
                File.Delete(file);
        }
    }
}
