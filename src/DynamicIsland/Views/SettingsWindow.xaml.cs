using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using DynamicIsland.Activities;
using DynamicIsland.Native;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Settings window. Each change is applied right away, and it reflects those made from the tray.</summary>
public partial class SettingsWindow : Window
{
    private readonly SettingsService _settings;
    private readonly Func<IReadOnlyList<MonitorInfo>> _monitors;

    // Each one takes a setting to its control.
    private readonly List<Action<AppSettings>> _readers = [];

    // While the controls are being filled, their change events aren't from the user.
    private bool _isRefreshing;

    public SettingsWindow(SettingsService settings, Func<IReadOnlyList<MonitorInfo>> monitors, IWeatherClient weather)
    {
        InitializeComponent();

        _settings = settings;
        _monitors = monitors;
        VersionRow.Title = AppInfo.NameAndVersion;

        Bind(LanguageBox, s => s.Language, (s, value) => s.Language = value);
        Bind(StartupToggle, s => s.StartWithWindows, (s, value) => s.StartWithWindows = value);
        Bind(StartMenuToggle, s => s.ShowInStartMenu, (s, value) => s.ShowInStartMenu = value);
        Bind(FullscreenBox, s => s.FullscreenMode, (s, value) => s.FullscreenMode = value);
        BindMonitors();

        Bind(SizeSlider, s => s.IslandSize, (s, value) => s.IslandSize = value);
        Bind(MarginSlider, s => s.TopMargin, (s, value) => s.TopMargin = value);
        Bind(BounceBox, s => s.Bounce, (s, value) => s.Bounce = value);
        Bind(SpeedBox, s => s.Speed, (s, value) => s.Speed = value);

        Bind(ExpandSlider, s => s.ExpandDelay, (s, value) => s.ExpandDelay = value);
        Bind(CollapseSlider, s => s.CollapseDelay, (s, value) => s.CollapseDelay = value);
        Bind(WheelToggle, s => s.WheelChangesVolume, (s, value) => s.WheelChangesVolume = value);
        Bind(StepSlider, s => s.VolumeStep, (s, value) => s.VolumeStep = value);
        Bind(ClickToggle, s => s.ClickOpensApp, (s, value) => s.ClickOpensApp = value);
        Bind(HidePausedBox, s => s.HidePausedMusic, (s, value) => s.HidePausedMusic = value);

        Bind(MusicToggle, s => s.MusicEnabled, (s, value) => s.MusicEnabled = value);
        Bind(VolumeToggle, s => s.VolumeEnabled, (s, value) => s.VolumeEnabled = value);
        Bind(MicrophoneToggle, s => s.MicrophoneEnabled, (s, value) => s.MicrophoneEnabled = value);
        Bind(HeadphonesToggle, s => s.HeadphonesEnabled, (s, value) => s.HeadphonesEnabled = value);
        Bind(TimersToggle, s => s.TimersEnabled, (s, value) => s.TimersEnabled = value);
        Bind(ShelfToggle, s => s.ShelfEnabled, (s, value) => s.ShelfEnabled = value);
        Bind(ShelfRemoveToggle, s => s.ShelfRemoveAfterDrag, (s, value) => s.ShelfRemoveAfterDrag = value);

        Bind(WeatherToggle, s => s.WeatherEnabled, (s, value) => s.WeatherEnabled = value);
        Bind(RainToggle, s => s.RainAlertEnabled, (s, value) => s.RainAlertEnabled = value);
        Bind(TemperatureToggle, s => s.ShowTemperature, (s, value) => s.ShowTemperature = value);

        _readers.Add(FillControlCenter);
        Bind(GameAutoToggle, s => s.GameModeAutomatic, (s, value) => s.GameModeAutomatic = value);
        Bind(GameBoostToggle, s => s.GameModeBoostsPower, (s, value) => s.GameModeBoostsPower = value);
        Bind(GameQuietToggle, s => s.GameModeSilencesNotices, (s, value) => s.GameModeSilencesNotices = value);
        _readers.Add(s =>
        {
            // While typing, what was written isn't replaced.
            if (!ExclusionsBox.IsKeyboardFocusWithin)
                ExclusionsBox.Text = string.Join(Environment.NewLine, s.GameModeExclusions);
        });
        CityBox.Search = weather.SearchCitiesAsync;
        CityBox.CityChanged += () => Write(s => s.WeatherCity = CityBox.City);
        _readers.Add(s => CityBox.City = s.WeatherCity);

        // What depends on another setting.
        _readers.Add(s =>
        {
            ShowResetConfirmation(ResetConfirmation.IsVisible);
            WheelRow.IsEnabled = s.VolumeEnabled;
            WheelRow.Description = s.VolumeEnabled ? null : Localizer.Current.Get("WheelNeedsVolume");
            StepRow.IsEnabled = s is { VolumeEnabled: true, WheelChangesVolume: true };
            ShelfRemoveRow.IsEnabled = s.ShelfEnabled;
            HidePausedRow.IsEnabled = s.MusicEnabled;
            CityRow.IsEnabled = RainRow.IsEnabled = TemperatureRow.IsEnabled = s.WeatherEnabled;

            bool hasGameMode = s.ControlCenterButtons.Contains(ControlCenterButton.GameMode);
            GameModeNote.Visibility = hasGameMode ? Visibility.Collapsed : Visibility.Visible;
            GameAutoRow.IsEnabled = GameBoostRow.IsEnabled = GameQuietRow.IsEnabled = hasGameMode;
            GameExclusionsRow.IsEnabled = ExclusionsBox.IsEnabled = hasGameMode && s.GameModeAutomatic;
        });

        Navigation.SelectedIndex = 0;
        _settings.Changed += Refresh;
        Refresh();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // In software: with the GPU, Windows holds on to about 30 MB after closing it.
        ((HwndSource)PresentationSource.FromVisual(this)).CompositionTarget.RenderMode = RenderMode.SoftwareOnly;

        // Without Mica, the dark gray background of the XAML remains.
        WindowBackdrop.TryApply(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        // Otherwise the settings would keep it in memory.
        _settings.Changed -= Refresh;
        base.OnClosed(e);
    }

    private void Refresh()
    {
        _isRefreshing = true;

        foreach (Action<AppSettings> read in _readers)
            read(_settings.Current);

        _isRefreshing = false;
    }

    private void Write(Action<AppSettings> change)
    {
        if (!_isRefreshing)
            _settings.Update(change);
    }

    private void Bind(CheckBox toggle, Func<AppSettings, bool> read, Action<AppSettings, bool> write)
    {
        _readers.Add(settings => toggle.IsChecked = read(settings));
        toggle.Click += (_, _) => Write(settings => write(settings, toggle.IsChecked == true));
    }

    private void Bind(SliderBox slider, Func<AppSettings, int> read, Action<AppSettings, int> write)
    {
        _readers.Add(settings =>
        {
            slider.Value = read(settings);
            slider.ShowValue();
        });
        slider.ValueChanged += () => Write(settings => write(settings, slider.Value));
    }

    /// <summary>Each option carries its value in Tag.</summary>
    private void Bind<T>(ComboBox box, Func<AppSettings, T> read, Action<AppSettings, T> write) where T : struct, Enum
    {
        _readers.Add(settings => box.SelectedItem = box.Items.Cast<ComboBoxItem>().First(item => read(settings).Equals(item.Tag)));
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedItem is ComboBoxItem { Tag: T value })
                Write(settings => write(settings, value));
        };
    }

    private void BindMonitors()
    {
        _readers.Add(_ => FillMonitors());

        // The monitors can change while the window is open.
        MonitorBox.DropDownOpened += (_, _) => Refresh();
        MonitorBox.SelectionChanged += (_, _) =>
        {
            if (MonitorBox.SelectedItem is MonitorOption option)
                Write(option.ApplyTo);
        };
    }

    private void FillMonitors()
    {
        IReadOnlyList<MonitorOption> options = MonitorOption.List(_settings.Current, _monitors());

        if (MonitorBox.ItemsSource is not IEnumerable<MonitorOption> current || !current.SequenceEqual(options))
            MonitorBox.ItemsSource = options;

        MonitorBox.SelectedItem = options.First(option => option.IsChosen);
    }

    /// <summary>One row per button: the ones that appear first, in their order, and then the hidden ones.</summary>
    private void FillControlCenter(AppSettings settings)
    {
        List<ControlCenterButton> shown = settings.ControlCenterButtons;
        IEnumerable<ControlCenterButton> all = shown.Concat(Enum.GetValues<ControlCenterButton>().Except(shown));

        ControlCenterRows.Children.Clear();

        foreach (ControlCenterButton button in all)
        {
            int index = shown.IndexOf(button);
            var toggle = new CheckBox { IsChecked = index >= 0, Margin = new Thickness(12, 0, 0, 0) };
            toggle.Click += (_, _) => Write(s =>
            {
                s.ControlCenterButtons.Remove(button);

                if (toggle.IsChecked == true)
                    s.ControlCenterButtons.Add(button);
            });

            var row = new SettingRow
            {
                Title = ControlCenterActivity.Name(button),
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        MoveButton("\uE70E", "MoveUp", button, -1, index > 0),
                        MoveButton("\uE70D", "MoveDown", button, 1, index >= 0 && index < shown.Count - 1),
                        toggle,
                    },
                },
            };
            System.Windows.Automation.AutomationProperties.SetName(toggle, row.Title);
            ControlCenterRows.Children.Add(row);
        }
    }

    private Button MoveButton(string glyph, string nameKey, ControlCenterButton button, int offset, bool isEnabled)
    {
        var move = new Button
        {
            Style = (Style)FindResource("PlainButton"),
            Content = glyph,
            FontFamily = (System.Windows.Media.FontFamily)FindResource("Icons"),
            FontSize = 12,
            Width = 36,
            Margin = new Thickness(4, 0, 0, 0),
            IsEnabled = isEnabled,
        };
        System.Windows.Automation.AutomationProperties.SetName(move, $"{Localizer.Current.Get(nameKey)}: {ControlCenterActivity.Name(button)}");
        move.Click += (_, _) => Write(s =>
        {
            int index = s.ControlCenterButtons.IndexOf(button);
            int target = index + offset;

            if (index < 0 || target < 0 || target >= s.ControlCenterButtons.Count)
                return;

            (s.ControlCenterButtons[index], s.ControlCenterButtons[target]) = (s.ControlCenterButtons[target], s.ControlCenterButtons[index]);
        });
        return move;
    }

    private void ExclusionsBox_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        List<string> names = ExclusionsBox.Text.Split('\n').Select(line => line.Trim()).ToList();
        Write(s => s.GameModeExclusions = names);
        Refresh();
    }

    private void RestoreExclusionsButton_Click(object sender, RoutedEventArgs e)
    {
        Write(s => s.GameModeExclusions = [.. GameRules.DefaultExclusions]);
        Refresh();
    }

    private void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        for (int i = 0; i < Sections.Children.Count; i++)
            Sections.Children[i].Visibility = i == Navigation.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;

        Scroller.ScrollToTop();
        ShowResetConfirmation(false);
    }

    private void ShowResetConfirmation(bool isVisible)
    {
        ResetRow.Description = Localizer.Current.Get(isVisible ? "RestoreWarning" : "RestoreDescription");
        ResetButton.Visibility = isVisible ? Visibility.Collapsed : Visibility.Visible;
        ResetConfirmation.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        ShowResetConfirmation(true);

        // So that one Enter too many doesn't restore.
        CancelResetButton.Focus();
    }

    private void CancelResetButton_Click(object sender, RoutedEventArgs e) => ShowResetConfirmation(false);

    private void ConfirmResetButton_Click(object sender, RoutedEventArgs e)
    {
        ShowResetConfirmation(false);
        _settings.Update(settings => settings.Reset());
    }

    private void RepositoryButton_Click(object sender, RoutedEventArgs e) => AppInfo.OpenRepository();

    private void WeatherSiteButton_Click(object sender, RoutedEventArgs e) => AppInfo.OpenWeatherSite();

    private void LogsButton_Click(object sender, RoutedEventArgs e) => AppInfo.OpenLogs();

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
}
