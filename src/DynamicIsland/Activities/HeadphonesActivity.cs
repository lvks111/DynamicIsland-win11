using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Avisos de los audífonos: se conectaron, se desconectaron o les queda poca batería.</summary>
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

    /// <summary>Solo desde el primer aviso.</summary>
    public bool IsActive => Device is not null;

    public bool IsTransient => true;
    public TimeSpan Duration => IsDisconnected ? IslandMetrics.HeadphonesDisconnectedDuration : IslandMetrics.HeadphonesDuration;

    /// <summary>Uno solo, y solo si queda poca batería.</summary>
    public int PulsesOnShow => _notice == HeadphonesChange.Battery ? 1 : 0;

    public IslandShape CompactShape => IslandMetrics.Headphones;
    public IslandShape ExpandedShape => IslandMetrics.Headphones;

    /// <summary>El dispositivo del último aviso, con su batería al día.</summary>
    public Headphones? Device { get; private set; }

    public bool IsJustConnected => _notice == HeadphonesChange.Connected;

    public bool IsDisconnected => _notice == HeadphonesChange.Disconnected;

    /// <summary>El último que se conectó y sigue conectado; null si no hay.</summary>
    public Headphones? Current => _source.Connected.LastOrDefault();

    /// <summary>Hay un aviso que mostrar.</summary>
    public event EventHandler? Changed;

    /// <summary>Cambió Device o Current, haya aviso o no.</summary>
    public event EventHandler? Updated;

    /// <summary>Olvida todo y quita el aviso: la fuente se detuvo.</summary>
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
        bool isNotice = isRunningLow || change is HeadphonesChange.Connected or HeadphonesChange.Disconnected;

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
            // La próxima conexión parte de cero: su aviso ya muestra cuánto queda.
            _watches.Remove(device.Id);
            return false;
        }

        if (!_watches.TryGetValue(device.Id, out LowBatteryWatch? watch))
            _watches[device.Id] = watch = new LowBatteryWatch();

        return device.Battery is { } level && watch.Update(level);
    }
}
