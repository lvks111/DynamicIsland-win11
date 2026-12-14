using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Headphone notices: they connected, disconnected or are running low on battery.</summary>
public sealed class HeadphonesActivity : IIslandActivity
{
    private readonly IHeadphonesSource _source;
    private readonly Dictionary<string, LowBatteryWatch> _watches = [];
    private HeadphonesChange _notice;

    public HeadphonesActivity(IHeadphonesSource source)
    {
        _source = source;
        _source.Changed += OnSourceChanged;
    }

    public string Id => "headphones";
    public int Priority => 900;

    /// <summary>Only from the first notice on.</summary>
    public bool IsActive => Device is not null;

    public bool IsTransient => true;
    public TimeSpan Duration => IsDisconnected ? IslandMetrics.HeadphonesDisconnectedDuration : IslandMetrics.HeadphonesDuration;

    /// <summary>Just one, and only when the battery is low.</summary>
    public int PulsesOnShow => _notice == HeadphonesChange.Battery ? 1 : 0;

    public IslandShape CompactShape => IslandMetrics.Headphones;
    public IslandShape ExpandedShape => IslandMetrics.Headphones;

    /// <summary>The device of the last notice, with its battery up to date.</summary>
    public Headphones? Device { get; private set; }

    public bool IsJustConnected => _notice == HeadphonesChange.Connected;

    public bool IsDisconnected => _notice == HeadphonesChange.Disconnected;

    /// <summary>Without connection notices, for example during a game. The low battery still shows.</summary>
    public bool SilencesConnections { get; set; }

    /// <summary>The last one that connected and still is; null if there is none.</summary>
    public Headphones? Current => _source.Connected.LastOrDefault();

    /// <summary>There is a notice to show.</summary>
    public event EventHandler? Changed;

    /// <summary>Device or Current changed, with or without a notice.</summary>
    public event EventHandler? Updated;

    /// <summary>Forgets everything and removes the notice: the source stopped.</summary>
    public void Clear()
    {
        Device = null;
        _watches.Clear();
        Updated?.Invoke(this, EventArgs.Empty);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public FrameworkElement CreateCompactView() => new HeadphonesView(this);
    public FrameworkElement CreateExpandedView() => new HeadphonesView(this);
    public FrameworkElement CreateBubbleView() => new HeadphonesView(this);

    private void OnSourceChanged(HeadphonesChange change, Headphones device)
    {
        bool isRunningLow = UpdateWatch(change, device);
        bool isNotice = isRunningLow || (!SilencesConnections && change is HeadphonesChange.Connected or HeadphonesChange.Disconnected);

        if (isNotice)
        {
            _notice = change;
            Device = device;
        }
        else if (device.Id == Device?.Id && !IsDisconnected)
        {
            Device = device;
        }

        Updated?.Invoke(this, EventArgs.Empty);

        if (isNotice)
            Changed?.Invoke(this, EventArgs.Empty);
    }

    private bool UpdateWatch(HeadphonesChange change, Headphones device)
    {
        if (change == HeadphonesChange.Disconnected)
        {
            // The next connection starts from scratch: its notice already shows how much is left.
            _watches.Remove(device.Id);
            return false;
        }

        if (!_watches.TryGetValue(device.Id, out LowBatteryWatch? watch))
            _watches[device.Id] = watch = new LowBatteryWatch();

        return device.Battery is { } level && watch.Update(level);
    }
}
