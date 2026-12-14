using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;
using MediaTimeline = DynamicIsland.Models.MediaTimeline;

namespace DynamicIsland.Demo;

/// <summary>
/// Scripted sequence to record the GIF of the README (--demo, or --demo-loop to repeat it).
/// The data is fake; the activities, the window and the animations are the real ones.
/// </summary>
public sealed class DemoScript
{
    private const string DemoArgument = "--demo";
    private const string LoopArgument = "--demo-loop";

    private const int WheelNotch = 120;
    private const int InitialVolume = 40;
    private const int VolumeNotches = 15;

    private static readonly TimeSpan WarmUp = TimeSpan.FromSeconds(1.5);
    private static readonly TimeSpan WheelInterval = TimeSpan.FromMilliseconds(45);

    // Minutes in the real island: here it has to fit in the script.
    private static readonly TimeSpan PausedMusicDelay = TimeSpan.FromSeconds(1.3);

    // Files that are "dragged" from below up to the island.
    private const double GhostStartX = -170;
    private const double GhostStartY = 260;
    private const double GhostEndX = -10;
    private const double GhostEndY = 78;
    private static readonly TimeSpan GhostDuration = TimeSpan.FromSeconds(1.1);
    private static readonly TimeSpan GhostFade = TimeSpan.FromMilliseconds(150);

    private readonly bool _isLooping;
    private readonly FakeMedia _media = new();
    private readonly FakeVolume _volumeControl = new();
    private readonly FakeHeadphones _headphones = new();
    private readonly VolumeActivity _volume;
    private readonly TimerActivity _timer = new(TimeProvider.System, UiScheduler.After);
    private readonly DropZoneActivity _dropZone = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
    private readonly Shelf _shelf;
    private readonly ShelfActivity _shelfActivity;
    private readonly FrameworkElement _ghost;
    private readonly Window _backdrop;
    private readonly IslandWindow _window;
    private readonly ScreenCoordinator _screen;
    private readonly NowPlaying _firstSong = CreateSong("Midnight Drive", "Neon Coast", DrawSunsetCover());
    private readonly FakeMicrophone _microphone = new();
    private readonly FakeTheme _theme = new();
    private readonly ControlCenterActivity _controlCenter;
    private readonly NowPlaying _secondSong = CreateSong("Ocean Lights", "Saltwater", DrawOceanCover());

    public DemoScript(bool isLooping)
    {
        _isLooping = isLooping;
        _volume = new VolumeActivity(_volumeControl);

        var settings = new SettingsService(Path.Combine(_folder, "settings.json"));
        _shelf = new Shelf(_folder);
        _shelfActivity = new ShelfActivity(_shelf, settings.Current, UiScheduler.After);
        _ghost = CreateGhost(_firstSong.Thumbnail!);
        _backdrop = CreateBackdrop(_ghost);

        var controller = new IslandController(UiScheduler.After);
        controller.Add(new MusicActivity(_media, new FakeMeter()) { HideWhenPausedAfter = PausedMusicDelay });
        controller.Add(_volume);
        controller.Add(new HeadphonesActivity(_headphones));
        controller.Add(_timer);
        controller.Add(_shelfActivity);
        controller.Add(_dropZone);

        var notice = new NoticeActivity();
        _controlCenter = new ControlCenterActivity(new ControlCenterServices
        {
            Stopwatch = new StopwatchActivity(TimeProvider.System, UiScheduler.After),
            Timer = _timer,
            Microphone = _microphone,
            Theme = _theme,
            Power = new FakePower(),
            KeepAwake = new KeepAwake(_ => true, UiScheduler.After, TimeProvider.System),
            Notify = notice.Show,
        });
        controller.Add(_controlCenter);
        controller.Add(notice);
        controller.Add(new WeatherActivity(new FakeWeather(), new FakeTime()) { ShowsTemperature = true });

        // The real mouse must not alter the script.
        _window = new IslandWindow(controller) { IsHitTestVisible = false };

        // The backdrop covers the monitor and must not hide the island. These settings are never saved.
        settings.Current.FullscreenMode = FullscreenMode.ShowAlways;
        _screen = new ScreenCoordinator(_window, controller, settings);
    }

    public static bool IsRequested(string[] args) => args.Contains(DemoArgument) || IsLoopRequested(args);

    public static bool IsLoopRequested(string[] args) => args.Contains(LoopArgument);

