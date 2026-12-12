using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace DynamicIsland.Views;

/// <summary>Fila de la ventana de ajustes: título y descripción a la izquierda, y el control a la derecha.</summary>
public sealed class SettingRow : ContentControl
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(SettingRow), new PropertyMetadata(""));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingRow));

    public SettingRow() => Focusable = false;

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);

        // Estos controles no tienen texto propio: un lector de pantalla dice el título de su fila.
        DependencyObject? control = Content switch
        {
            SliderBox slider => slider.Bar,
            CityBox city => city.Box,
            _ => Content as DependencyObject,
        };

        if (control is not (null or Button or Panel))
            AutomationProperties.SetName(control, Title);
    }
}
