using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

/// <summary>Elige entre cronómetro y temporizador, y luego los minutos.</summary>
public partial class LauncherView : UserControl, IIslandView
{
    private const int WheelNotch = 120;
    private const int MinMinutes = 1;
    private const int MaxMinutes = 180;

    private readonly LauncherActivity _launcher;
    private int _customMinutes = 15;
    private int _pendingWheel;
    private bool _isChoosingMinutes;

    public LauncherView(LauncherActivity launcher)
    {
        InitializeComponent();

        _launcher = launcher;
        CustomButton.Content = _customMinutes;
        ShowPage(chooseMinutes: false, TimeSpan.Zero);
    }

    public bool IsShown
    {
        set
        {
            // Siempre se abre en la primera página.
            if (value)
                ShowPage(chooseMinutes: false, TimeSpan.Zero);
        }
    }

    private void ShowPage(bool chooseMinutes, TimeSpan fade)
    {
        _isChoosingMinutes = chooseMinutes;

        MenuPage.IsHitTestVisible = !chooseMinutes;
        MenuPage.BeginAnimation(OpacityProperty, new DoubleAnimation(chooseMinutes ? 0 : 1, fade));

        PresetPage.IsHitTestVisible = chooseMinutes;
        PresetPage.BeginAnimation(OpacityProperty, new DoubleAnimation(chooseMinutes ? 1 : 0, fade));
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (!_isChoosingMinutes)
            return;

        // Aquí la rueda ajusta los minutos, no el volumen.
        e.Handled = true;

        _pendingWheel += e.Delta;
        int notches = _pendingWheel / WheelNotch;
        _pendingWheel -= notches * WheelNotch;

        _customMinutes = Math.Clamp(_customMinutes + notches, MinMinutes, MaxMinutes);
        CustomButton.Content = _customMinutes;
    }

    private void StopwatchButton_Click(object sender, RoutedEventArgs e) => _launcher.StartStopwatch();

    private void TimerButton_Click(object sender, RoutedEventArgs e) =>
        ShowPage(chooseMinutes: true, IslandMetrics.CrossfadeDuration);

    private void PresetButton_Click(object sender, RoutedEventArgs e) =>
        _launcher.StartTimer(int.Parse((string)((FrameworkElement)sender).Tag));

    private void CustomButton_Click(object sender, RoutedEventArgs e) => _launcher.StartTimer(_customMinutes);
}
