using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using DynamicIsland.Animation;
using DynamicIsland.Native;
using DynamicIsland.Services;
using Microsoft.Win32;

namespace DynamicIsland.Views;

public partial class IslandWindow : Window
{
    private readonly IslandAnimator _animator;
    private readonly DispatcherTimer _hoverTimer = new(DispatcherPriority.Input);
    private IntPtr _handle;
    private bool _isExpanded;

    public IslandWindow()
    {
        InitializeComponent();

        _animator = new IslandAnimator(Pill, IslandMetrics.Compact);
        _hoverTimer.Tick += OnHoverTimerTick;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _handle = new WindowInteropHelper(this).Handle;
        Win32.AddExtendedStyles(_handle, Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);

        Reposition();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        base.OnDpiChanged(oldDpi, newDpi);

        // Diferido: WPF todavía está aplicando el tamaño que sugiere Windows.
        Dispatcher.BeginInvoke(Reposition);
    }

    protected override void OnClosed(EventArgs e)
    {
        // Es un evento estático: sin esto, retendría la ventana en memoria.
        SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
        _handle = IntPtr.Zero;
        _hoverTimer.Stop();
        _animator.Stop();

        base.OnClosed(e);
    }

    private void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Dispatcher.BeginInvoke(Reposition);

    private void Reposition()
    {
        if (_handle != IntPtr.Zero)
            ScreenPositioner.PlaceAtTopCenter(_handle, IslandMetrics.CanvasWidth, IslandMetrics.CanvasHeight);
    }

    private void Pill_MouseEnter(object sender, MouseEventArgs e) => ScheduleHover(expand: true);

    private void Pill_MouseLeave(object sender, MouseEventArgs e) => ScheduleHover(expand: false);

    /// <summary>Programa el cambio de estado y cancela el que estuviera pendiente.</summary>
    private void ScheduleHover(bool expand)
    {
        _hoverTimer.Stop();

        if (expand == _isExpanded)
            return;

        _hoverTimer.Interval = expand ? IslandMetrics.ExpandDelay : IslandMetrics.CollapseDelay;
        _hoverTimer.Start();
    }

    private void OnHoverTimerTick(object? sender, EventArgs e)
    {
        _hoverTimer.Stop();
        _isExpanded = !_isExpanded;
        _animator.AnimateTo(_isExpanded ? IslandMetrics.Expanded : IslandMetrics.Compact);
    }

    // Atajo temporal para cerrar la app.
    private void Pill_MouseRightButtonUp(object sender, MouseButtonEventArgs e) => Close();
}
