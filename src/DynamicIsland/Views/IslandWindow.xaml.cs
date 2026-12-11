using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using DynamicIsland.Activities;
using DynamicIsland.Animation;
using DynamicIsland.Native;
using DynamicIsland.Services;
using Microsoft.Win32;

namespace DynamicIsland.Views;

/// <summary>Dibuja lo que decide IslandController: anima la forma y cambia el contenido, sin saber de qué se trata.</summary>
public partial class IslandWindow : Window
{
    private enum Slot { Compact, Expanded, Bubble }

    private readonly IslandController _controller;
    private readonly IslandAnimator _animator;
    private readonly DispatcherTimer _hoverTimer = new(DispatcherPriority.Input);
    private readonly DispatcherTimer _shapeTimer = new(DispatcherPriority.Input);
    private readonly Dictionary<(IIslandActivity, Slot), ActivityLayer> _layers = [];
    private IntPtr _handle;
    private bool _isExpanded;
    private ActivityLayer? _pillLayer;
    private ActivityLayer? _bubbleLayer;
    private IslandShape _shape = IslandMetrics.Compact;

    public IslandWindow(IslandController controller)
    {
        InitializeComponent();

        _animator = new IslandAnimator(Pill, ContentClip, BubbleScale, BubbleOffset, _shape);
        _hoverTimer.Tick += OnHoverTimerTick;
        _shapeTimer.Tick += OnShapeTimerTick;

        _controller = controller;
        _controller.Changed += (_, _) => UpdateIsland();
        UpdateIsland();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _handle = new WindowInteropHelper(this).Handle;
        Win32.AddExtendedStyles(_handle, Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
        HwndSource.FromHwnd(_handle).AddHook(WndProc);

        Reposition();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
    }

    /// <summary>Impide que un clic en los controles le quite el foco a la ventana activa.</summary>
    private IntPtr WndProc(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message != Win32.WM_MOUSEACTIVATE)
            return IntPtr.Zero;

        handled = true;
        return Win32.MA_NOACTIVATE;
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
        _shapeTimer.Stop();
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

    private void Island_MouseEnter(object sender, MouseEventArgs e) => ScheduleHover(expand: true);

    private void Island_MouseLeave(object sender, MouseEventArgs e) => ScheduleHover(expand: false);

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
        UpdateIsland();
    }

    private void UpdateIsland()
    {
        UpdatePill();
        UpdateBubble();
    }

    private void UpdatePill()
    {
        ActivityLayer? layer = null;
        IslandShape shape = _isExpanded ? IslandMetrics.Expanded : IslandMetrics.Compact;

        if (_controller.Main is { } activity)
        {
            // Se preparan ambas, para que la primera expansión no se trabe creando la vista.
            ActivityLayer compact = GetLayer(activity, Slot.Compact);
            ActivityLayer expanded = GetLayer(activity, Slot.Expanded);

            layer = _isExpanded ? expanded : compact;
            shape = _isExpanded ? activity.ExpandedShape : activity.CompactShape;
        }

        if (layer == _pillLayer && shape == _shape)
            return;

        // Al contraerse, la forma espera a que el contenido termine de desaparecer.
        bool isShrinking = shape.Width < _shape.Width || shape.Height < _shape.Height;
        TimeSpan shapeDelay = isShrinking && _pillLayer is not null ? IslandMetrics.ContentFadeOut : TimeSpan.Zero;

        if (layer != _pillLayer)
        {
            _pillLayer?.Hide();
            layer?.Show(shapeDelay + IslandMetrics.ContentDelay);
        }

        _pillLayer = layer;
        _shape = shape;
        MoveShape(shapeDelay);
    }

    private void UpdateBubble()
    {
        // Expandida, la píldora ocupa el lugar de la burbuja: se esconde hasta que se contraiga.
        IIslandActivity? activity = _isExpanded ? null : _controller.Secondary;
        ActivityLayer? layer = activity is null ? null : GetLayer(activity, Slot.Bubble);

        if (layer != _bubbleLayer)
        {
            _bubbleLayer?.Hide();
            layer?.Show(TimeSpan.Zero);
            _bubbleLayer = layer;
        }

        // Si la píldora está por contraerse, la burbuja sale junto con ella.
        if (layer is null || !_shapeTimer.IsEnabled)
            _animator.ShowBubble(layer is not null);
    }

    private ActivityLayer GetLayer(IIslandActivity activity, Slot slot)
    {
        if (!_layers.TryGetValue((activity, slot), out ActivityLayer? layer))
        {
            layer = new ActivityLayer(slot switch
            {
                Slot.Compact => activity.CreateCompactView(),
                Slot.Expanded => activity.CreateExpandedView(),
                _ => activity.CreateBubbleView(),
            });

            (slot == Slot.Bubble ? BubbleContent : PillContent).Children.Add(layer);
            _layers[(activity, slot)] = layer;
        }

        IslandShape shape = slot switch
        {
            Slot.Compact => activity.CompactShape,
            Slot.Expanded => activity.ExpandedShape,
            _ => IslandMetrics.Bubble,
        };
        layer.Width = shape.Width;
        layer.Height = shape.Height;

        return layer;
    }

    private void MoveShape(TimeSpan delay)
    {
        _shapeTimer.Stop();

        if (delay == TimeSpan.Zero)
        {
            _animator.AnimateTo(_shape);
            return;
        }

        _shapeTimer.Interval = delay;
        _shapeTimer.Start();
    }

    private void OnShapeTimerTick(object? sender, EventArgs e)
    {
        _shapeTimer.Stop();
        _animator.AnimateTo(_shape);
        _animator.ShowBubble(_bubbleLayer is not null);
    }
}
