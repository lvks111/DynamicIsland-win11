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

/// <summary>Draws what IslandController decides: animates the shape and changes the content, without knowing what it is.</summary>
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

    // What the bubble must show; during a swap, it isn't visible yet.
    private ActivityLayer? _bubbleTarget;

    // The mouse came in through the bubble: on expanding, its activity moves to the pill.
    private bool _isHoverFromBubble;

    // Where the bubble was when the pill grew under the mouse. A click there was meant for the bubble,
    // not for the button that appeared in its place.
    private Rect? _bubbleClickArea;
    private ActivityLayer? _rowLayer;
    private ActivityLayer? _indicatorRowLayer;
    private IslandIndicator? _indicator;
    private bool _isDotVisible;
    private IReadOnlyList<StatusIcon> _statusIcons = [];
    private bool _areStatusIconsVisible;
    private IslandShape _shape = IslandMetrics.Compact;
    private IslandAppearance _appearance = IslandAppearance.Default;

    // Hidden because of a full-screen app; at first, until it is known where it goes.
    private bool _isConcealed = true;

    // Each fade or monitor change invalidates whatever was pending from the previous one.
    private int _transition;
    private bool _isSuspended;

    // There is an accepted drag over the island.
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

    /// <summary>Turn of the wheel over the pill; 120 per step.</summary>
    public event Action<int>? WheelScrolled;

    /// <summary>Middle click on the pill.</summary>
    public event Action? MiddleClicked;

    /// <summary>Right click on the pill.</summary>
    public event Action? RightClicked;

    /// <summary>The mouse left the island and the delay passed.</summary>
    public event Action? HoverEnded;

    /// <summary>With the mouse over it, how long it waits to expand.</summary>
    public TimeSpan ExpandDelay { get; set; } = IslandMetrics.ExpandDelay;

    /// <summary>After the mouse leaves, how long it waits to collapse.</summary>
    public TimeSpan CollapseDelay { get; set; } = IslandMetrics.CollapseDelay;

    /// <summary>Decides whether what is being dragged can be dropped here.</summary>
    public Predicate<IDataObject>? CanDrop { get; set; }

    /// <summary>A drag that can be dropped came in.</summary>
    public event Action? DragStarted;

    /// <summary>The drag left, was cancelled or finished dropping.</summary>
    public event Action? DragEnded;

    /// <summary>Something was dropped; still before DragEnded.</summary>
    public event Action<IDataObject>? Dropped;

    /// <summary>Monitor where it is; null until the first call to PlaceOn.</summary>
    public MonitorInfo? Monitor { get; private set; }

    /// <summary>Changes the size, the distance from the edge and the animations.</summary>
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

    /// <summary>Expands for a moment, to show how it looks. If repeated, it stays expanded.</summary>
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

        // With the mouse over it, it is already in use.
        if (!Root.IsMouseOver && _controller.Main is not { KeepsExpanded: true })
            CollapseHover();
    }

    /// <summary>Takes it to a monitor. If it was visible on another one, it disappears and reappears there.</summary>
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

        // Sliding across the screen to the other monitor would look odd: it jumps with a fade.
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

    /// <summary>Hides it with a fade, or shows it again.</summary>
    public void SetConcealed(bool isConcealed)
    {
        if (isConcealed == _isConcealed)
            return;

        _isConcealed = isConcealed;
        int transition = ++_transition;

        if (isConcealed)
        {
            CollapseHover();

            // Fully hidden at the end: that way nothing is drawn in the meantime.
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

    /// <summary>When hidden, nothing is animated: the views believe they aren't visible.</summary>
    private void SuspendLayers(bool isSuspended)
    {
        _isSuspended = isSuspended;

        foreach (ActivityLayer layer in AllLayers())
            layer.SetSuspended(isSuspended);
    }

    private IEnumerable<ActivityLayer> AllLayers() =>
        _layers.Values.Concat(_rows.Values.OfType<ActivityLayer>()).Append(_indicatorLayer);

    /// <summary>Puts it back on top of everything, in case another app got in front.</summary>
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

    /// <summary>Shows an indicator over any activity, or removes it with null.</summary>
    public void SetIndicator(IslandIndicator? indicator)
    {
        _indicator = indicator;

        // When removed, it keeps its color and text while it fades out.
        if (indicator is not null)
        {
            IndicatorDot.Fill = new SolidColorBrush(indicator.Color);
            _indicatorText.Text = indicator.Text;
        }

        UpdateIsland();
    }

    /// <summary>Small icons on the compact pill, next to the dot of the indicator. Empty to remove them.</summary>
    public void SetStatusIcons(IReadOnlyList<StatusIcon> icons)
    {
        if (icons.SequenceEqual(_statusIcons))
            return;

        _statusIcons = icons.ToArray();

        // When removed, they stay while they fade out.
        if (icons.Count > 0)
        {
            StatusIcons.Children.Clear();

            foreach (StatusIcon icon in icons)
            {
                var glyph = new TextBlock
                {
                    Text = icon.Glyph,
                    FontFamily = new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets"),
                    FontSize = IslandMetrics.StatusIconSize,
                    Foreground = new SolidColorBrush(icon.Color),
                    Width = IslandMetrics.StatusIconSpace,
                    TextAlignment = TextAlignment.Center,
                };
                System.Windows.Automation.AutomationProperties.SetName(glyph, icon.Name);
                StatusIcons.Children.Add(glyph);
            }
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

    /// <summary>Prevents a click on the controls from taking the focus from the active window.</summary>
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

        // Deferred: WPF is still applying the size Windows suggests.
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

    /// <summary>The mouse entered the pill or the bubble. Public for demo mode, which doesn't use the mouse.</summary>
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

    /// <summary>Expands the island with this activity until the mouse leaves.</summary>
    public void Reveal(IIslandActivity activity)
    {
        _hoverTimer.Stop();
        _isExpanded = true;
        _controller.Peek(activity);

        // After a drop, the notice that the mouse is no longer over it doesn't always arrive.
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

        // Never Move: the island only remembers where it is, so the original must not be deleted.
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
        // Sets the effect again: it is the answer the source app receives.
        Root_DragOver(sender, e);

        if (e.Effects == DragDropEffects.None)
            return;

        Dropped?.Invoke(e.Data);
        EndDrag();
    }

    /// <summary>
    /// Something is being dragged from the island. Meanwhile WPF may not report that the mouse left,
    /// and it would stay expanded.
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
        // The click already proves that the mouse is over it: no need to wait for the hover.
        _hoverTimer.Stop();
        _isExpanded = true;

        RightClicked?.Invoke();
        UpdateIsland();
    }

    /// <summary>Schedules the state change and cancels the pending one.</summary>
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
            // With an open menu, for example: it tries again after the same delay.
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

    /// <summary>Collapses as if the mouse had left.</summary>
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

        // When expanded, a transient one can be added as a row instead of covering what is being looked at.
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
        bool areStatusIconsVisible = _statusIcons.Count > 0 && !showsExpandedContent && !showsOnlyIndicator && !isExpanded;

        ActivityLayer? layer = null;
        IslandShape shape = _isExpanded ? IslandMetrics.CompactHover : IslandMetrics.Compact;

        if (activity is not null)
        {
            // The expanded one is always prepared, so that the first expansion doesn't stutter creating the view.
            ActivityLayer expanded = GetLayer(activity, Slot.Expanded);

            layer = isExpanded ? expanded : GetLayer(activity, Slot.Compact);
            shape = isExpanded ? activity.ExpandedShape : activity.CompactShape;

            if (isDotVisible)
                shape = shape with { Width = shape.Width + IslandMetrics.IndicatorSpace };
        }

        // The content is centered: to free room on the right, the pill grows on both sides.
        if (areStatusIconsVisible)
            shape = shape with { Width = shape.Width + 2 * IslandMetrics.StatusIconSpace * _statusIcons.Count };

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

        // When collapsing, the shape waits for the content to finish disappearing.
        bool isShrinking = shape.Width < _shape.Width || shape.Height < _shape.Height;
        TimeSpan shapeDelay = isShrinking && (_pillLayer ?? _indicatorRowLayer) is not null ? IslandMetrics.ContentFadeOut : TimeSpan.Zero;

        if (layer != _pillLayer)
        {
            // With 0, it only stops that of the previous activity.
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

        Thickness iconsMargin = IslandMetrics.StatusIconsMargin;
        StatusIcons.Margin = new Thickness(0, (shape.Height > 0 ? Math.Min(shape.Height, IslandMetrics.Compact.Height) : 0) / 2 - IslandMetrics.StatusIconSize / 2 - 1,
            iconsMargin.Right + (isDotVisible ? IslandMetrics.IndicatorSize + IslandMetrics.IndicatorMargin.Right : 0), 0);

        if (areStatusIconsVisible != _areStatusIconsVisible)
        {
            _areStatusIconsVisible = areStatusIconsVisible;
            ContentTransitions.Pop(StatusIcons, areStatusIconsVisible);
        }

        if (shape != _shape)
        {
            _shape = shape;
            MoveShape(shapeDelay);
        }
    }

    /// <summary>Places the row at the end of the shape and returns the shape with room for it.</summary>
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
        // The launcher and the alert take up the island on their own.
        IIslandActivity? activity = _controller.Main is { IsAlwaysExpanded: true } ? null : _controller.Secondary;
        ActivityLayer? layer = activity is null ? null : GetLayer(activity, Slot.Bubble);

        // When the activity changes, it goes into the pill and comes out again with the new one.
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

        // If the pill is about to collapse, the bubble comes out along with it.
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
