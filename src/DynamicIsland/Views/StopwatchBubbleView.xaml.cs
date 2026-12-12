using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Just the minutes, or an icon if they don't fit.</summary>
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

            Minutes.Text = Localizer.Current.Format("ShortMinutes", minutes);
            Minutes.Visibility = fits ? Visibility.Visible : Visibility.Collapsed;
            Icon.Visibility = fits ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
