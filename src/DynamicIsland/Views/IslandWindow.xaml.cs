using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DynamicIsland.Activities;
using DynamicIsland.Animation;
using DynamicIsland.Models;
using DynamicIsland.Native;
using DynamicIsland.Services;

namespace DynamicIsland.Views;

/// <summary>Dibuja lo que decide IslandController: anima la forma y cambia el contenido, sin saber de qué se trata.</summary>
public partial class IslandWindow : Window
{
    private enum Slot { Compact, Expanded, Bubble }

    private readonly IslandController _controller;
    private readonly IslandAnimator _animator;
    private readonly DispatcherTimer _hoverTimer = new(DispatcherPriority.Input);
    private readonly DispatcherTimer _shapeTimer = new(DispatcherPriority.Input);
    private readonly DispatcherTimer _dragLeaveTimer = new(DispatcherPriority.Input) { Interval = IslandMetrics.DragLeaveDelay };
    private readonly DispatcherTimer _hopTimer = new(DispatcherPriority.Input) { Interval = IslandMetrics.BubbleHopDelay };
    private readonly DispatcherTimer _previewTimer = new(DispatcherPriority.Input) { Interval = IslandMetrics.PreviewDuration };
    private readonly Dictionary<(IIslandActivity, Slot), ActivityLayer> _layers = [];
    private readonly Dictionary<IIslandActivity, ActivityLayer?> _rows = [];
    private readonly TextBlock _indicatorText = new()
    {
        FontSize = IslandMetrics.IndicatorTextSize,
        Foreground = new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x93)),
        TextTrimming = TextTrimming.CharacterEllipsis,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
        Margin = new Thickness(IslandMetrics.ExpandedPadding.Left * 2, 0, IslandMetrics.ExpandedPadding.Right * 2, 0),
    };
    private readonly ActivityLayer _indicatorLayer;
    private IntPtr _handle;
    private bool _isExpanded;
    private ActivityLayer? _pillLayer;
    private ActivityLayer? _bubbleLayer;

    // Lo que debe mostrar la burbuja; durante un intercambio, todavía no está a la vista.
    private ActivityLayer? _bubbleTarget;

    // El mouse entró por la burbuja: al expandir, su actividad pasa a la píldora.
    private bool _isHoverFromBubble;

    // Dónde estaba la burbuja cuando la píldora creció bajo el mouse. Un clic ahí era para la burbuja,
    // no para el botón que apareció en su lugar.
    private Rect? _bubbleClickArea;
    private ActivityLayer? _rowLayer;
    private ActivityLayer? _indicatorRowLayer;
    private IslandIndicator? _indicator;
    private bool _isDotVisible;
    private IslandShape _shape = IslandMetrics.Compact;
    private IslandAppearance _appearance = IslandAppearance.Default;

    // Oculta por pantalla completa; al principio, hasta que se sabe dónde va.
    private bool _isConcealed = true;

    // Cada desvanecimiento o cambio de monitor invalida lo que quedaba pendiente del anterior.
    private int _transition;
    private bool _isSuspended;

    // Hay un arrastre aceptado sobre la isla.
    private bool _isDragOver;

    public IslandWindow(IslandController controller)
    {
        InitializeComponent();

        _animator = new IslandAnimator(Pill, ContentClip, BubbleScale, BubbleOffset, IslandScale, _shape);
        _hoverTimer.Tick += OnHoverTimerTick;
        _shapeTimer.Tick += OnShapeTimerTick;
        _hopTimer.Tick += OnHopTimerTick;
        _dragLeaveTimer.Tick += (_, _) => EndDrag();
        _previewTimer.Tick += (_, _) => EndPreview();
        SetAppearance(_appearance);

        _indicatorLayer = new ActivityLayer(_indicatorText);
        PillContent.Children.Add(_indicatorLayer);

        _controller = controller;
        _controller.Changed += (_, _) => UpdateIsland();
        UpdateIsland();
    }

    /// <summary>Giro de la rueda sobre la píldora; 120 por paso.</summary>
    public event Action<int>? WheelScrolled;

    /// <summary>Clic con el botón del medio sobre la píldora.</summary>
    public event Action? MiddleClicked;

    /// <summary>Clic derecho sobre la píldora.</summary>
    public event Action? RightClicked;

    /// <summary>El mouse salió de la isla y pasó la espera.</summary>
    public event Action? HoverEnded;

    /// <summary>Con el mouse encima, lo que espera para expandirse.</summary>
    public TimeSpan ExpandDelay { get; set; } = IslandMetrics.ExpandDelay;

    /// <summary>Tras salir el mouse, lo que espera para contraerse.</summary>
    public TimeSpan CollapseDelay { get; set; } = IslandMetrics.CollapseDelay;

    /// <summary>Decide si lo que se arrastra se puede soltar aquí.</summary>
    public Predicate<IDataObject>? CanDrop { get; set; }

    /// <summary>Entró un arrastre que se puede soltar.</summary>
    public event Action? DragStarted;

    /// <summary>El arrastre salió, se canceló o terminó de soltarse.</summary>
    public event Action? DragEnded;

    /// <summary>Se soltó algo; todavía antes de DragEnded.</summary>
    public event Action<IDataObject>? Dropped;

    /// <summary>Monitor donde está; null hasta la primera llamada a PlaceOn.</summary>
    public MonitorInfo? Monitor { get; private set; }

    /// <summary>Cambia el tamaño, la separación del borde y las animaciones.</summary>
    public void SetAppearance(IslandAppearance appearance)
    {
        _appearance = appearance;
        SizeScale.ScaleX = appearance.Scale;
        SizeScale.ScaleY = appearance.Scale;
        Root.Margin = new Thickness(0, appearance.TopMargin, 0, 0);
        _animator.Configure(appearance.Response, appearance.DampingRatio);

        if (_handle == IntPtr.Zero)
            (Width, Height) = (appearance.WindowSize.Width, appearance.WindowSize.Height);
        else
            Reposition();
    }

    /// <summary>Se expande un momento, para mostrar cómo queda. Si se repite, sigue expandida.</summary>
    public void Preview()
    {
        if (_isConcealed)
            return;

        _previewTimer.Stop();
        _previewTimer.Start();

        if (_isExpanded)
            return;

        _hoverTimer.Stop();
        _isExpanded = true;
        UpdateIsland();
    }

    private void EndPreview()
    {
        _previewTimer.Stop();

        // Con el mouse encima, ya la está usando.
        if (!Root.IsMouseOver && _controller.Main is not { KeepsExpanded: true })
            CollapseHover();
    }

    /// <summary>La lleva a un monitor. Si estaba a la vista en otro, desaparece y reaparece allá.</summary>
    public void PlaceOn(MonitorInfo monitor)
    {
        if (monitor == Monitor)
            return;

        bool isJump = Monitor is not null && Monitor.Device != monitor.Device && IsVisible && !_isConcealed;
        Monitor = monitor;

        if (!isJump)
        {
            Reposition();
            return;
        }

        // Deslizarse por la pantalla hasta el otro monitor se vería raro: salta con un fundido.
        CollapseHover();
        int transition = ++_transition;

        FadeRoot(0, 1, IslandMetrics.MonitorFadeDuration, () =>
        {
            if (transition != _transition)
                return;

            Reposition();
            FadeRoot(1, 1, IslandMetrics.MonitorFadeDuration);
        });
    }

    /// <summary>La oculta con un fundido, o la vuelve a mostrar.</summary>
    public void SetConcealed(bool isConcealed)
    {
        if (isConcealed == _isConcealed)
            return;

        _isConcealed = isConcealed;
        int transition = ++_transition;

        if (isConcealed)
        {
            CollapseHover();

            // Oculta del todo al terminar: así no se dibuja nada mientras tanto.
            FadeRoot(0, IslandMetrics.ConcealedScale, IslandMetrics.ConcealDuration, () =>
            {
                if (transition != _transition)
                    return;

                Hide();
                SuspendLayers(true);
            });
            return;
        }

        if (!IsVisible)
        {
            SuspendLayers(false);
            Reposition();
            Show();
            ReaffirmTopmost();
        }

        FadeRoot(1, 1, IslandMetrics.ConcealDuration);
    }

    /// <summary>Oculta, nada se anima: las vistas creen que no se ven.</summary>
    private void SuspendLayers(bool isSuspended)
    {
        _isSuspended = isSuspended;

        foreach (ActivityLayer layer in AllLayers())
            layer.SetSuspended(isSuspended);
    }

    private IEnumerable<ActivityLayer> AllLayers() =>
        _layers.Values.Concat(_rows.Values.OfType<ActivityLayer>()).Append(_indicatorLayer);

    /// <summary>Vuelve a ponerla encima de todo, por si otra app se le puso delante.</summary>
    public void ReaffirmTopmost()
    {
        if (_handle != IntPtr.Zero)
            WindowEvents.ReaffirmTopmost(_handle);
    }

    private void FadeRoot(double opacity, double scale, TimeSpan duration, Action? completed = null)
    {
        var easing = new CubicEase { EasingMode = EasingMode.EaseOut };
        var fade = new DoubleAnimation(opacity, duration) { EasingFunction = easing };

        if (completed is not null)
            fade.Completed += (_, _) => completed();

        var grow = new DoubleAnimation(scale, duration) { EasingFunction = easing };

        Root.BeginAnimation(OpacityProperty, fade);
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
    }

    /// <summary>Muestra un aviso sobre cualquier actividad, o lo quita con null.</summary>
    public void SetIndicator(IslandIndicator? indicator)
    {
        _indicator = indicator;

        // Al quitarlo, conserva su color y texto mientras se desvanece.
        if (indicator is not null)
        {
            IndicatorDot.Fill = new SolidColorBrush(indicator.Color);
            _indicatorText.Text = indicator.Text;
        }

        UpdateIsland();
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _handle = new WindowInteropHelper(this).Handle;
        Win32.AddExtendedStyles(_handle, Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
        HwndSource.FromHwnd(_handle).AddHook(WndProc);

        Reposition();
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
        _handle = IntPtr.Zero;
        _hoverTimer.Stop();
        _shapeTimer.Stop();
        _hopTimer.Stop();
        _dragLeaveTimer.Stop();
        _previewTimer.Stop();
        _animator.Stop();

        base.OnClosed(e);
    }

    private void Reposition()
    {
        if (_handle != IntPtr.Zero && Monitor is not null)
            ScreenPositioner.PlaceAtTopCenter(_handle, Monitor, _appearance.WindowSize.Width, _appearance.WindowSize.Height);
    }

    private void Island_MouseEnter(object sender, MouseEventArgs e) => BeginHover(onBubble: false);

    private void Island_MouseLeave(object sender, MouseEventArgs e) => EndHover();

    private void Bubble_MouseEnter(object sender, MouseEventArgs e) => BeginHover(onBubble: true);

    private void Bubble_MouseLeave(object sender, MouseEventArgs e) => EndHover();

    /// <summary>El mouse entró a la píldora o a la burbuja. Pública para el modo demo, que no usa el mouse.</summary>
    public void BeginHover(bool onBubble)
    {
        _isHoverFromBubble = onBubble;
        ScheduleHover(expand: true);
    }

    public void EndHover() => ScheduleHover(expand: false);

    private void Bubble_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _hoverTimer.Stop();

        if (!_isExpanded)
        {
            _isExpanded = true;
            _bubbleClickArea = GetBubbleArea();
        }

        _controller.Swap();
        UpdateIsland();
    }

    private Rect GetBubbleArea() =>
        Bubble.TransformToAncestor(this).TransformBounds(new Rect(Bubble.RenderSize));

    private bool IsBubbleClick(MouseEventArgs e) =>
        _bubbleClickArea is { } area && area.Contains(e.GetPosition(this));

    private void Island_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (!IsBubbleClick(e))
            _bubbleClickArea = null;
    }

    private void Island_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (!IsBubbleClick(e))
            return;

        e.Handled = true;
        _controller.PinPeeked();
    }

    private void Island_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e) =>
        e.Handled = IsBubbleClick(e);

    /// <summary>Expande la isla con esta actividad hasta que el mouse salga.</summary>
    public void Reveal(IIslandActivity activity)
    {
        _hoverTimer.Stop();
        _isExpanded = true;
        _controller.Peek(activity);

        // Tras soltar algo no siempre llega el aviso de que el mouse ya no está encima.
        UiScheduler.After(CollapseDelay, () =>
        {
            if (_isExpanded && IsHitTestVisible && !Root.IsMouseOver && !_hoverTimer.IsEnabled)
                EndHover();
        });
    }

    private void Root_DragOver(object sender, DragEventArgs e)
    {
        e.Handled = true;
        e.Effects = DragDropEffects.None;
        _dragLeaveTimer.Stop();

        // Nunca Move: la isla solo recuerda dónde está, así que el original no se debe borrar.
        DragDropEffects effect = (e.AllowedEffects & DragDropEffects.Copy) != 0 ? DragDropEffects.Copy
            : e.AllowedEffects & DragDropEffects.Link;

        if (effect == DragDropEffects.None || (!_isDragOver && CanDrop?.Invoke(e.Data) != true))
            return;

        e.Effects = effect;

        if (_isDragOver)
            return;

        _isDragOver = true;
        DragStarted?.Invoke();
    }

    private void Root_DragLeave(object sender, DragEventArgs e)
    {
        if (_isDragOver)
            _dragLeaveTimer.Start();
    }

    private void Root_Drop(object sender, DragEventArgs e)
    {
        // Vuelve a fijar el efecto: es la respuesta que recibe la app de origen.
        Root_DragOver(sender, e);

        if (e.Effects == DragDropEffects.None)
            return;

        Dropped?.Invoke(e.Data);
        EndDrag();
    }

    /// <summary>
    /// Se está arrastrando algo desde la isla. Mientras tanto WPF puede no avisar que el mouse salió,
    /// y quedaría expandida.
    /// </summary>
    private void Root_QueryContinueDrag(object sender, QueryContinueDragEventArgs e)
    {
        if (_isExpanded && !_hoverTimer.IsEnabled && !ScreenCursor.IsOver(Pill))
            EndHover();
    }

    private void EndDrag()
    {
        _dragLeaveTimer.Stop();

        if (!_isDragOver)
            return;

        _isDragOver = false;
        DragEnded?.Invoke();
    }

    private void Island_MouseWheel(object sender, MouseWheelEventArgs e) => WheelScrolled?.Invoke(e.Delta);

    private void Island_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Middle)
            MiddleClicked?.Invoke();
    }

    private void Island_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        // El clic ya demuestra que el mouse está encima: no hace falta esperar el hover.
        _hoverTimer.Stop();
        _isExpanded = true;

        RightClicked?.Invoke();
        UpdateIsland();
    }

    /// <summary>Programa el cambio de estado y cancela el que estuviera pendiente.</summary>
    private void ScheduleHover(bool expand)
    {
        _hoverTimer.Stop();

        if (expand == _isExpanded)
            return;

        _hoverTimer.Interval = expand ? ExpandDelay : CollapseDelay;
        _hoverTimer.Start();
    }

    private void OnHoverTimerTick(object? sender, EventArgs e)
    {
        _hoverTimer.Stop();

        if (_isExpanded)
        {
            // Con un menú abierto, por ejemplo: se vuelve a intentar tras la misma espera.
            if (_controller.Main is { KeepsExpanded: true })
                _hoverTimer.Start();
            else
                CollapseHover();

            return;
        }

        _isExpanded = true;

        if (_isHoverFromBubble)
        {
            _bubbleClickArea = GetBubbleArea();
            _controller.Peek();
        }

        UpdateIsland();
    }

    /// <summary>Se contrae como si el mouse hubiera salido.</summary>
    private void CollapseHover()
    {
        _hoverTimer.Stop();

        if (!_isExpanded)
            return;

        _isExpanded = false;
        _bubbleClickArea = null;
        _controller.EndPeek();
        HoverEnded?.Invoke();
        UpdateIsland();
    }

    private void UpdateIsland()
    {
        IIslandActivity? activity = _controller.Main;
        ActivityLayer? row = null;

        // Expandida, una temporal puede sumarse como fila en vez de tapar lo que se está viendo.
        if (activity is { IsTransient: true }
            && _controller.Underlying is { } underlying
            && (_isExpanded || underlying.IsAlwaysExpanded)
            && GetRow(activity) is { } activityRow)
        {
            row = activityRow;
            activity = underlying;
        }

        UpdatePill(activity, row);
        UpdateBubble();
    }

    private void UpdatePill(IIslandActivity? activity, ActivityLayer? row)
    {
        bool isExpanded = _isExpanded || activity is { IsAlwaysExpanded: true };
        bool showsExpandedContent = isExpanded && activity is { IsTransient: false };
        ActivityLayer? indicatorRow = showsExpandedContent && _indicator is not null ? _indicatorLayer : null;
        bool showsOnlyIndicator = _isExpanded && activity is null && _indicator is not null;
        bool isDotVisible = _indicator is not null && !showsExpandedContent && !showsOnlyIndicator;

        ActivityLayer? layer = null;
        IslandShape shape = _isExpanded ? IslandMetrics.CompactHover : IslandMetrics.Compact;

        if (activity is not null)
        {
            // La expandida se prepara siempre, para que la primera expansión no se trabe creando la vista.
            ActivityLayer expanded = GetLayer(activity, Slot.Expanded);

            layer = isExpanded ? expanded : GetLayer(activity, Slot.Compact);
            shape = isExpanded ? activity.ExpandedShape : activity.CompactShape;

            if (isDotVisible)
                shape = shape with { Width = shape.Width + IslandMetrics.IndicatorSpace };
        }

        if (showsOnlyIndicator)
        {
            shape = IslandMetrics.IndicatorExpanded;
            indicatorRow = _indicatorLayer;
            indicatorRow.Width = shape.Width;
            indicatorRow.Height = shape.Height;
            indicatorRow.Margin = new Thickness();
        }
        else
        {
            shape = AddRow(shape, indicatorRow, IslandMetrics.IndicatorRowHeight);
        }

        shape = AddRow(shape, row, IslandMetrics.ActivityRowHeight);

        // Al contraerse, la forma espera a que el contenido termine de desaparecer.
        bool isShrinking = shape.Width < _shape.Width || shape.Height < _shape.Height;
        TimeSpan shapeDelay = isShrinking && (_pillLayer ?? _indicatorRowLayer) is not null ? IslandMetrics.ContentFadeOut : TimeSpan.Zero;

        if (layer != _pillLayer)
        {
            // Con 0, solo detiene el de la actividad anterior.
            _animator.Pulse(activity?.PulsesOnShow ?? 0);
        }

        SwapLayer(ref _pillLayer, layer, shapeDelay + IslandMetrics.ContentDelay);
        SwapLayer(ref _indicatorRowLayer, indicatorRow, shapeDelay + IslandMetrics.ContentDelay);
        SwapLayer(ref _rowLayer, row, shapeDelay + IslandMetrics.ContentDelay);

        if (isDotVisible != _isDotVisible)
        {
            _isDotVisible = isDotVisible;
            ContentTransitions.Pop(IndicatorDot, isDotVisible);
        }

        if (shape != _shape)
        {
            _shape = shape;
            MoveShape(shapeDelay);
        }
    }

    /// <summary>Ubica la fila al final de la forma y devuelve la forma con espacio para ella.</summary>
    private static IslandShape AddRow(IslandShape shape, ActivityLayer? row, double rowHeight)
    {
        if (row is null)
            return shape;

        row.Width = shape.Width;
        row.Height = rowHeight;
        row.Margin = new Thickness(0, shape.Height - IslandMetrics.RowOverlap, 0, 0);

        return shape with { Height = shape.Height + rowHeight };
    }

    private static void SwapLayer(ref ActivityLayer? current, ActivityLayer? next, TimeSpan delay)
    {
        if (next == current)
            return;

        current?.Hide();
        next?.Show(delay);
        current = next;
    }

    private void UpdateBubble()
    {
        // El lanzador y la alerta ocupan la isla solos.
        IIslandActivity? activity = _controller.Main is { IsAlwaysExpanded: true } ? null : _controller.Secondary;
        ActivityLayer? layer = activity is null ? null : GetLayer(activity, Slot.Bubble);

        // Al cambiar de actividad, entra en la píldora y vuelve a salir con la nueva.
        if (layer is not null && _bubbleTarget is not null && layer != _bubbleTarget)
        {
            SwapLayer(ref _bubbleLayer, null, TimeSpan.Zero);
            _animator.ShowBubble(false);
            _hopTimer.Stop();
            _hopTimer.Start();
        }

        _bubbleTarget = layer;

        if (layer is null)
            _hopTimer.Stop();

        if (_hopTimer.IsEnabled)
            return;

        SwapLayer(ref _bubbleLayer, layer, TimeSpan.Zero);

        // Si la píldora está por contraerse, la burbuja sale junto con ella.
        if (layer is null || !_shapeTimer.IsEnabled)
            _animator.ShowBubble(layer is not null);
    }

    private void OnHopTimerTick(object? sender, EventArgs e)
    {
        _hopTimer.Stop();
        UpdateBubble();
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

            layer.SetSuspended(_isSuspended);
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

    private ActivityLayer? GetRow(IIslandActivity activity)
    {
        if (!_rows.TryGetValue(activity, out ActivityLayer? row))
        {
            if (activity.CreateRowView() is { } view)
            {
                row = new ActivityLayer(view);
                row.SetSuspended(_isSuspended);
                PillContent.Children.Add(row);
            }

            _rows[activity] = row;
        }

        return row;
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
