using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>City search: type, and choose one of the suggestions.</summary>
public partial class CityBox : UserControl
{
    // Waits until the typing stops, so as not to make one request per letter.
    private static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(300);

    private WeatherCity _city = WeatherCity.Default;
    private Action? _cancelDelay;
    private CancellationTokenSource? _request;
    private bool _isSettingText;

    public CityBox()
    {
        InitializeComponent();

        Loaded += (_, _) => Window.GetWindow(this)!.LocationChanged += OnWindowMoved;
        Unloaded += (_, _) => Cancel();
        ShowCity();
    }

    /// <summary>Searches the internet. Without it, there are no suggestions.</summary>
    public Func<string, CancellationToken, Task<IReadOnlyList<WeatherCity>>>? Search { get; set; }

    public WeatherCity City
    {
        get => _city;
        set
        {
            // Another setting changed: what is being typed must not be erased.
            if (value == _city)
                return;

            _city = value;
            ShowCity();
        }
    }

    /// <summary>Another city was chosen.</summary>
    public event Action? CityChanged;

    private void ShowCity()
    {
        Cancel();
        _isSettingText = true;
        Box.Text = _city.FullName;
        Box.ToolTip = _city.FullName;
        _isSettingText = false;
        Box.ScrollToHome();
    }

    /// <summary>If it doesn't fit, the beginning stays in view: that is where the name of the city is.</summary>
    private void SelectAll()
    {
        Box.SelectAll();

        // The box scrolls to the caret, at the end, a moment later (Background).
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () =>
        {
            if (Box.Text == _city.FullName)
                Box.ScrollToHome();
        });
    }

    /// <summary>Closes the suggestions and forgets the search in progress.</summary>
    private void Cancel()
    {
        _cancelDelay?.Invoke();
        _request?.Cancel();
        _request = null;
        Suggestions.IsOpen = false;
    }

    private void Choose(WeatherCity city)
    {
        bool isOther = city != _city;
        _city = city;
        ShowCity();
        SelectAll();

        if (isOther)
            CityChanged?.Invoke();
    }

    private async Task SearchAsync(string text)
    {
        if (Search is null)
            return;

        var request = new CancellationTokenSource();
        _request = request;
        IReadOnlyList<WeatherCity> cities = [];
        string message = Localizer.Current.Get("NoCities");

        try
        {
            cities = await Search(text, request.Token);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Couldn't search for the city: {ex.Message}");
            message = Localizer.Current.Get("CitySearchFailed");
        }

        // Meanwhile the typing went on, or the box was left.
        if (request != _request)
            return;

        List.ItemsSource = cities;
        List.SelectedIndex = cities.Count > 0 ? 0 : -1;
        List.Visibility = cities.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        Message.Text = message;
        Message.Visibility = cities.Count > 0 ? Visibility.Collapsed : Visibility.Visible;
        Suggestions.IsOpen = true;
    }

    private void Box_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_isSettingText)
            return;

        string text = Box.Text.Trim();
        Cancel();

        if (text.Length >= OpenMeteoClient.MinSearchLength)
            _cancelDelay = UiScheduler.After(SearchDelay, () => _ = SearchAsync(text));
    }

    private void Box_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        bool hasCities = Suggestions.IsOpen && List.Items.Count > 0;

        switch (e.Key)
        {
            case Key.Down when hasCities:
                List.SelectedIndex = Math.Min(List.SelectedIndex + 1, List.Items.Count - 1);
                break;
            case Key.Up when hasCities:
                List.SelectedIndex = Math.Max(List.SelectedIndex - 1, 0);
                break;
            case Key.Enter when hasCities && List.SelectedItem is WeatherCity city:
                Choose(city);
                break;
            case Key.Escape:
                ShowCity();
                SelectAll();
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    private void List_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(List, (DependencyObject)e.OriginalSource) is ListBoxItem { Content: WeatherCity city })
            Choose(city);
    }

    // Everything is selected on entry: usually you want to type another city, not correct this one.
    private void Box_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => SelectAll();

    private void Box_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // With the chosen city still written, a click starts another search, even if the box already had the focus.
        if (Box.IsKeyboardFocusWithin && Box.Text != _city.FullName)
            return;

        // Otherwise the click would remove the selection.
        e.Handled = true;
        Box.Focus();
        SelectAll();
    }

    // If none was chosen, the previous one comes back.
    private void Box_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => ShowCity();

    // The suggestions don't follow the window.
    private void OnWindowMoved(object? sender, EventArgs e) => Suggestions.IsOpen = false;
}