    public void Start()
    {
        _backdrop.Show();

        new WindowInteropHelper(_window).EnsureHandle();
        _screen.Start();
        _window.ReaffirmTopmost();

        UiScheduler.After(WarmUp, Play);
    }

    private void Play()
    {
        At(1.0, () => _media.Play(_firstSong, TimeSpan.FromSeconds(42), TimeSpan.FromSeconds(208)));
        At(3.0, () => _window.BeginHover(onBubble: false));
        At(5.5, () => _media.Play(_secondSong, TimeSpan.Zero, TimeSpan.FromSeconds(242)));
        At(7.5, _window.EndHover);

        for (int i = 0; i < VolumeNotches; i++)
            At(8.5 + i * WheelInterval.TotalSeconds, () => _volume.Scroll(WheelNotch));

        At(10.5, _headphones.Connect);

        At(15.0, () => _timer.Start(TimeSpan.FromMinutes(5)));
        At(17.5, () => _window.BeginHover(onBubble: true));
        At(20.0, _window.EndHover);

        At(21.0, _timer.Cancel);
        At(21.8, MoveGhost);
        At(22.6, _dropZone.Show);
        At(23.4, DropFiles);
        At(26.2, _window.EndHover);

        At(26.7, _shelf.Clear);

        // Paused, the music steps aside and the weather remains.
        At(27.5, _media.Pause);
        At(30.2, () => _window.BeginHover(onBubble: false));
        At(32.8, _window.EndHover);

        // The control center, as if right-clicked: dark mode and the microphone.
        At(34.0, _controlCenter.Toggle);
        At(35.4, () => _controlCenter.Press(ControlCenterButton.DarkMode));
        At(36.6, () => _controlCenter.Press(ControlCenterButton.MuteMicrophone));
        At(39.4, _controlCenter.Close);
        At(39.9, () => _window.SetStatusIcons([new StatusIcon("\uF781", Color.FromRgb(0xFF, 0x45, 0x3A), "")]));

        // Ends with the pill of the beginning, so that the loop has no cut.
        At(42.5, () => _window.SetStatusIcons([]));
        At(43.5, () =>
        {
            if (!_isLooping)
            {
                End();
                return;
            }

            _media.Stop();
            _microphone.Reset();
            _theme.Reset();
            _volumeControl.Reset();
            _headphones.Reset();
            Play();
        });
    }

    private static void At(double seconds, Action action) => UiScheduler.After(TimeSpan.FromSeconds(seconds), action);

    private void MoveGhost()
    {
        var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };
        double center = _backdrop.ActualWidth / 2;

