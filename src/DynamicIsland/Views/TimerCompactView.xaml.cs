using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class TimerCompactView : UserControl
{
    public TimerCompactView(TimerActivity timer)
    {
        InitializeComponent();

        timer.Changed += (_, _) => Update();
        timer.Ticked += (_, _) => Update();
        Update();

        void Update()
        {
            // Al cerrarse, conserva el tiempo mientras se desvanece.
            if (!timer.IsActive)
                return;

            Time.Text = timer.Text;
            Ring.Progress = timer.Progress;
        }
    }
}
