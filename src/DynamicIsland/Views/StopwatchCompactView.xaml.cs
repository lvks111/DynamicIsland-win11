using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class StopwatchCompactView : UserControl
{
    public StopwatchCompactView(StopwatchActivity stopwatch)
    {
        InitializeComponent();

        stopwatch.Changed += (_, _) => Update();
        stopwatch.Ticked += (_, _) => Update();
        Update();

        void Update()
        {
            // Al cerrarse, conserva el tiempo mientras se desvanece.
            if (stopwatch.IsActive)
                Time.Text = stopwatch.Text;
        }
    }
}
