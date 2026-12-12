using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class TimerCompactView : UserControl, IIslandView
{
    private readonly TimerActivity _timer;
    private bool _isShown;

    public TimerCompactView(TimerActivity timer)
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

        if (animate)
            Ring.AnimateTo(_timer.Progress);
        else
            Ring.Progress = _timer.Progress;
    }
}
