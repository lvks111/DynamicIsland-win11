using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using DynamicIsland.Activities;
using DynamicIsland.Animation;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Nombre de los audífonos y anillo de batería, que se llena al aparecer.</summary>
public partial class HeadphonesView : UserControl, IIslandView
{
    private const double DisconnectedOpacity = 0.5;
    private const double NameSize = 14;
    private const double NameSizeWithParts = 13;

    private static readonly FontFamily GlyphFont = new("Segoe Fluent Icons, Segoe MDL2 Assets");

    private static readonly Brush ChargingBrush = new SolidColorBrush(BatteryLevels.Green);

    private readonly HeadphonesActivity _headphones;
    private readonly Spring _fill = new(0, response: 0.7);
    private readonly SpringRunner _runner;
    private bool _isShown;

    public HeadphonesView(HeadphonesActivity headphones)
    {
        InitializeComponent();

        _runner = new SpringRunner(() => Ring.Progress = _fill.Value / 100, _fill);
        _headphones = headphones;
        _headphones.Updated += (_, _) => Update();
        Update();
    }

    public bool IsShown
    {
        set
        {
            if (value == _isShown)
                return;

            _isShown = value;
            _runner.Stop();

            if (!_isShown)
                return;

            // Cada vez que aparece, se llena desde cero.
            _fill.Target = 0;
            _fill.SnapToTarget();
            Ring.Progress = 0;
            Update();
        }
    }

    private void Update()
    {
        if (_headphones.Device is not { } device)
            return;

        bool isDisconnected = _headphones.IsDisconnected;
        DeviceName.Text = device.Name;
        Row.Opacity = isDisconnected ? DisconnectedOpacity : 1;
        DisconnectedText.Visibility = isDisconnected ? Visibility.Visible : Visibility.Collapsed;
        Battery.Visibility = isDisconnected || device.Battery is null ? Visibility.Collapsed : Visibility.Visible;

        ShowParts(_headphones.IsJustConnected ? device.Parts : null);

        if (isDisconnected || device.Battery is not { } level)
            return;

        Level.Text = $"{level} %";
        Ring.Stroke = new SolidColorBrush(BatteryLevels.GetColor(level));
        Ring.InvalidateVisual();

        if (!_isShown)
            return;

        _fill.Target = level;
        _runner.Start();
    }

    /// <summary>"I 80 % · D 90 % · Estuche 60 %", con un rayo en lo que se está cargando.</summary>
    private void ShowParts(AirPodsBattery? battery)
    {
        Parts.Inlines.Clear();

        if (battery is not null)
        {
            AddPart("I", battery.Left);
            AddPart("D", battery.Right);
            AddPart("Estuche", battery.Case);

            // Con un solo nivel pueden ser de diadema, que no tienen estuche con batería.
            if (battery is { Left: not null, Right: not null, Case: null })
                Parts.Inlines.Add(new Run(" · Estuche —"));
        }

        bool hasParts = Parts.Inlines.Count > 0;
        Parts.Visibility = hasParts ? Visibility.Visible : Visibility.Collapsed;
        DeviceName.FontSize = hasParts ? NameSizeWithParts : NameSize;
    }

    private void AddPart(string name, BatteryPart? part)
    {
        if (part is null)
            return;

        string separator = Parts.Inlines.Count > 0 ? " · " : "";
        Parts.Inlines.Add(new Run($"{separator}{name} {part.Level} %"));

        if (part.IsCharging)
            Parts.Inlines.Add(new Run(Glyphs.Charging) { FontFamily = GlyphFont, FontSize = 9, Foreground = ChargingBrush });
    }
}
