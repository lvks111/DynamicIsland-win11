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
    public void The_same_path_is_left_alone(string stored)
    {
        Assert.False(WindowsStartup.NeedsRepair(stored, Exe));
    }

    [Theory]
    [InlineData("\"C:\\Users\\Ana\\Downloads\\DynamicIsland\\DynamicIsland.exe\"")]
    [InlineData("")]
    [InlineData(null)]
    public void Another_path_or_none_is_fixed(string? stored)
    {
        Assert.True(WindowsStartup.NeedsRepair(stored, Exe));
    }

    [Fact]
    public void Without_the_exe_path_fixes_nothing()
    {
        Assert.False(WindowsStartup.NeedsRepair("\"x.exe\"", null));
    }

    [Fact]
    public void Writes_one_file_per_day()
    {
        ErrorLog log = CreateLog();

        log.Write("UI", new InvalidOperationException("first"));
        log.Write("Task", new InvalidOperationException("second"));
        _clock.Advance(TimeSpan.FromDays(1).TotalSeconds);
        log.Write("UI", new InvalidOperationException("third"));

        string[] files = Directory.GetFiles(_directory);
        Assert.Equal(2, files.Length);

        string first = File.ReadAllText(files.Order().First());
        Assert.Contains("first", first);
        Assert.Contains("second", first);
        Assert.DoesNotContain("third", first);
    }

    [Fact]
    public void Keeps_only_the_last_seven_days()
    {
        ErrorLog log = CreateLog();
        File.WriteAllText(Path.Combine(_directory, "notes.txt"), "not a log");

        for (int day = 0; day < 10; day++)
        {
            log.Write("UI", new InvalidOperationException($"day {day}"));
            _clock.Advance(TimeSpan.FromDays(1).TotalSeconds);
        }

        string[] logs = Directory.GetFiles(_directory, "*.log");
        Assert.Equal(ErrorLog.KeptDays, logs.Length);
        Assert.Contains("day 9", File.ReadAllText(logs.Order().Last()));
        Assert.Contains("day 3", File.ReadAllText(logs.Order().First()));
        Assert.True(File.Exists(Path.Combine(_directory, "notes.txt")));
    }

    [Fact]
    public void If_it_cannot_write_it_does_not_fail()
    {
        // A file where the folder should be.
        File.WriteAllText(_directory, "");
        var log = new ErrorLog(_directory, _clock);

        log.Write("UI", new InvalidOperationException("is lost"));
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
