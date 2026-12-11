using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using DynamicIsland.Animation;
using DynamicIsland.Models;
using DynamicIsland.Native;
using DynamicIsland.Services;
using Microsoft.Win32;

namespace DynamicIsland.Views;

public partial class IslandWindow : Window
{
    private enum IslandContent { None, Compact, Expanded }

    private readonly IslandAnimator _animator;
    private readonly DispatcherTimer _hoverTimer = new(DispatcherPriority.Input);
    private readonly DispatcherTimer _shapeTimer = new(DispatcherPriority.Input);
    private readonly MediaService _media;
    private IntPtr _handle;
    private bool _isExpanded;
    private NowPlaying? _nowPlaying;
    private IslandContent _content = IslandContent.None;
    private IslandShape _shape = IslandMetrics.Compact;

    public IslandWindow()
    {
        InitializeComponent();

        _animator = new IslandAnimator(Pill, ContentClip, _shape);
        _hoverTimer.Tick += OnHoverTimerTick;
        _shapeTimer.Tick += OnShapeTimerTick;

        _media = new MediaService(Dispatcher);
        _media.Changed += OnMediaChanged;
        ExpandedLayer.Media = _media;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _handle = new WindowInteropHelper(this).Handle;
        Win32.AddExtendedStyles(_handle, Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);
        HwndSource.FromHwnd(_handle).AddHook(WndProc);

        Reposition();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        _ = _media.StartAsync();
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
        _media.Dispose();
        ExpandedLayer.IsActive = false;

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
        UpdateEqualizer();
    }

    private void OnMediaChanged(object? sender, EventArgs e)
    {
        NowPlaying? previous = _nowPlaying;
        _nowPlaying = _media.Current;

        // Si la música terminó, el contenido se conserva mientras se desvanece.
        if (_nowPlaying is not null)
            ShowSong(_nowPlaying, previous);

        UpdateIsland();
        UpdateEqualizer();
    }

    /// <summary>Las barras solo se mueven si suena música y están a la vista.</summary>
    private void UpdateEqualizer() =>
        Equalizer.IsAnimating = _content == IslandContent.Compact && _nowPlaying is { IsPlaying: true };

    private void ShowSong(NowPlaying song, NowPlaying? previous)
    {
        if (previous is null || previous.Thumbnail != song.Thumbnail)
            CompactArt.Show(song, animate: previous is not null);

        if (previous?.AccentColor != song.AccentColor)
            Equalizer.SetColor(song.AccentColor);

        ExpandedLayer.Show(song, previous);
    }

    /// <summary>Lleva la forma y el contenido al estado que corresponde según la música y el hover.</summary>
    private void UpdateIsland()
    {
        bool hasMusic = _nowPlaying is not null;

        IslandContent content = !hasMusic ? IslandContent.None
            : _isExpanded ? IslandContent.Expanded
            : IslandContent.Compact;

        IslandShape shape = (hasMusic, _isExpanded) switch
        {
            (true, true) => IslandMetrics.ExpandedMusic,
            (true, false) => IslandMetrics.CompactMusic,
            (false, true) => IslandMetrics.Expanded,
            (false, false) => IslandMetrics.Compact,
        };

        if (content == _content && shape == _shape)
            return;

        // Al contraerse, la forma espera a que el contenido termine de desaparecer.
        bool waitForContent = shape.Width < _shape.Width && _content != IslandContent.None;
        TimeSpan shapeDelay = waitForContent ? IslandMetrics.ContentFadeOut : TimeSpan.Zero;

        if (content != _content)
        {
            if (LayerFor(_content) is { } outgoing)
                ContentTransitions.Hide(outgoing);

            if (LayerFor(content) is { } incoming)
                ContentTransitions.Show(incoming, shapeDelay + IslandMetrics.ContentDelay);
        }

        _content = content;
        ExpandedLayer.IsActive = content == IslandContent.Expanded;
        _shape = shape;
        MoveShape(shapeDelay);
    }

    private UIElement? LayerFor(IslandContent content) => content switch
    {
        IslandContent.Compact => CompactLayer,
        IslandContent.Expanded => ExpandedLayer,
        _ => null,
    };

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
    }

    // Atajo temporal para cerrar la app.
    private void Island_MouseRightButtonUp(object sender, MouseButtonEventArgs e) => Close();
}
