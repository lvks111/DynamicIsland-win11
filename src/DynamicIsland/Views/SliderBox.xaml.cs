using System.Windows;
using System.Windows.Controls;

namespace DynamicIsland.Views;

/// <summary>Slider de números enteros con su valor escrito al lado.</summary>
public partial class SliderBox : UserControl
{
    private string _unit = "";

    public SliderBox() => InitializeComponent();

    public int Minimum
    {
        get => (int)Bar.Minimum;
        set => Bar.Minimum = value;
    }

    public int Maximum
    {
        get => (int)Bar.Maximum;
        set => Bar.Maximum = value;
    }

    /// <summary>Cuánto cambia con cada paso, también con las flechas del teclado.</summary>
    public int Step
    {
        get => (int)Bar.TickFrequency;
        set
        {
            Bar.TickFrequency = value;
            Bar.SmallChange = value;
            Bar.LargeChange = value;
        }
    }

    /// <summary>Lo que se escribe después del número.</summary>
    public string Unit
    {
        get => _unit;
        set
        {
            _unit = value;
            ShowValue();
        }
    }

    public int Value
    {
        get => (int)Math.Round(Bar.Value);
        set => Bar.Value = value;
    }

    public event Action? ValueChanged;

    private void ShowValue() => ValueText.Text = $"{Value} {_unit}";

    private void Bar_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        ShowValue();
        ValueChanged?.Invoke();
    }
}
