using System.IO;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class StartupAndLogTests : IDisposable
{
    private const string Exe = @"C:\Apps\DynamicIsland\DynamicIsland.exe";

    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"di-logs-{Guid.NewGuid():N}");
    private readonly FakeClock _clock = new();

    [Theory]
    [InlineData("\"C:\\Apps\\DynamicIsland\\DynamicIsland.exe\"")]
    [InlineData("C:\\Apps\\DynamicIsland\\DynamicIsland.exe")]
    [InlineData("\"c:\\apps\\dynamicisland\\DYNAMICISLAND.EXE\"")]
    public void La_misma_ruta_no_se_toca(string stored)
    {
        Assert.False(WindowsStartup.NeedsRepair(stored, Exe));
    }

    [Theory]
    [InlineData("\"C:\\Users\\Ana\\Downloads\\DynamicIsland\\DynamicIsland.exe\"")]
    [InlineData("")]
    [InlineData(null)]
    public void Otra_ruta_o_ninguna_se_corrige(string? stored)
    {
        Assert.True(WindowsStartup.NeedsRepair(stored, Exe));
    }

    [Fact]
    public void Sin_ruta_del_exe_no_corrige_nada()
    {
        Assert.False(WindowsStartup.NeedsRepair("\"x.exe\"", null));
    }

    [Fact]
    public void Escribe_un_archivo_por_dia()
    {
        ErrorLog log = CreateLog();

        log.Write("Interfaz", new InvalidOperationException("primero"));
        log.Write("Tarea", new InvalidOperationException("segundo"));
        _clock.Advance(TimeSpan.FromDays(1).TotalSeconds);
        log.Write("Interfaz", new InvalidOperationException("tercero"));

        string[] files = Directory.GetFiles(_directory);
        Assert.Equal(2, files.Length);

        string first = File.ReadAllText(files.Order().First());
        Assert.Contains("primero", first);
        Assert.Contains("segundo", first);
        Assert.DoesNotContain("tercero", first);
    }

    [Fact]
    public void Conserva_solo_los_ultimos_siete_dias()
    {
        ErrorLog log = CreateLog();
        File.WriteAllText(Path.Combine(_directory, "notas.txt"), "no es un registro");

        for (int day = 0; day < 10; day++)
        {
            log.Write("Interfaz", new InvalidOperationException($"día {day}"));
            _clock.Advance(TimeSpan.FromDays(1).TotalSeconds);
        }

        string[] logs = Directory.GetFiles(_directory, "*.log");
        Assert.Equal(ErrorLog.KeptDays, logs.Length);
        Assert.Contains("día 9", File.ReadAllText(logs.Order().Last()));
        Assert.Contains("día 3", File.ReadAllText(logs.Order().First()));
        Assert.True(File.Exists(Path.Combine(_directory, "notas.txt")));
    }

    [Fact]
    public void Si_no_puede_escribir_no_falla()
    {
        // Un archivo donde debería estar la carpeta.
        File.WriteAllText(_directory, "");
        var log = new ErrorLog(_directory, _clock);

        log.Write("Interfaz", new InvalidOperationException("se pierde"));
    }

    private ErrorLog CreateLog()
    {
        Directory.CreateDirectory(_directory);
        return new ErrorLog(_directory, _clock);
    }

    public void Dispose()
    {
        if (File.Exists(_directory))
            File.Delete(_directory);

        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
