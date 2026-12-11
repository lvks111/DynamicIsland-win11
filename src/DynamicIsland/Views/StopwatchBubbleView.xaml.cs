using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

/// <summary>Solo los minutos, o un ícono si no caben.</summary>
public partial class StopwatchBubbleView : UserControl
{
    private const int MaxMinutes = 999;

    public StopwatchBubbleView(StopwatchActivity stopwatch)
    {
        InitializeComponent();

        stopwatch.Changed += (_, _) => Update();
        stopwatch.Ticked += (_, _) => Update();
        Update();

        void Update()
        {
            if (!stopwatch.IsActive)
                return;

            int minutes = (int)stopwatch.Elapsed.TotalMinutes;
            bool fits = minutes <= MaxMinutes;

            Minutes.Text = $"{minutes}m";
            Minutes.Visibility = fits ? Visibility.Visible : Visibility.Collapsed;
            Icon.Visibility = fits ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
