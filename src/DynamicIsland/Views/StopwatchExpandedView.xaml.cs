using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class StopwatchExpandedView : UserControl
{
    private readonly StopwatchActivity _stopwatch;

    public StopwatchExpandedView(StopwatchActivity stopwatch)
    {
        InitializeComponent();

        _stopwatch = stopwatch;
        _stopwatch.Changed += (_, _) => Update();
        _stopwatch.Ticked += (_, _) => Update();
        Update();
    }

    private void Update()
    {
        // Al cerrarse, conserva el tiempo mientras se desvanece.
        if (!_stopwatch.IsActive)
            return;

        Time.Text = _stopwatch.Text;
        PauseGlyph.Text = _stopwatch.IsRunning ? Glyphs.Pause : Glyphs.Play;
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e) => _stopwatch.TogglePause();

    private void ResetButton_Click(object sender, RoutedEventArgs e) => _stopwatch.Reset();
}
