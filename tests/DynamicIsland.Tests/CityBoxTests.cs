using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DynamicIsland.Models;
using DynamicIsland.Views;

namespace DynamicIsland.Tests;

/// <summary>They use the real control, in a window outside the screen that never becomes the active one.</summary>
public class CityBoxTests
{
    private static readonly WeatherCity LongCity =
        new("Santiago de Chile", "Región Metropolitana de Santiago de Chile", "Chile", -33.45694, -70.64827);

    [Fact]
    public void Clicking_the_chosen_city_selects_all_of_it_again() => Run((city, box) =>
    {
        box.Focus();
        box.Select(5, 0);

        Assert.True(Click(box));
        Assert.Equal(box.Text, box.SelectedText);
    });

    [Fact]
    public void Clicking_while_typing_lets_the_caret_move() => Run((city, box) =>
    {
        box.Focus();
        box.Text = "Valpa";

        Assert.False(Click(box));
        Assert.Equal("", box.SelectedText);
    });

    [Fact]
    public void A_long_name_shows_its_beginning() => Run((city, box) =>
    {
        city.City = LongCity;
        box.Focus();
        Settle();

        Assert.Equal(LongCity.FullName, box.SelectedText);
        Assert.True(box.ExtentWidth > box.ViewportWidth);
        Assert.Equal(0, box.HorizontalOffset);
    });

    [Fact]
    public void A_screen_reader_says_only_the_name_of_the_city() =>
        Assert.Equal("Santiago, Región Metropolitana, Chile", WeatherCity.Default.ToString());

    private static bool Click(TextBox box)
    {
        var click = new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left)
        {
            RoutedEvent = UIElement.PreviewMouseLeftButtonDownEvent,
        };
        box.RaiseEvent(click);
        return click.Handled;
    }

    private static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);

    private static void Run(Action<CityBox, TextBox> test)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                // Outside an application, WPF doesn't know where the XAML resources are.
                Application.ResourceAssembly ??= typeof(CityBox).Assembly;

                var city = new CityBox();
                var window = new Window
                {
                    Content = city,
                    Left = -32000,
                    Top = -32000,
                    Width = 300,
                    Height = 60,
                    WindowStyle = WindowStyle.None,
                    ResizeMode = ResizeMode.NoResize,
                    ShowActivated = false,
                    ShowInTaskbar = false,
                };
                window.Show();
                Settle();

                test(city, (TextBox)city.FindName("Box"));
                window.Close();
            }
            catch (Exception ex)
            {
                failure = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        failure?.Throw();
    }
}
