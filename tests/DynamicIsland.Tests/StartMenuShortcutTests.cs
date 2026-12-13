using System.IO;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

/// <summary>With real .lnk files, but in a temporary folder: the Start menu isn't touched.</summary>
public sealed class StartMenuShortcutTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"di-menu-{Guid.NewGuid():N}");
    private readonly string _shortcut;
    private readonly string _exe;

    public StartMenuShortcutTests()
    {
        _shortcut = Path.Combine(_directory, "Programs", "DynamicIsland.lnk");
        _exe = CreateExe("app");
    }

    [Fact]
    public void Is_created_if_missing_even_without_its_folder()
    {
        StartMenuShortcut.Repair(_shortcut, _exe);

        Assert.Equal(_exe, StartMenuShortcut.ReadTarget(_shortcut), ignoreCase: true);
    }

    [Fact]
    public void Follows_the_app_when_it_moves()
    {
        StartMenuShortcut.Repair(_shortcut, _exe);
        string moved = CreateExe("carpeta nueva ñ");
        File.Delete(_exe);

        StartMenuShortcut.Repair(_shortcut, moved);

        Assert.Equal(moved, StartMenuShortcut.ReadTarget(_shortcut), ignoreCase: true);
    }

    [Fact]
    public void Is_left_alone_if_it_already_opens_this_app()
    {
        StartMenuShortcut.Repair(_shortcut, _exe);
        var written = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        File.SetLastWriteTimeUtc(_shortcut, written);

        StartMenuShortcut.Repair(_shortcut, _exe.ToUpperInvariant());

        Assert.Equal(written, File.GetLastWriteTimeUtc(_shortcut));
    }

    [Theory]
    [InlineData("")]
    [InlineData("this is not a shortcut")]
    public void A_damaged_one_is_replaced(string content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_shortcut)!);
        File.WriteAllText(_shortcut, content);

        StartMenuShortcut.Repair(_shortcut, _exe);

        Assert.Equal(_exe, StartMenuShortcut.ReadTarget(_shortcut), ignoreCase: true);
    }

    [Fact]
    public void Turning_it_off_deletes_it()
    {
        Assert.True(StartMenuShortcut.TrySetEnabled(true, _shortcut, _exe));
        Assert.True(File.Exists(_shortcut));

        Assert.True(StartMenuShortcut.TrySetEnabled(false, _shortcut, _exe));
        Assert.False(File.Exists(_shortcut));
    }

    [Fact]
    public void Turning_it_off_without_a_shortcut_is_fine()
    {
        Assert.True(StartMenuShortcut.TrySetEnabled(false, _shortcut, _exe));
    }

    [Fact]
    public void Without_the_exe_path_creates_nothing()
    {
        StartMenuShortcut.Repair(_shortcut, null);

        Assert.False(StartMenuShortcut.TrySetEnabled(true, _shortcut, null));
        Assert.False(File.Exists(_shortcut));
    }

    [Fact]
    public void If_it_cannot_be_written_it_says_so()
    {
        // A folder where the shortcut should be.
        Directory.CreateDirectory(_shortcut);

        Assert.False(StartMenuShortcut.TrySetEnabled(true, _shortcut, _exe));
    }

    [Fact]
    public void Goes_in_the_start_menu_of_the_user()
    {
        Assert.EndsWith(@"\Microsoft\Windows\Start Menu\Programs\DynamicIsland.lnk", StartMenuShortcut.DefaultPath);
    }

#if DEBUG
    [Fact]
    public void A_debug_build_leaves_the_real_start_menu_alone()
    {
        DateTime before = File.GetLastWriteTimeUtc(StartMenuShortcut.DefaultPath);

        StartMenuShortcut.Repair();
        Assert.True(StartMenuShortcut.TrySetEnabled(true));

        Assert.Equal(before, File.GetLastWriteTimeUtc(StartMenuShortcut.DefaultPath));
    }
#endif

    private string CreateExe(string folder)
    {
        string path = Path.Combine(_directory, folder, "DynamicIsland.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
        return path;
    }

    public void Dispose() => Directory.Delete(_directory, recursive: true);
}
