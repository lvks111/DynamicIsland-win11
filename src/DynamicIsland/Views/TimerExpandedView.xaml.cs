using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class TimerExpandedView : UserControl, IIslandView
{
    private readonly TimerActivity _timer;
    private bool _isShown;

    public TimerExpandedView(TimerActivity timer)
    {
        InitializeComponent();

        _timer = timer;
        _timer.Changed += (_, _) => Update(animate: true);
        _timer.Ticked += (_, _) => Update(animate: true);
    }

    public bool IsShown
    {
        set
        {
            _isShown = value;
            Update(animate: false);
        }
    }

    private void Update(bool animate)
    {
        // When hidden it costs nothing. And when it closes, it keeps the time while it fades out.
        if (!_isShown || !_timer.IsActive)
            return;

        Time.Text = _timer.Text;
        PauseGlyph.Text = _timer.IsRunning ? Glyphs.Pause : Glyphs.Play;

        if (animate)
            Ring.AnimateTo(_timer.Progress);
        else
            Ring.Progress = _timer.Progress;
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e) => _timer.TogglePause();

    private void AddMinuteButton_Click(object sender, RoutedEventArgs e) => _timer.AddMinute();

    private void CancelButton_Click(object sender, RoutedEventArgs e) => _timer.Cancel();
}
