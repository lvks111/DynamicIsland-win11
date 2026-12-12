using System.Windows;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Transient notice when the volume changes.</summary>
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

    /// <summary>Only from the first change on, so that it doesn't appear when the app opens.</summary>
    public bool IsActive { get; private set; }

    public bool IsTransient => true;
    public bool ShowsOverFullscreen => true;
    public TimeSpan Duration => IslandMetrics.VolumeDuration;
    public IslandShape CompactShape => IslandMetrics.Volume;
    public IslandShape ExpandedShape => IslandMetrics.Volume;

    /// <summary>How much each wheel step changes it, as a percentage.</summary>
    public int Step { get; set; } = 2;

    /// <summary>From 0 to 100.</summary>
    public int Level => _volume.Level;

    public bool IsMuted => _volume.IsMuted;

    public event EventHandler? Changed;

    public FrameworkElement CreateCompactView() => new VolumeView(this);
    public FrameworkElement CreateExpandedView() => new VolumeView(this);
    public FrameworkElement CreateBubbleView() => new VolumeView(this);
    public FrameworkElement CreateRowView() => new VolumeView(this);

    /// <param name="wheelDelta">Touchpads send fractions of a step: they are added up.</param>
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
