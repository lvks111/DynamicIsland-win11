using System.Windows;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>The buttons of the control center, in their default order.</summary>
public enum ControlCenterButton { MuteMicrophone, AudioOutput, Power, KeepAwake, DarkMode, GameMode, Stopwatch, Timer }

public enum ControlCenterPage { Buttons, Timer, Outputs, KeepAwake }

/// <summary>What the buttons control. A null one has its button do nothing.</summary>
public sealed class ControlCenterServices
{
    public required StopwatchActivity Stopwatch { get; init; }
    public required TimerActivity Timer { get; init; }
    public IMicrophoneMute? Microphone { get; init; }
    public IAudioOutputs? Outputs { get; init; }
    public IPowerModes? Power { get; init; }
    public KeepAwake? KeepAwake { get; init; }
    public IThemeMode? Theme { get; init; }
    public GameModeController? GameMode { get; init; }

    /// <summary>After choosing another output device.</summary>
    public Action OutputChanged { get; init; } = () => { };

    /// <summary>Shows a short notice.</summary>
    public Action<string> Notify { get; init; } = _ => { };
}

/// <summary>Grid of buttons that opens with a right-click, like the control center of a phone.</summary>
public sealed class ControlCenterActivity : IIslandActivity
{
    public const int ButtonsPerRow = 4;

    private readonly ControlCenterServices _services;
    private IReadOnlyList<ControlCenterButton> _buttons = Enum.GetValues<ControlCenterButton>();
    private ControlCenterPage _page;
    private PowerMode? _power;

    public ControlCenterActivity(ControlCenterServices services)
    {
        _services = services;

        // The button states follow the system, even if it changes from elsewhere.
        if (services.Microphone is { } microphone)
            microphone.Changed += (_, _) => RaiseUpdated();

        if (services.Theme is { } theme)
            theme.Changed += (_, _) => RaiseUpdated();

        if (services.KeepAwake is { } keepAwake)
            keepAwake.Changed += (_, _) => RaiseUpdated();

        if (services.GameMode is { } gameMode)
            gameMode.Changed += (_, _) => RaiseUpdated();

        services.Stopwatch.Changed += (_, _) => RaiseUpdated();
        services.Timer.Changed += (_, _) => RaiseUpdated();
    }

    public string Id => "control-center";
    public int Priority => 1500;
    public bool IsActive { get; private set; }
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public bool IsAlwaysExpanded => true;
    public IslandShape CompactShape => ExpandedShape;

    /// <summary>One row of buttons needs less height; the other pages always use the whole panel.</summary>
    public IslandShape ExpandedShape =>
        _page == ControlCenterPage.Buttons && _buttons.Count <= ButtonsPerRow ? IslandMetrics.ControlCenterOneRow : IslandMetrics.ControlCenter;

    public IReadOnlyList<ControlCenterButton> Buttons
    {
        get => _buttons;
        set
        {
            if (value.SequenceEqual(_buttons))
                return;

            _buttons = value.ToArray();
            RaiseChanged();
        }
    }

    public ControlCenterPage Page => _page;

    /// <summary>Output devices, read when their page opens.</summary>
    public IReadOnlyList<AudioOutput> Outputs { get; private set; } = [];

    public event EventHandler? Changed;

    /// <summary>A button or a page changed, without changing whether it is open.</summary>
    public event EventHandler? Updated;

    public void Toggle()
    {
        if (IsActive)
        {
            Close();
            return;
        }

        // The power mode isn't reported by Windows: it is read every time it opens.
        _power = _services.Power?.Current;
        _page = ControlCenterPage.Buttons;
        IsActive = true;
        RaiseChanged();
    }

    public void Close()
    {
        if (!IsActive)
            return;

        IsActive = false;
        _page = ControlCenterPage.Buttons;
        RaiseChanged();
    }

    public void ShowPage(ControlCenterPage page)
    {
        if (page == ControlCenterPage.Outputs)
            Outputs = _services.Outputs?.List() ?? [];

        if (page == _page)
            return;

        _page = page;
        RaiseChanged();
    }

    public bool IsOn(ControlCenterButton button) => button switch
    {
        ControlCenterButton.MuteMicrophone => _services.Microphone?.IsMuted == true,
        ControlCenterButton.KeepAwake => _services.KeepAwake?.IsOn == true,
        ControlCenterButton.DarkMode => _services.Theme?.IsDark == true,
        ControlCenterButton.GameMode => _services.GameMode?.IsActive == true,
        ControlCenterButton.Stopwatch => _services.Stopwatch.IsActive,
        ControlCenterButton.Timer => _services.Timer.IsActive,
        _ => false,
    };

