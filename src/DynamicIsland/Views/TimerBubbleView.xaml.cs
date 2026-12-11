using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class TimerBubbleView : UserControl, IIslandView
{
    private readonly TimerActivity _timer;
    private bool _isShown;

    public TimerBubbleView(TimerActivity timer)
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
        // Oculta no gasta nada. Y al cerrarse, conserva el tiempo mientras se desvanece.
        if (!_isShown || !_timer.IsActive)
            return;

        if (animate)
            Ring.AnimateTo(_timer.Progress);
        else
            Ring.Progress = _timer.Progress;
    }
}
