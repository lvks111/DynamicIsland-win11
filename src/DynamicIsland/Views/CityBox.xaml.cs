using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Buscador de ciudades: se escribe, y se elige una de las sugerencias.</summary>
public partial class CityBox : UserControl
{
    // Espera a que se deje de escribir, para no hacer una petición por letra.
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

    /// <summary>Busca en internet. Sin ella, no hay sugerencias.</summary>
    public Func<string, CancellationToken, Task<IReadOnlyList<WeatherCity>>>? Search { get; set; }

    public WeatherCity City
    {
        get => _city;
        set
        {
            // Otro ajuste cambió: no hay que borrar lo que se está escribiendo.
            if (value == _city)
                return;

            _city = value;
            ShowCity();
        }
    }

    /// <summary>Se eligió otra ciudad.</summary>
    public event Action? CityChanged;

    private void ShowCity()
    {
        Cancel();
        _isSettingText = true;
        Box.Text = _city.FullName;
        Box.ToolTip = _city.FullName;
        _isSettingText = false;
    }

    /// <summary>Cierra las sugerencias y olvida la búsqueda en curso.</summary>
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
        Box.SelectAll();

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
        string message = "Sin resultados";

        try
        {
            cities = await Search(text, request.Token);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo buscar la ciudad: {ex.Message}");
            message = "No se pudo buscar. Revisa tu conexión.";
        }

        // Mientras tanto se siguió escribiendo, o se salió del cuadro.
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
                Box.SelectAll();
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

    // Al entrar queda todo seleccionado: lo normal es escribir otra ciudad, no corregir la que está.
    private void Box_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => Box.SelectAll();

    private void Box_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (Box.IsKeyboardFocusWithin)
            return;

        // Si no, el clic quitaría la selección.
        e.Handled = true;
        Box.Focus();
    }

    // Sin elegir ninguna, vuelve la que estaba.
    private void Box_LostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e) => ShowCity();

    // Las sugerencias no siguen a la ventana.
    private void OnWindowMoved(object? sender, EventArgs e) => Suggestions.IsOpen = false;
}