    /// <summary>Text under the button.</summary>
    public string Caption(ControlCenterButton button)
    {
        Localizer text = Localizer.Current;

        return button switch
        {
            ControlCenterButton.MuteMicrophone => text.Get(IsOn(button) ? "MicrophoneMutedCaption" : "Microphone"),
            ControlCenterButton.AudioOutput => text.Get("OutputCaption"),
            ControlCenterButton.Power => _power?.Name ?? text.Get("PowerCaption"),
            ControlCenterButton.KeepAwake => _services.KeepAwake?.Until is { } until
                ? text.Format("KeepAwakeUntil", text.FormatTime(until))
                : text.Get("KeepAwakeCaption"),
            ControlCenterButton.DarkMode => text.Get("DarkModeCaption"),
            ControlCenterButton.GameMode => text.Get("GameMode"),
            ControlCenterButton.Stopwatch => text.Get("Stopwatch"),
            _ => text.Get("Timer"),
        };
    }

    /// <summary>The name for screen readers and the settings.</summary>
    public static string Name(ControlCenterButton button) => Localizer.Current.Get(button switch
    {
        ControlCenterButton.MuteMicrophone => "MuteMicrophone",
        ControlCenterButton.AudioOutput => "AudioOutput",
        ControlCenterButton.Power => "PowerMode",
        ControlCenterButton.KeepAwake => "KeepAwake",
        ControlCenterButton.DarkMode => "DarkMode",
        ControlCenterButton.GameMode => "GameMode",
        ControlCenterButton.Stopwatch => "Stopwatch",
        _ => "Timer",
    });

    public void Press(ControlCenterButton button)
    {
        switch (button)
        {
            case ControlCenterButton.MuteMicrophone when _services.Microphone is { IsAvailable: true } microphone:
                microphone.SetMuted(!microphone.IsMuted);
                _services.Notify(Localizer.Current.Get(microphone.IsMuted ? "MicrophoneMuted" : "MicrophoneUnmuted"));
                break;

            case ControlCenterButton.AudioOutput:
                ShowPage(ControlCenterPage.Outputs);
                break;

            case ControlCenterButton.Power when _services.Power is { } power:
                if (PowerModeService.Next(power.List(), power.Current) is { } next && power.Set(next))
                {
                    _power = next;
                    _services.Notify(next.Name);
                }

                RaiseUpdated();
                break;

            case ControlCenterButton.KeepAwake:
                _services.KeepAwake?.Toggle();
                break;

            case ControlCenterButton.DarkMode when _services.Theme is { } theme:
                theme.SetDark(!theme.IsDark);
                break;

            case ControlCenterButton.GameMode:
                _services.GameMode?.Toggle();
                break;

            case ControlCenterButton.Stopwatch:
                // Start first and close afterwards: that way the pill goes straight to what was chosen.
                if (!_services.Stopwatch.IsActive)
                    _services.Stopwatch.Start();

                Close();
                break;

            case ControlCenterButton.Timer:
                ShowPage(ControlCenterPage.Timer);
                break;
        }
    }

    public void ChooseOutput(AudioOutput output)
    {
        if (_services.Outputs?.SetDefault(output.Id) == true)
        {
            _services.OutputChanged();
            _services.Notify(output.Name);
        }

        ShowPage(ControlCenterPage.Buttons);
    }

    /// <param name="duration">null for no limit.</param>
    public void KeepAwakeFor(TimeSpan? duration)
    {
        _services.KeepAwake?.Start(duration);
        ShowPage(ControlCenterPage.Buttons);
    }

    public void StartTimer(int minutes)
    {
        _services.Timer.Start(TimeSpan.FromMinutes(minutes));
        Close();
    }

    public FrameworkElement CreateCompactView() => CreateExpandedView();
    public FrameworkElement CreateExpandedView() => new ControlCenterView(this);
    public FrameworkElement CreateBubbleView() => CreateExpandedView();

    private void RaiseChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
        Updated?.Invoke(this, EventArgs.Empty);
    }

    private void RaiseUpdated() => Updated?.Invoke(this, EventArgs.Empty);
}
