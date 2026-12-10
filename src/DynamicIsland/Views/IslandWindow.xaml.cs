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
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        _handle = new WindowInteropHelper(this).Handle;
        Win32.AddExtendedStyles(_handle, Win32.WS_EX_TOOLWINDOW | Win32.WS_EX_NOACTIVATE);

        Reposition();
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        _ = _media.StartAsync();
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
        UpdateIsland();
    }

    private void OnMediaChanged(object? sender, EventArgs e)
    {
        NowPlaying? previous = _nowPlaying;
        _nowPlaying = _media.Current;

        // Si la música terminó, el contenido se conserva mientras se desvanece.
        if (_nowPlaying is not null)
            ShowSong(_nowPlaying, previous);

        UpdateIsland();
    }

    private void ShowSong(NowPlaying song, NowPlaying? previous)
    {
        bool animate = previous is not null;

        if (previous is null || previous.Thumbnail != song.Thumbnail)
        {
            CompactArt.Show(song, animate);
            ExpandedArt.Show(song, animate);
        }

        if (previous is null || previous.Title != song.Title || previous.Artist != song.Artist)
            SongText.Show(song, animate);
    }

    /// <summary>Lleva la forma y el contenido al estado que corresponde según la música y el hover.</summary>
    private void UpdateIsland()
    {
        bool hasMusic = _nowPlaying is not null;

        IslandContent content = !hasMusic ? IslandContent.None
            : _isExpanded ? IslandContent.Expanded
            : IslandContent.Compact;

        IslandShape shape = _isExpanded ? IslandMetrics.Expanded
            : hasMusic ? IslandMetrics.CompactMusic
            : IslandMetrics.Compact;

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
    private void Pill_MouseRightButtonUp(object sender, MouseButtonEventArgs e) => Close();
}
