using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class ControlCenterTests
{
    private readonly FakeClock _clock = new();
    private readonly FakeMicrophone _microphone = new();
    private readonly FakeTheme _theme = new();
    private readonly FakeOutputs _outputs = new();
    private readonly FakePower _power = new();
    private readonly List<string> _notices = [];
    private readonly List<bool> _awake = [];
    private readonly KeepAwake _keepAwake;
    private readonly StopwatchActivity _stopwatch;
    private readonly TimerActivity _timer;
    private readonly ControlCenterActivity _center;
    private int _outputChanges;

    public ControlCenterTests()
    {
        _keepAwake = new KeepAwake(isOn =>
        {
            _awake.Add(isOn);
            return true;
        }, _clock.Schedule, _clock);
        _stopwatch = new StopwatchActivity(_clock, _clock.Schedule);
        _timer = new TimerActivity(_clock, _clock.Schedule);
        _center = new ControlCenterActivity(new ControlCenterServices
        {
            Stopwatch = _stopwatch,
            Timer = _timer,
            Microphone = _microphone,
            Theme = _theme,
            Outputs = _outputs,
            Power = _power,
            KeepAwake = _keepAwake,
            Notify = _notices.Add,
            OutputChanged = () => _outputChanges++,
        });
    }

    [Fact]
    public void The_buttons_follow_changes_made_outside_the_island()
    {
        int updates = 0;
        _center.Updated += (_, _) => updates++;

        _microphone.ChangeOutside(true);
        _theme.ChangeOutside(true);

        Assert.True(_center.IsOn(ControlCenterButton.MuteMicrophone));
        Assert.True(_center.IsOn(ControlCenterButton.DarkMode));
        Assert.Equal("Muted", _center.Caption(ControlCenterButton.MuteMicrophone));
        Assert.Equal(2, updates);
    }

    [Fact]
    public void Muting_the_microphone_shows_a_notice_each_way()
    {
        _center.Press(ControlCenterButton.MuteMicrophone);
        _center.Press(ControlCenterButton.MuteMicrophone);

        Assert.False(_microphone.IsMuted);
        Assert.Equal(["Microphone muted", "Microphone on"], _notices);
    }

    [Fact]
    public void Without_a_microphone_the_button_does_nothing()
    {
        _microphone.IsAvailable = false;

        _center.Press(ControlCenterButton.MuteMicrophone);

        Assert.False(_microphone.IsMuted);
        Assert.Empty(_notices);
    }

    [Fact]
    public void Power_goes_through_the_modes_and_says_which_one()
    {
        _center.Toggle();
        Assert.Equal("Balanced", _center.Caption(ControlCenterButton.Power));

        _center.Press(ControlCenterButton.Power);
        _center.Press(ControlCenterButton.Power);

        Assert.Equal("Best efficiency", _center.Caption(ControlCenterButton.Power));
        Assert.Equal(["Best performance", "Best efficiency"], _notices);
    }

    [Fact]
    public void Choosing_an_output_makes_it_the_default_and_goes_back_to_the_buttons()
    {
        _center.Toggle();
        _center.Press(ControlCenterButton.AudioOutput);
        Assert.Equal(ControlCenterPage.Outputs, _center.Page);
        Assert.Equal(2, _center.Outputs.Count);

        _center.ChooseOutput(_center.Outputs[1]);

        Assert.Equal("headphones", _outputs.Default);
        Assert.Equal(["Headphones (Buds)"], _notices);
        Assert.Equal(1, _outputChanges);
        Assert.Equal(ControlCenterPage.Buttons, _center.Page);
    }

    [Fact]
    public void Keep_awake_without_a_limit_lasts_until_turned_off()
    {
        _center.Press(ControlCenterButton.KeepAwake);
        _clock.Advance(TimeSpan.FromHours(10).TotalSeconds);
        Assert.True(_center.IsOn(ControlCenterButton.KeepAwake));

        _center.Press(ControlCenterButton.KeepAwake);
        Assert.Equal([true, false], _awake);
    }

    [Fact]
    public void Keep_awake_for_a_while_ends_by_itself_and_releases_windows()
    {
        _center.KeepAwakeFor(TimeSpan.FromHours(2));
        Assert.Equal("Until 2:00 PM", _center.Caption(ControlCenterButton.KeepAwake));

        _clock.Advance(TimeSpan.FromHours(2).TotalSeconds - 1);
        Assert.True(_keepAwake.IsOn);

        _clock.Advance(1);
        Assert.False(_keepAwake.IsOn);
        Assert.Equal([true, false], _awake);
        Assert.Equal("Keep awake", _center.Caption(ControlCenterButton.KeepAwake));
    }

    [Fact]
    public void Choosing_another_duration_replaces_the_previous_one()
    {
        _keepAwake.Start(TimeSpan.FromHours(1));
        _keepAwake.Start(TimeSpan.FromHours(4));

        _clock.Advance(TimeSpan.FromHours(3).TotalSeconds);

        Assert.True(_keepAwake.IsOn);
        Assert.Equal(1, _clock.PendingCount);
        Assert.Equal([true], _awake);
    }

    [Fact]
    public void Closing_the_app_releases_keep_awake()
    {
        _keepAwake.Start(TimeSpan.FromHours(1));

        _keepAwake.Dispose();

        Assert.Equal([true, false], _awake);
        Assert.Equal(0, _clock.PendingCount);
    }

    [Fact]
    public void If_windows_refuses_it_stays_off()
    {
        var keepAwake = new KeepAwake(_ => false, _clock.Schedule, _clock);

        keepAwake.Start();

        Assert.False(keepAwake.IsOn);
    }

    [Fact]
    public void One_row_of_buttons_needs_less_height_and_the_pages_use_the_whole_panel()
    {
        Assert.Equal(IslandMetrics.ControlCenter, _center.ExpandedShape);

        _center.Buttons = [ControlCenterButton.DarkMode, ControlCenterButton.Timer];
        Assert.Equal(IslandMetrics.ControlCenterOneRow, _center.ExpandedShape);

        _center.Toggle();
        _center.Press(ControlCenterButton.Timer);
        Assert.Equal(IslandMetrics.ControlCenter, _center.ExpandedShape);
    }

    [Fact]
    public void It_opens_on_the_buttons_even_if_it_closed_on_another_page()
    {
        _center.Toggle();
        _center.Press(ControlCenterButton.Timer);
        _center.Close();

        _center.Toggle();

        Assert.Equal(ControlCenterPage.Buttons, _center.Page);
    }

    [Fact]
    public void The_stopwatch_starts_and_closes_the_panel()
    {
        _center.Toggle();
        _center.Press(ControlCenterButton.Stopwatch);

        Assert.True(_stopwatch.IsActive);
        Assert.False(_center.IsActive);
        Assert.True(_center.IsOn(ControlCenterButton.Stopwatch));
    }

    [Fact]
    public void A_timer_from_its_page_starts_and_closes_the_panel()
    {
        _center.Toggle();
        _center.Press(ControlCenterButton.Timer);
        _center.StartTimer(10);

        Assert.Equal("10:00", _timer.Text);
        Assert.False(_center.IsActive);
    }

    [Fact]
    public void Dark_mode_switches_the_theme()
    {
        _center.Press(ControlCenterButton.DarkMode);

        Assert.True(_theme.IsDark);
        Assert.True(_center.IsOn(ControlCenterButton.DarkMode));
    }

    private sealed class FakeMicrophone : IMicrophoneMute
    {
        public bool IsAvailable { get; set; } = true;
        public bool IsMuted { get; private set; }
        public event EventHandler? Changed;

        public void SetMuted(bool isMuted) => ChangeOutside(isMuted);

        public void ChangeOutside(bool isMuted)
        {
            IsMuted = isMuted;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class FakeTheme : IThemeMode
    {
        public bool IsDark { get; private set; }
        public event EventHandler? Changed;

        public void SetDark(bool isDark) => ChangeOutside(isDark);

        public void ChangeOutside(bool isDark)
        {
            IsDark = isDark;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class FakeOutputs : IAudioOutputs
    {
        public string Default { get; private set; } = "speakers";

        public IReadOnlyList<AudioOutput> List() =>
        [
            new("speakers", "Speakers (Realtek)", AudioOutputKind.Speakers, Default == "speakers"),
            new("headphones", "Headphones (Buds)", AudioOutputKind.Headphones, Default == "headphones"),
        ];

        public bool SetDefault(string id)
        {
            Default = id;
            return true;
        }
    }

    private sealed class FakePower : IPowerModes
    {
        private readonly List<PowerMode> _modes =
        [
            new(PowerModeKind.Overlay, PowerModeService.EfficiencyOverlay, "Best efficiency"),
            new(PowerModeKind.Overlay, PowerModeService.BalancedOverlay, "Balanced"),
            new(PowerModeKind.Overlay, PowerModeService.PerformanceOverlay, "Best performance"),
        ];

        public FakePower() => Current = _modes[1];

        public PowerMode? Current { get; private set; }
        public PowerMode? Performance => _modes[2];

        public IReadOnlyList<PowerMode> List() => _modes;

        public bool Set(PowerMode mode)
        {
            Current = mode;
            return true;
        }
    }
}
