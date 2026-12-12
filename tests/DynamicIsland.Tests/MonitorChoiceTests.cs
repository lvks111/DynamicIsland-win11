using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class MonitorChoiceTests
{
    private static readonly MonitorInfo Main = new(@"\\.\DISPLAY1", new Rect(0, 0, 1920, 1080), IsPrimary: true);
    private static readonly MonitorInfo Second = new(@"\\.\DISPLAY2", new Rect(1920, 0, 2560, 1440), IsPrimary: false);
    private static readonly MonitorInfo Third = new(@"\\.\DISPLAY3", new Rect(-1280, 0, 1280, 1024), IsPrimary: false);

    private static readonly MonitorInfo[] All = [Main, Second, Third];

    [Fact]
    public void By_default_it_goes_on_the_primary_one()
    {
        Assert.Same(Main, Choose(MonitorMode.Primary, foreground: Second.Device));
    }

    [Fact]
    public void The_primary_one_does_not_have_to_be_the_first()
    {
        MonitorInfo[] monitors = [Second, Third, Main];

        Assert.Same(Main, ScreenRules.ChooseMonitor(MonitorMode.Primary, null, monitors, null, null));
    }

    [Fact]
    public void Fixed_goes_on_the_chosen_one()
    {
        Assert.Same(Third, Choose(MonitorMode.Fixed, fixedDevice: Third.Device));
    }

    [Fact]
    public void If_the_chosen_one_is_disconnected_goes_to_the_primary_and_returns_when_it_is_back()
    {
        Assert.Same(Main, ScreenRules.ChooseMonitor(MonitorMode.Fixed, Second.Device, [Main, Third], null, Second.Device));
        Assert.Same(Second, ScreenRules.ChooseMonitor(MonitorMode.Fixed, Second.Device, All, null, Main.Device));
    }

    [Fact]
    public void Following_the_active_window_goes_to_its_monitor()
    {
        Assert.Same(Second, Choose(MonitorMode.FollowActiveWindow, foreground: Second.Device, current: Main.Device));
    }

    [Fact]
    public void Following_without_an_active_window_stays_where_it_is()
    {
        Assert.Same(Third, Choose(MonitorMode.FollowActiveWindow, foreground: null, current: Third.Device));
    }

    [Fact]
    public void Following_with_everything_unknown_goes_to_the_primary()
    {
        Assert.Same(Main, Choose(MonitorMode.FollowActiveWindow, foreground: @"\\.\DISPLAY9", current: @"\\.\DISPLAY8"));
    }

    [Fact]
    public void Without_monitors_chooses_none()
    {
        Assert.Null(ScreenRules.ChooseMonitor(MonitorMode.Primary, null, [], null, null));
    }

    [Fact]
    public void The_name_uses_the_Windows_number_and_the_resolution()
    {
        Assert.Equal("Monitor 2 — 2560x1440", Second.Name);
    }

    private static MonitorInfo? Choose(MonitorMode mode, string? fixedDevice = null, string? foreground = null, string? current = null) =>
        ScreenRules.ChooseMonitor(mode, fixedDevice, All, foreground, current);
}

public class MonitorOptionTests
{
    private static readonly MonitorInfo[] Monitors =
    [
        new(@"\\.\DISPLAY1", new Rect(0, 0, 1920, 1080), true),
        new(@"\\.\DISPLAY2", new Rect(1920, 0, 2560, 1440), false),
    ];

    [Theory]
    [InlineData(MonitorMode.Primary, null, 0, 4)]
    [InlineData(MonitorMode.Fixed, @"\\.\DISPLAY2", 2, 4)]
    [InlineData(MonitorMode.FollowActiveWindow, @"\\.\DISPLAY2", 3, 4)]
    [InlineData(MonitorMode.Fixed, @"\\.\DISPLAY7", 3, 5)]
    public void There_is_always_a_chosen_option(MonitorMode mode, string? device, int chosen, int count)
    {
        var settings = new AppSettings { MonitorMode = mode, MonitorDevice = device };

        IReadOnlyList<MonitorOption> options = MonitorOption.List(settings, Monitors);

        Assert.Equal(count, options.Count);
        Assert.Equal(options[chosen], Assert.Single(options, option => option.IsChosen));
    }

    [Fact]
    public void A_screen_reader_says_only_the_name() =>
        Assert.Equal(["Primary", "Monitor 1 — 1920x1080", "Monitor 2 — 2560x1440", "Follow the active window"],
            MonitorOption.List(new AppSettings(), Monitors).Select(option => option.ToString()));

    [Fact]
    public void Choosing_another_mode_remembers_the_fixed_monitor()
    {
        var settings = new AppSettings { MonitorMode = MonitorMode.Fixed, MonitorDevice = @"\\.\DISPLAY2" };

        MonitorOption.List(settings, Monitors)[0].ApplyTo(settings);

        Assert.Equal((MonitorMode.Primary, @"\\.\DISPLAY2"), (settings.MonitorMode, settings.MonitorDevice));
    }
}
