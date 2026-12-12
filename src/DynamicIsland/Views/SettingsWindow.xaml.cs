using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using DynamicIsland.Native;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Ventana de ajustes. Cada cambio se aplica al instante, y refleja los que se hacen desde la bandeja.</summary>
public partial class SettingsWindow : Window
{
    private const string ResetDescription = "No borra lo que hay en la bandeja de archivos.";
    private const string ResetWarning = "¿Restaurar todos los ajustes? También se desactiva Iniciar con Windows.";

    private readonly SettingsService _settings;
    private readonly Func<IReadOnlyList<MonitorInfo>> _monitors;

    // Cada una lleva un ajuste a su control.
    private readonly List<Action<AppSettings>> _readers = [];

    // Mientras se llenan los controles, sus avisos de cambio no son del usuario.
    private bool _isRefreshing;

    public SettingsWindow(SettingsService settings, Func<IReadOnlyList<MonitorInfo>> monitors, IWeatherClient weather)
    {
        InitializeComponent();

        _settings = settings;
        _monitors = monitors;
        VersionRow.Title = AppInfo.NameAndVersion;

        Bind(StartupToggle, s => s.StartWithWindows, (s, value) => s.StartWithWindows = value);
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
        CityBox.Search = weather.SearchCitiesAsync;
        CityBox.CityChanged += () => Write(s => s.WeatherCity = CityBox.City);
        _readers.Add(s => CityBox.City = s.WeatherCity);

        // Lo que depende de otro ajuste.
        _readers.Add(s =>
        {
            WheelRow.IsEnabled = s.VolumeEnabled;
            WheelRow.Description = s.VolumeEnabled ? null : "Necesita la actividad Volumen.";
            StepRow.IsEnabled = s is { VolumeEnabled: true, WheelChangesVolume: true };
            ShelfRemoveRow.IsEnabled = s.ShelfEnabled;
            CityRow.IsEnabled = RainRow.IsEnabled = TemperatureRow.IsEnabled = s.WeatherEnabled;
        });

        Navigation.SelectedIndex = 0;
        _settings.Changed += Refresh;
        Refresh();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Por software: con la GPU, Windows retiene unos 30 MB después de cerrarla.
        ((HwndSource)PresentationSource.FromVisual(this)).CompositionTarget.RenderMode = RenderMode.SoftwareOnly;

        // Sin Mica, queda el fondo gris oscuro del XAML.
        WindowBackdrop.TryApply(this);
    }

    protected override void OnClosed(EventArgs e)
    {
        // Si no, los ajustes la mantendrían en memoria.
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
        _readers.Add(settings => slider.Value = read(settings));
        slider.ValueChanged += () => Write(settings => write(settings, slider.Value));
    }

    /// <summary>Cada opción lleva su valor en Tag.</summary>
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

        // Los monitores pueden cambiar con la ventana abierta.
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

    private void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        for (int i = 0; i < Sections.Children.Count; i++)
            Sections.Children[i].Visibility = i == Navigation.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;

        Scroller.ScrollToTop();
        ShowResetConfirmation(false);
    }

    private void ShowResetConfirmation(bool isVisible)
    {
        ResetRow.Description = isVisible ? ResetWarning : ResetDescription;
        ResetButton.Visibility = isVisible ? Visibility.Collapsed : Visibility.Visible;
        ResetConfirmation.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        ShowResetConfirmation(true);

        // Para que un Enter de más no restaure.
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
