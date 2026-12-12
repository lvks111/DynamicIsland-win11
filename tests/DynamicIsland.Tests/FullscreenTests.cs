using System.Windows;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class FullscreenTests
{
    private const string Main = @"\\.\DISPLAY1";
    private const string Second = @"\\.\DISPLAY2";
    private const int AcceptsNotifications = 5;

    private static readonly Rect MainBounds = new(0, 0, 1920, 1080);
    private static readonly Rect SecondBounds = new(1920, 0, 2560, 1440);

    [Fact]
    public void A_window_that_covers_the_monitor_is_full_screen()
    {
        Assert.True(IsFullscreen(Window(MainBounds)));
    }

    [Fact]
    public void A_window_that_goes_beyond_the_monitor_also_counts()
    {
        Assert.True(IsFullscreen(Window(new Rect(-2, -2, 1924, 1084))));
    }

    [Fact]
    public void Covering_only_the_work_area_does_not_count()
    {
        Assert.False(IsFullscreen(Window(new Rect(0, 0, 1920, 1032))));
    }

    [Fact]
    public void A_maximized_one_with_a_title_bar_does_not_count_even_if_it_covers_the_monitor()
    {
        // With the taskbar hidden, its invisible borders stick out of the monitor on every side.
        Assert.False(IsFullscreen(Window(new Rect(-8, -8, 1936, 1096)) with { IsMaximizedWithCaption = true }));
    }

    [Theory]
    [InlineData("Progman")]
    [InlineData("WorkerW")]
    [InlineData("Shell_TrayWnd")]
    [InlineData("Shell_SecondaryTrayWnd")]
    public void The_desktop_and_the_taskbar_do_not_count(string className)
    {
        Assert.False(IsFullscreen(Window(MainBounds) with { ClassName = className }));
    }

    [Fact]
    public void On_another_monitor_it_does_not_matter()
    {
        var other = Window(SecondBounds) with { MonitorDevice = Second, MonitorBounds = SecondBounds };

        Assert.False(IsFullscreen(other));
        Assert.True(ScreenRules.IsFullscreen(other, Second, AcceptsNotifications));
    }

    [Theory]
    [InlineData(ScreenRules.QunsRunningD3DFullScreen)]
    [InlineData(ScreenRules.QunsPresentationMode)]
    public void Exclusive_games_and_presentations_count_even_if_they_do_not_cover(int state)
    {
        Assert.True(ScreenRules.IsFullscreen(Window(new Rect(100, 100, 800, 600)), Main, state));
    }

    [Fact]
    public void The_Windows_state_does_not_count_on_the_desktop_or_on_another_monitor()
    {
        int state = ScreenRules.QunsRunningD3DFullScreen;

        Assert.False(ScreenRules.IsFullscreen(Window(MainBounds) with { ClassName = "Progman" }, Main, state));
        Assert.False(ScreenRules.IsFullscreen(Window(MainBounds) with { MonitorDevice = Second }, Main, state));
    }

    [Fact]
    public void Without_an_active_window_nothing_is_full_screen()
    {
        Assert.False(ScreenRules.IsFullscreen(null, Main, AcceptsNotifications));
    }

    [Theory]
    [InlineData(FullscreenMode.OnlyAlerts, false, false, true)]
    [InlineData(FullscreenMode.HideAlways, false, false, true)]
    [InlineData(FullscreenMode.OnlyAlerts, true, false, false)]
    [InlineData(FullscreenMode.OnlyAlerts, true, true, true)]
    [InlineData(FullscreenMode.HideAlways, true, true, false)]
    [InlineData(FullscreenMode.ShowAlways, true, false, true)]
    public void Is_shown_according_to_the_mode(FullscreenMode mode, bool isFullscreen, bool hasAlert, bool expected)
    {
        Assert.Equal(expected, ScreenRules.ShouldShow(mode, isFullscreen, hasAlert));
    }

    private static bool IsFullscreen(ForegroundInfo window) =>
        ScreenRules.IsFullscreen(window, Main, AcceptsNotifications);

    private static ForegroundInfo Window(Rect bounds) =>
        new("Chrome_WidgetWin_1", bounds, Main, MainBounds, IsMaximizedWithCaption: false);
}
