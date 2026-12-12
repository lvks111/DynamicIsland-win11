using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Slider for whole numbers with its value written next to it.</summary>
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

    /// <summary>How much each step changes it, also with the arrow keys.</summary>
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

    /// <summary>What is written after the number.</summary>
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

    /// <summary>Writes the number in the current language.</summary>
    public void ShowValue() => ValueText.Text = _unit == "%" ? Localizer.Current.FormatPercent(Value) : $"{Value} {_unit}";

    private void Bar_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        ShowValue();
        ValueChanged?.Invoke();
    }
}
