using System.Windows;
using System.Windows.Controls;
using DynamicIsland.Activities;
using DynamicIsland.Animation;

namespace DynamicIsland.Views;

/// <summary>Parlante y barra de volumen.</summary>
public partial class VolumeView : UserControl
{
    private const string MutedGlyph = "\uE74F";
    private const string LowGlyph = "\uE993";
    private const string MediumGlyph = "\uE994";
    private const string HighGlyph = "\uE995";

    private readonly VolumeActivity _volume;
    private readonly Spring _fill;
    private readonly SpringRunner _runner;

    public VolumeView(VolumeActivity volume)
    {
        InitializeComponent();

        _volume = volume;
        _fill = new Spring(FillPercent);
        _runner = new SpringRunner(ApplyFill, _fill);

        Speaker.Text = GetGlyph();
        ApplyFill();

        _volume.Changed += (_, _) => Update();
    }

    private int FillPercent => _volume.IsMuted ? 0 : _volume.Level;

    private void Update()
    {
        Speaker.Text = GetGlyph();
        _fill.Target = FillPercent;
        _runner.Start();
    }

    private string GetGlyph() => FillPercent switch
    {
        0 => MutedGlyph,
        <= 33 => LowGlyph,
        <= 66 => MediumGlyph,
        _ => HighGlyph,
    };

    private void ApplyFill()
    {
        // El rebote puede pasarse un poco de los extremos.
        double percent = Math.Clamp(_fill.Value, 0, 100);
        FilledColumn.Width = new GridLength(percent, GridUnitType.Star);
        EmptyColumn.Width = new GridLength(100 - percent, GridUnitType.Star);
    }
}
