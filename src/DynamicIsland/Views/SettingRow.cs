using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace DynamicIsland.Views;

/// <summary>Row of the settings window: title and description on the left, and the control on the right.</summary>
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

        // These controls have no text of their own: a screen reader says the title of their row.
        DependencyObject? control = Content switch
        {
            SliderBox slider => slider.Bar,
            CityBox city => city.Box,
            _ => Content as DependencyObject,
        };

        if (control is not (null or Button or Panel))
            BindingOperations.SetBinding(control, AutomationProperties.NameProperty, new Binding(nameof(Title)) { Source = this });
    }
}
