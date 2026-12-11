using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class TimerBubbleView : UserControl
{
    public TimerBubbleView(TimerActivity timer)
    {
        InitializeComponent();

        timer.Changed += (_, _) => Update();
        timer.Ticked += (_, _) => Update();
        Update();

        void Update()
        {
            if (timer.IsActive)
                Ring.Progress = timer.Progress;
        }
    }
}
