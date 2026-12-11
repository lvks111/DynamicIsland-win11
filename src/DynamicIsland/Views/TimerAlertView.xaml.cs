using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;

namespace DynamicIsland.Views;

public partial class TimerAlertView : UserControl
{
    private readonly TimerAlertActivity _alert;

    public TimerAlertView(TimerAlertActivity alert)
    {
        InitializeComponent();
        _alert = alert;
    }

    private void StopButton_Click(object sender, RoutedEventArgs e) => _alert.Stop();

    private void AddMinuteButton_Click(object sender, RoutedEventArgs e) => _alert.AddMinute();
}
