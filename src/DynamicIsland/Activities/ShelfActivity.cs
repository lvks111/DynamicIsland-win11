using System.Diagnostics;
using System.Windows;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;

namespace DynamicIsland.Activities;

/// <summary>Bandeja de archivos: lo que se soltó en la isla, a mano para llevarlo a otra app.</summary>
public sealed class ShelfActivity : IIslandActivity
{
    // Tiempo de sobra para que la app que recibió un archivo propio termine de leerlo.
    private static readonly TimeSpan CleanupDelay = TimeSpan.FromMinutes(1);

    private readonly Shelf _shelf;
    private readonly AppSettings _settings;
    private readonly Scheduler _schedule;
    private Action? _cancelCleanup;
    private bool _isEnabled = true;

    public ShelfActivity(Shelf shelf, AppSettings settings, Scheduler schedule)
    {
        _shelf = shelf;
        _settings = settings;
        _schedule = schedule;
        _shelf.Changed += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
    }

    public string Id => "shelf";
    public int Priority => 30;
    public bool IsActive => IsEnabled && _shelf.Items.Count > 0;
    public bool IsTransient => false;
    public TimeSpan Duration => TimeSpan.Zero;
    public IslandShape CompactShape => IslandMetrics.Compact;
    public IslandShape ExpandedShape => IslandMetrics.ShelfExpanded;

    /// <summary>Al desactivarla se oculta, pero conserva lo que tiene.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value)
                return;

            _isEnabled = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Mientras el menú de un elemento está abierto, aunque el mouse esté sobre él y no sobre la isla.</summary>
    public bool KeepsExpanded { get; set; }

    public IReadOnlyList<ShelfItem> Items => _shelf.Items;

    public event EventHandler? Changed;

    public void Remove(ShelfItem item) => _shelf.Remove(item);

    public void Clear() => _shelf.Clear();

    /// <summary>Terminó un arrastre hacia otra app.</summary>
    /// <param name="effect">Lo que hizo la app que lo recibió; None si se canceló.</param>
    public void OnDraggedOut(ShelfItem item, DragDropEffects effect)
    {
        if (!DragOutRules.ShouldRemove(effect, Shelf.Exists(item), _settings.ShelfRemoveAfterDrag))
            return;

        _shelf.Remove(item, keepFile: true);

        _cancelCleanup?.Invoke();
        _cancelCleanup = _schedule(CleanupDelay, _shelf.DeleteOrphans);
    }

    /// <summary>Lo abre con la app predeterminada.</summary>
    public static void Open(ShelfItem item) => Launch(new ProcessStartInfo(item.Value) { UseShellExecute = true });

    public static void ShowInFolder(ShelfItem item) =>
        Launch(new ProcessStartInfo("explorer.exe", $"/select,\"{item.Value}\""));

    public FrameworkElement CreateCompactView() => new ShelfCompactView(this, isBubble: false);
    public FrameworkElement CreateExpandedView() => new ShelfView(this);
    public FrameworkElement CreateBubbleView() => new ShelfCompactView(this, isBubble: true);

    private static void Launch(ProcessStartInfo info)
    {
        try
        {
            using (Process.Start(info))
            {
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            // Sin app predeterminada, o el usuario canceló el permiso de administrador.
            Debug.WriteLine($"No se pudo abrir: {ex.Message}");
        }
    }
}