        _ghost.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, GhostFade));
        _ghost.BeginAnimation(Canvas.LeftProperty,
            new DoubleAnimation(center + GhostStartX, center + GhostEndX, GhostDuration) { EasingFunction = easing });
        _ghost.BeginAnimation(Canvas.TopProperty,
            new DoubleAnimation(GhostStartY, GhostEndY, GhostDuration) { EasingFunction = easing });
    }

    /// <summary>The same thing that happens on a real drop, with two made-up files.</summary>
    private void DropFiles()
    {
        _ghost.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, GhostFade));

        _shelf.Add(new DropContent.Image(Localizer.Current.Get("DemoPhoto") + ".png", EncodePng(_firstSong.Thumbnail!)));
        _shelf.Add(new DropContent.Text(Localizer.Current.Get("DemoNote")));
        _window.Reveal(_shelfActivity);
        _dropZone.Hide();
    }

    private void End()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
            // Nothing serious: it is in the temporary folder.
        }

        _screen.Dispose();
        Application.Current.Shutdown();
    }

    /// <summary>Plain backdrop that covers the desktop. A click or a key ends the demo.</summary>
    private Window CreateBackdrop(UIElement ghost)
    {
        var backdrop = new Window
        {
            Title = "DynamicIsland demo",
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            Left = 0,
            Top = 0,
            Width = SystemParameters.PrimaryScreenWidth,
            Height = SystemParameters.PrimaryScreenHeight,
            Topmost = true,
            ShowInTaskbar = false,
            Cursor = Cursors.None,

            // Dark gray and not black: the pill couldn't be told apart on pure black.
            Background = new SolidColorBrush(Color.FromRgb(0x2B, 0x2D, 0x3A)),
            Content = new Canvas { Children = { ghost } },
        };

        backdrop.MouseDown += (_, _) => End();
        backdrop.KeyDown += (_, _) => End();
        return backdrop;
    }

    /// <summary>A photo and a sheet of text, slightly rotated, with the pointer that drags them.</summary>
    private static Grid CreateGhost(ImageSource photo)
    {
        var page = new Border
        {
            Width = 40,
            Height = 50,
            CornerRadius = new CornerRadius(4),
            Background = Brushes.White,
            RenderTransform = new RotateTransform(9),
            Margin = new Thickness(34, 0, 0, 0),
            Child = new System.Windows.Shapes.Path
            {
                Data = Geometry.Parse("M8,12 H30 M8,20 H30 M8,28 H30 M8,36 H22"),
                Stroke = Brush(0xB0, 0xB4, 0xC0),
                StrokeThickness = 2,
            },
        };
        var picture = new Border
        {
            Width = 50,
            Height = 50,
            CornerRadius = new CornerRadius(6),
            Background = new ImageBrush(photo),
            RenderTransform = new RotateTransform(-6),
            HorizontalAlignment = HorizontalAlignment.Left,
        };
        var pointer = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M0,0 L0,17 L4,13 L7,19 L9.5,18 L6.7,12 L12,12 Z"),
            Fill = Brushes.White,
            Stroke = Brushes.Black,
            StrokeThickness = 1,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(38, 30, 0, 0),
        };

        return new Grid { Opacity = 0, Children = { page, picture, pointer } };
    }

    private static byte[] EncodePng(BitmapSource image)
    {
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));

        using var stream = new MemoryStream();
        encoder.Save(stream);
        return stream.ToArray();
    }

    private static NowPlaying CreateSong(string title, string artist, BitmapSource cover) => new()
    {
        Title = title,
        Artist = artist,
        SourceAppId = "demo",
        Thumbnail = cover,
        AccentColor = ArtworkColor.GetDominant(cover),
        IsPlaying = true,
        CanTogglePlayPause = true,
        CanSkipPrevious = true,
        CanSkipNext = true,
    };

    /// <summary>Purple-orange gradient with a sun and two hills.</summary>
    private static BitmapSource DrawSunsetCover() => DrawCover(Color.FromRgb(0x5B, 0x2A, 0x9E), Color.FromRgb(0xFF, 0x8A, 0x3D), context =>
    {
        context.DrawEllipse(Brush(0xFF, 0xD9, 0x8A), null, new Point(64, 70), 26, 26);
        context.DrawGeometry(Brush(0x3A, 0x1B, 0x6B), null, Geometry.Parse("M0,96 L38,66 L78,104 L128,74 L128,128 L0,128 Z"));
        context.DrawGeometry(Brush(0x24, 0x10, 0x47), null, Geometry.Parse("M0,114 L52,92 L128,118 L128,128 L0,128 Z"));
    });

    /// <summary>Blue-turquoise gradient with a moon and waves.</summary>
    private static BitmapSource DrawOceanCover() => DrawCover(Color.FromRgb(0x0B, 0x3C, 0x7A), Color.FromRgb(0x1F, 0xC8, 0xC0), context =>
    {
        context.DrawEllipse(Brush(0xE6, 0xFB, 0xFF), null, new Point(88, 36), 15, 15);
        context.DrawGeometry(Brush(0x12, 0x7F, 0xA8), null, Geometry.Parse("M0,80 C22,64 42,64 64,80 S106,96 128,80 L128,128 L0,128 Z"));
        context.DrawGeometry(Brush(0x0A, 0x4F, 0x86), null, Geometry.Parse("M0,102 C22,118 42,118 64,102 S106,86 128,102 L128,128 L0,128 Z"));
    });

    private static BitmapSource DrawCover(Color top, Color bottom, Action<DrawingContext> drawShapes)
    {
        const int size = 128;
        var visual = new DrawingVisual();

        using (DrawingContext context = visual.RenderOpen())
        {
            context.DrawRectangle(new LinearGradientBrush(top, bottom, 90), null, new Rect(0, 0, size, size));
            drawShapes(context);
        }

        var cover = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        cover.Render(visual);
        cover.Freeze();
        return cover;
    }

    private static SolidColorBrush Brush(byte red, byte green, byte blue) => new(Color.FromRgb(red, green, blue));

    private sealed class FakeMicrophone : IMicrophoneMute
    {
        public bool IsAvailable => true;
        public bool IsMuted { get; private set; }

        public event EventHandler? Changed;

        public void SetMuted(bool isMuted)
        {
            IsMuted = isMuted;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void Reset() => SetMuted(false);
    }

    private sealed class FakeTheme : IThemeMode
    {
        public bool IsDark { get; private set; }

        public event EventHandler? Changed;

        public void SetDark(bool isDark)
        {
            IsDark = isDark;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void Reset() => SetDark(false);
    }

    private sealed class FakePower : IPowerModes
    {
        private static readonly PowerMode Balanced = new(PowerModeKind.Overlay, PowerModeService.BalancedOverlay, Localizer.Current.Get("PowerBalanced"));

        public PowerMode? Current => Balanced;
        public PowerMode? Performance => null;

        public IReadOnlyList<PowerMode> List() => [Balanced];

        public bool Set(PowerMode mode) => true;
    }

    private sealed class FakeMedia : IMediaSource
    {
        public NowPlaying? Current { get; private set; }

        public event EventHandler? Changed;

        public void Play(NowPlaying song, TimeSpan position, TimeSpan duration) =>
            Publish(song with { Timeline = new MediaTimeline(position, duration, DateTimeOffset.Now) });

        public void Pause() => Publish(Current is { } song ? song with { IsPlaying = false } : null);

        public void Stop() => Publish(null);

        public Task TogglePlayPauseAsync() => Task.CompletedTask;
        public Task SkipPreviousAsync() => Task.CompletedTask;
        public Task SkipNextAsync() => Task.CompletedTask;

        private void Publish(NowPlaying? song)
        {
            Current = song;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private sealed class FakeVolume : IVolumeControl
    {
        public int Level { get; private set; } = InitialVolume;
        public bool IsMuted => false;

        public event EventHandler? Changed;

        public void ChangeBy(int amount)
        {
            Level = Math.Clamp(Level + amount, 0, 100);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        public void ToggleMute()
        {
        }

        /// <summary>Without raising the event: the island must not show it.</summary>
        public void Reset() => Level = InitialVolume;
    }

    private sealed class FakeHeadphones : IHeadphonesSource
    {
        private readonly List<Headphones> _connected = [];

        public IReadOnlyList<Headphones> Connected => _connected;

        public event Action<HeadphonesChange, Headphones>? Changed;

        public void Connect()
        {
            var device = new Headphones("demo", "Galaxy Buds", Battery: 76);
            _connected.Add(device);
            Changed?.Invoke(HeadphonesChange.Connected, device);
        }

        /// <summary>Without raising the event: the island must not show it.</summary>
        public void Reset() => _connected.Clear();
    }

    /// <summary>Always 3:20 PM, so that the hours of the forecast match the daytime icons.</summary>
    private sealed class FakeTime : TimeProvider
    {
        public static readonly DateTimeOffset Now = new(2026, 1, 1, 15, 20, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class FakeWeather : IWeatherSource
    {
        private static readonly DateTimeOffset Midnight = new(FakeTime.Now.Date, TimeSpan.Zero);

        public WeatherReport Current { get; } = new(
            WeatherCity.Default,
            FakeTime.Now,
            Temperature: 24,
            Code: 2,
            IsDay: true,
            Days: [new DayForecast(Midnight, Max: 27, Min: 13)],
            Hours:
            [
                new HourForecast(Midnight.AddHours(16), 25, Code: 0, IsDay: true),
                new HourForecast(Midnight.AddHours(17), 23, Code: 3, IsDay: true),
                new HourForecast(Midnight.AddHours(18), 20, Code: 61, IsDay: true),
                new HourForecast(Midnight.AddHours(19), 18, Code: 95, IsDay: true),
            ],
            Rain: []);

        public bool IsStale => false;

        public event Action? Changed
        {
            add { }
            remove { }
        }
    }

    /// <summary>Imitates a song of 112 beats per minute: hits of different strength over a varying base.</summary>
    private sealed class FakeMeter : IAudioMeter
    {
        private const double HitsPerSecond = 2 * 112 / 60.0;

        private static readonly double[] HitStrengths = [1, 0.45, 0.8, 0.6, 0.95, 0.4, 0.7, 0.85];

        private readonly Stopwatch _clock = Stopwatch.StartNew();

        public double ReadPeak(string appId)
        {
            double time = _clock.Elapsed.TotalSeconds;
            double hits = time * HitsPerSecond;
            double hit = HitStrengths[(int)hits % HitStrengths.Length] * Math.Exp(-2.5 * (hits % 1));
            double texture = Math.Abs(Math.Sin(time * 17) * Math.Sin(time * 7.3));

            return 0.25 + 0.5 * hit + 0.25 * texture;
        }
    }
}
