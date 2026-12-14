using System.IO;
using System.Text.Json.Nodes;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class SettingsTests : IDisposable
{
    // Exactly as 0.2.0 writes it.
    private const string Version1 = """
        {
          "StartWithWindows": true,
          "FullscreenMode": "HideAlways",
          "ShelfRemoveAfterDrag": false,
          "MonitorMode": "Fixed",
          "MonitorDevice": "\\\\.\\DISPLAY2"
        }
        """;

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"di-settings-{Guid.NewGuid():N}.json");
    private readonly FakeClock _clock = new();

    [Fact]
    public void Without_a_file_uses_the_default_values()
    {
        AppSettings settings = new SettingsService(_path).Current;

        Assert.Equal(FullscreenMode.OnlyAlerts, settings.FullscreenMode);
        Assert.Equal(MonitorMode.Primary, settings.MonitorMode);
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void Paused_music_hides_after_five_minutes_unless_another_option_was_chosen()
    {
        Assert.Equal(PausedMusicHide.FiveMinutes, new SettingsService(_path).Current.HidePausedMusic);

        // A file from 0.5.1 doesn't have it yet.
        File.WriteAllText(_path, """{ "SchemaVersion": 2, "IslandSize": 115 }""");
        Assert.Equal(PausedMusicHide.FiveMinutes, new SettingsService(_path).Current.HidePausedMusic);

        new SettingsService(_path).Update(settings => settings.HidePausedMusic = PausedMusicHide.Never);
        Assert.Contains("\"Never\"", File.ReadAllText(_path));
        Assert.Equal(PausedMusicHide.Never, new SettingsService(_path).Current.HidePausedMusic);
    }

    [Fact]
    public void Stores_the_modes_by_name_and_reads_them_back()
    {
        new SettingsService(_path).Update(settings =>
        {
            settings.FullscreenMode = FullscreenMode.HideAlways;
            settings.MonitorMode = MonitorMode.Fixed;
            settings.MonitorDevice = @"\\.\DISPLAY2";
            settings.Bounce = IslandBounce.Strong;
            settings.IslandSize = 115;
        });

        Assert.Contains("\"HideAlways\"", File.ReadAllText(_path));

        AppSettings loaded = new SettingsService(_path).Current;
        Assert.Equal(FullscreenMode.HideAlways, loaded.FullscreenMode);
        Assert.Equal(MonitorMode.Fixed, loaded.MonitorMode);
        Assert.Equal(@"\\.\DISPLAY2", loaded.MonitorDevice);
        Assert.Equal(IslandBounce.Strong, loaded.Bounce);
        Assert.Equal(115, loaded.IslandSize);
    }

    [Fact]
    public void Migrates_a_file_without_a_version_without_losing_anything()
    {
        File.WriteAllText(_path, Version1);

        AppSettings settings = new SettingsService(_path).Current;

        Assert.True(settings.StartWithWindows);
        Assert.Equal(FullscreenMode.HideAlways, settings.FullscreenMode);
        Assert.False(settings.ShelfRemoveAfterDrag);
        Assert.Equal(MonitorMode.Fixed, settings.MonitorMode);
        Assert.Equal(@"\\.\DISPLAY2", settings.MonitorDevice);

        // What is new starts out the same as it behaved before.
        Assert.Equal(IslandAppearance.Default, IslandAppearance.From(settings));
        Assert.Equal(IslandMetrics.ExpandDelay.TotalMilliseconds, settings.ExpandDelay);
        Assert.Equal(IslandMetrics.CollapseDelay.TotalMilliseconds, settings.CollapseDelay);
        Assert.True(settings is
        {
            MusicEnabled: true, VolumeEnabled: true, MicrophoneEnabled: true,
            HeadphonesEnabled: true, ShelfEnabled: true, TimersEnabled: true,
        });
    }

    [Fact]
    public void Migrating_leaves_the_file_in_the_current_version_with_its_values()
    {
        File.WriteAllText(_path, Version1);

        _ = new SettingsService(_path);

        var file = JsonNode.Parse(File.ReadAllText(_path))!.AsObject();
        Assert.Equal(SettingsFile.CurrentVersion, (int)file["SchemaVersion"]!);

        foreach ((string name, JsonNode? value) in JsonNode.Parse(Version1)!.AsObject())
            Assert.True(JsonNode.DeepEquals(value, file[name]), name);
    }

    [Fact]
    public void A_current_file_is_not_migrated()
    {
        SettingsFile.Read(SettingsFile.Write(new AppSettings()), out bool isMigrated);

        Assert.False(isMigrated);
    }

    [Fact]
    public void Keeps_the_version_and_whatever_it_does_not_know_from_a_newer_version()
    {
        AppSettings settings = SettingsFile.Read("""{ "SchemaVersion": 9, "IslandSize": 90, "Future": [1, 2] }""", out bool isMigrated);
        var file = JsonNode.Parse(SettingsFile.Write(settings))!;

        Assert.False(isMigrated);
        Assert.Equal(90, settings.IslandSize);
        Assert.Equal(9, (int)file["SchemaVersion"]!);
        Assert.Equal(2, (int)file["Future"]![1]!);
    }

    [Theory]
    [InlineData("\"MadeUp\"")]
    [InlineData("99")]
    [InlineData("null")]
    public void A_value_that_is_not_understood_goes_back_to_its_default_without_dragging_the_others(string mode)
    {
        File.WriteAllText(_path, $$"""{ "SchemaVersion": "two", "FullscreenMode": {{mode}}, "StartWithWindows": true }""");

        AppSettings settings = new SettingsService(_path).Current;

        Assert.Equal(FullscreenMode.OnlyAlerts, settings.FullscreenMode);
        Assert.True(settings.StartWithWindows);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ \"IslandSize\": ")]
    [InlineData("{ \"IslandSize\": 90, \"IslandSize\": 95 }")]
    public void A_damaged_file_does_not_prevent_opening(string content)
    {
        File.WriteAllText(_path, content);

        Assert.InRange(new SettingsService(_path).Current.IslandSize, 80, 130);
    }

    [Fact]
    public void Brings_the_numbers_into_their_range()
    {
        AppSettings settings = SettingsFile.Read(
            """{ "IslandSize": 900, "TopMargin": -5, "ExpandDelay": 9999, "CollapseDelay": 0, "VolumeStep": 0 }""", out _);

        Assert.Equal((130, 0, 300, 100, 1),
            (settings.IslandSize, settings.TopMargin, settings.ExpandDelay, settings.CollapseDelay, settings.VolumeStep));
    }

    [Fact]
    public void Reports_right_away_but_saves_once_when_the_value_stays_still()
    {
        var service = new SettingsService(_path, _clock.Schedule);
        int changes = 0;
        service.Changed += () => changes++;

        for (int size = 101; size <= 110; size++)
        {
            service.Update(settings => settings.IslandSize = size);
            _clock.Advance(0.1);
        }

        Assert.Equal(10, changes);
        Assert.False(File.Exists(_path));
        Assert.Equal(1, _clock.PendingCount);

        _clock.Advance(0.5);
        Assert.Equal(110, new SettingsService(_path).Current.IslandSize);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void Closing_saves_what_was_waiting()
    {
        var service = new SettingsService(_path, _clock.Schedule);
        service.Update(settings => settings.TopMargin = 12);

        service.Flush();

        Assert.Equal(12, new SettingsService(_path).Current.TopMargin);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void If_Windows_does_not_allow_the_automatic_start_the_setting_goes_back()
    {
        var service = new SettingsService(_path, setStartup: _ => false);

        service.Update(settings => settings.StartWithWindows = true);

        Assert.False(service.Current.StartWithWindows);
    }

    [Fact]
    public void The_start_menu_shortcut_is_on_by_default_and_only_changes_with_its_setting()
    {
        var changes = new List<bool>();
        var service = new SettingsService(_path, setStartMenu: isEnabled =>
        {
            changes.Add(isEnabled);
            return true;
        });
        Assert.True(service.Current.ShowInStartMenu);

        service.Update(settings => settings.MusicEnabled = false);
        Assert.Empty(changes);

        service.Update(settings => settings.ShowInStartMenu = false);
        Assert.False(new SettingsService(_path).Current.ShowInStartMenu);

        service.Update(settings => settings.Reset());
        Assert.Equal([false, true], changes);
    }

    [Fact]
    public void If_the_start_menu_shortcut_cannot_change_the_setting_goes_back()
    {
        var service = new SettingsService(_path, setStartMenu: _ => false);

        service.Update(settings => settings.ShowInStartMenu = false);

        Assert.True(service.Current.ShowInStartMenu);
    }

    [Fact]
    public void A_file_from_before_the_control_center_gets_every_button_and_game_mode_on()
    {
        File.WriteAllText(_path, Version1);

        AppSettings settings = new SettingsService(_path).Current;

        Assert.Equal(Enum.GetValues<ControlCenterButton>(), settings.ControlCenterButtons);
        Assert.True(settings is { GameModeAutomatic: true, GameModeBoostsPower: true, GameModeSilencesNotices: true });
        Assert.Contains("chrome", settings.GameModeExclusions);
    }

    [Fact]
    public void Keeps_the_order_of_the_buttons_and_drops_repeated_or_unknown_ones()
    {
        File.WriteAllText(_path, """{ "SchemaVersion": 2, "ControlCenterButtons": ["Timer", "DarkMode", "Timer"] }""");
        Assert.Equal([ControlCenterButton.Timer, ControlCenterButton.DarkMode], new SettingsService(_path).Current.ControlCenterButtons);

        File.WriteAllText(_path, """{ "SchemaVersion": 2, "ControlCenterButtons": ["Timer", "Teleport"], "IslandSize": 115 }""");
        AppSettings settings = new SettingsService(_path).Current;
        Assert.Equal(115, settings.IslandSize);
        Assert.Equal(Enum.GetValues<ControlCenterButton>(), settings.ControlCenterButtons);
    }

    [Fact]
    public void Cleans_up_the_list_of_apps_that_are_not_games()
    {
        var service = new SettingsService(_path);

        service.Update(settings => settings.GameModeExclusions = ["  obs64.exe ", "", "OBS64", "vlc"]);

        Assert.Equal(["obs64", "vlc"], new SettingsService(_path).Current.GameModeExclusions);
    }

    [Fact]
    public void Stores_the_weather_city_and_reads_it_back()
    {
        var city = new WeatherCity("Viña del Mar", "Valparaíso", "Chile", -33.02457, -71.55183);
        new SettingsService(_path).Update(settings => settings.WeatherCity = city);

        Assert.Equal(city, new SettingsService(_path).Current.WeatherCity);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"Lima\"")]
    [InlineData("{}")]
    [InlineData("""{ "Name": "Lima", "Latitude": 912, "Longitude": 0 }""")]
    public void A_city_that_is_not_understood_goes_back_to_the_initial_one(string city)
    {
        File.WriteAllText(_path, $$"""{ "SchemaVersion": 2, "IslandSize": 115, "WeatherCity": {{city}} }""");

        AppSettings settings = new SettingsService(_path).Current;

        Assert.Equal(WeatherCity.Default, settings.WeatherCity);
        Assert.Equal(115, settings.IslandSize);
    }

    [Fact]
    public void Restoring_takes_everything_back_to_the_defaults_in_the_same_object()
    {
        File.WriteAllText(_path, Version1);
        var startup = new List<bool>();
        var service = new SettingsService(_path, setStartup: isEnabled =>
        {
            startup.Add(isEnabled);
            return true;
        });
        AppSettings current = service.Current;
        service.Update(settings => settings.MusicEnabled = false);

        service.Update(settings => settings.Reset());

        Assert.Same(current, service.Current);
        Assert.Equal(SettingsFile.Write(new AppSettings()), SettingsFile.Write(service.Current));
        Assert.Equal([false], startup);
    }

    public void Dispose() => File.Delete(_path);
}
