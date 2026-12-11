using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class TimerExpandedView : UserControl
{
    private readonly TimerActivity _timer;

    public TimerExpandedView(TimerActivity timer)
    {
        InitializeComponent();

        _timer = timer;
        _timer.Changed += (_, _) => Update();
        _timer.Ticked += (_, _) => Update();
        Update();
    }

    private void Update()
    {
        // Al cerrarse, conserva el tiempo mientras se desvanece.
        if (!_timer.IsActive)
            return;

        Time.Text = _timer.Text;
        Ring.Progress = _timer.Progress;
        PauseGlyph.Text = _timer.IsRunning ? Glyphs.Pause : Glyphs.Play;
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e) => _timer.TogglePause();

    private void AddMinuteButton_Click(object sender, RoutedEventArgs e) => _timer.AddMinute();

    private void CancelButton_Click(object sender, RoutedEventArgs e) => _timer.Cancel();
}
