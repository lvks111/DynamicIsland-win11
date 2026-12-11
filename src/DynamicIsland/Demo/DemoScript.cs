using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DynamicIsland.Activities;
using DynamicIsland.Models;
using DynamicIsland.Services;
using DynamicIsland.Views;
using MediaTimeline = DynamicIsland.Models.MediaTimeline;

namespace DynamicIsland.Demo;

/// <summary>
/// Secuencia guionada para grabar el GIF del README (--demo, o --demo-loop para repetirla).
/// Los datos son falsos; las actividades, la ventana y las animaciones son las reales.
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

    private readonly bool _isLooping;
    private readonly FakeMedia _media = new();
    private readonly FakeVolume _volumeControl = new();
    private readonly VolumeActivity _volume;
    private readonly TimerActivity _timer = new(TimeProvider.System, UiScheduler.After);
    private readonly IslandWindow _window;
    private readonly ScreenCoordinator _screen;
    private readonly NowPlaying _firstSong = CreateSong("Midnight Drive", "Neon Coast", DrawSunsetCover());
    private readonly NowPlaying _secondSong = CreateSong("Ocean Lights", "Saltwater", DrawOceanCover());

    public DemoScript(bool isLooping)
    {
        _isLooping = isLooping;
        _volume = new VolumeActivity(_volumeControl);

        var controller = new IslandController(UiScheduler.After);
        controller.Add(new MusicActivity(_media, new FakeMeter()));
        controller.Add(_volume);
        controller.Add(_timer);

        // El mouse real no debe alterar el guion.
        _window = new IslandWindow(controller) { IsHitTestVisible = false };

        // Ajustes propios, que nunca se guardan: el fondo cubre el monitor y no debe ocultar la isla.
        var settings = new SettingsService(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName()));
        settings.Current.FullscreenMode = FullscreenMode.ShowAlways;
        _screen = new ScreenCoordinator(_window, controller, settings);
    }

    public static bool IsRequested(string[] args) => args.Contains(DemoArgument) || IsLoopRequested(args);

    public static bool IsLoopRequested(string[] args) => args.Contains(LoopArgument);

    public void Start()
    {
        ShowBackdrop();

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

        At(10.5, () => _timer.Start(TimeSpan.FromMinutes(5)));
        At(13.0, () => _window.BeginHover(onBubble: true));
        At(15.5, _window.EndHover);

        // Vuelve a la píldora vacía del principio, para que la repetición no tenga un corte.
        At(17.0, () =>
        {
            _timer.Cancel();
            _media.Stop();
        });

        At(18.0, () =>
        {
            if (!_isLooping)
            {
                End();
                return;
            }

            _volumeControl.Reset();
            Play();
        });
    }

    private static void At(double seconds, Action action) => UiScheduler.After(TimeSpan.FromSeconds(seconds), action);

    private void End()
    {
        _screen.Dispose();
        Application.Current.Shutdown();
    }

    /// <summary>Fondo liso que tapa el escritorio. Un clic o una tecla terminan la demo.</summary>
    private void ShowBackdrop()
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

            // Gris oscuro y no negro: sobre negro puro la píldora no se distinguiría.
            Background = new SolidColorBrush(Color.FromRgb(0x2B, 0x2D, 0x3A)),
        };

        backdrop.MouseDown += (_, _) => End();
        backdrop.KeyDown += (_, _) => End();
        backdrop.Show();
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

    /// <summary>Degradado morado-naranja con un sol y dos cerros.</summary>
    private static BitmapSource DrawSunsetCover() => DrawCover(Color.FromRgb(0x5B, 0x2A, 0x9E), Color.FromRgb(0xFF, 0x8A, 0x3D), context =>
    {
        context.DrawEllipse(Brush(0xFF, 0xD9, 0x8A), null, new Point(64, 70), 26, 26);
        context.DrawGeometry(Brush(0x3A, 0x1B, 0x6B), null, Geometry.Parse("M0,96 L38,66 L78,104 L128,74 L128,128 L0,128 Z"));
        context.DrawGeometry(Brush(0x24, 0x10, 0x47), null, Geometry.Parse("M0,114 L52,92 L128,118 L128,128 L0,128 Z"));
    });

    /// <summary>Degradado azul-turquesa con una luna y olas.</summary>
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

    private sealed class FakeMedia : IMediaSource
    {
        public NowPlaying? Current { get; private set; }

        public event EventHandler? Changed;

        public void Play(NowPlaying song, TimeSpan position, TimeSpan duration) =>
            Publish(song with { Timeline = new MediaTimeline(position, duration, DateTimeOffset.Now) });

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

        /// <summary>Sin avisar: la isla no debe mostrarlo.</summary>
        public void Reset() => Level = InitialVolume;
    }

    /// <summary>Imita una canción de 112 pulsos por minuto: golpes de distinta fuerza sobre una base que varía.</summary>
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
