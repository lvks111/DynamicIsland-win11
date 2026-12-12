using System.Windows;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Aviso temporal al cambiar el volumen.</summary>
public sealed class VolumeActivity : IIslandActivity
{
    private const int WheelNotch = 120;

    private readonly IVolumeControl _volume;
    private int _pendingWheel;

    public VolumeActivity(IVolumeControl volume)
    {
        _volume = volume;
        _volume.Changed += (_, _) =>
        {
            IsActive = true;
            Changed?.Invoke(this, EventArgs.Empty);
        };
    }

    public string Id => "volume";
    public int Priority => 1000;

    /// <summary>Solo desde el primer cambio, para no aparecer al abrir la app.</summary>
    public bool IsActive { get; private set; }

    public bool IsTransient => true;
    public bool ShowsOverFullscreen => true;
    public TimeSpan Duration => IslandMetrics.VolumeDuration;
    public IslandShape CompactShape => IslandMetrics.Volume;
    public IslandShape ExpandedShape => IslandMetrics.Volume;

    /// <summary>Lo que cambia con cada paso de la rueda, en porcentaje.</summary>
    public int Step { get; set; } = 2;

    /// <summary>De 0 a 100.</summary>
    public int Level => _volume.Level;

    public bool IsMuted => _volume.IsMuted;

    public event EventHandler? Changed;

    public FrameworkElement CreateCompactView() => new VolumeView(this);
    public FrameworkElement CreateExpandedView() => new VolumeView(this);
    public FrameworkElement CreateBubbleView() => new VolumeView(this);
    public FrameworkElement CreateRowView() => new VolumeView(this);

    /// <param name="wheelDelta">Los touchpads envían fracciones de paso: se van sumando.</param>
    public void Scroll(int wheelDelta)
    {
        _pendingWheel += wheelDelta;
        int notches = _pendingWheel / WheelNotch;
        _pendingWheel -= notches * WheelNotch;

        if (notches != 0)
            _volume.ChangeBy(notches * Step);
    }

    public void ToggleMute() => _volume.ToggleMute();
}
