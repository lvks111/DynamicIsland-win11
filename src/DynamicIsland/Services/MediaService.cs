using System.Diagnostics;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DynamicIsland.Models;
using MediaTimeline = DynamicIsland.Models.MediaTimeline;
using Windows.Foundation;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace DynamicIsland.Services;

/// <summary>De dónde sale la música que se muestra.</summary>
public interface IMediaSource
{
    /// <summary>null si no hay nada que mostrar.</summary>
    NowPlaying? Current { get; }

    event EventHandler? Changed;

    Task TogglePlayPauseAsync();
    Task SkipPreviousAsync();
    Task SkipNextAsync();
}

/// <summary>
/// Informa qué suena en la sesión multimedia actual de Windows, solo con eventos.
/// WinRT avisa desde otros hilos: todo se traslada al Dispatcher, así que el estado vive en un único hilo.
/// </summary>
public sealed class MediaService : IMediaSource, IDisposable
{
    private const int ThumbnailPixelWidth = 128;

    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _hideTimer;
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private (TimeSpan Position, DateTimeOffset UpdatedAt) _lastReported;
    private int _refreshVersion;
    private bool _isRunning;

    public MediaService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
        _hideTimer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher) { Interval = IslandMetrics.MusicHideDelay };
        _hideTimer.Tick += OnHideTimerTick;
    }

    public NowPlaying? Current { get; private set; }

    public event EventHandler? Changed;

    /// <summary>Debe llamarse desde el hilo de la interfaz, igual que Stop.</summary>
    public async Task StartAsync()
    {
        _isRunning = true;

        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();

            // Se detuvo mientras esperaba, o ya se volvió a iniciar.
            if (!_isRunning || _manager is not null)
                return;

            _manager = manager;
            _manager.CurrentSessionChanged += OnCurrentSessionChanged;
            AttachCurrentSession();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Servicio multimedia no disponible: {ex.Message}");
        }
    }

    public Task TogglePlayPauseAsync() => SendAsync(session => session.TryTogglePlayPauseAsync());

    public Task SkipPreviousAsync() => SendAsync(session => session.TrySkipPreviousAsync());

    public Task SkipNextAsync() => SendAsync(session => session.TrySkipNextAsync());

    /// <summary>Deja de escuchar a Windows y olvida lo que sonaba. Se puede volver a iniciar.</summary>
    public void Stop()
    {
        _isRunning = false;
        _hideTimer.Stop();

        if (_manager is not null)
            _manager.CurrentSessionChanged -= OnCurrentSessionChanged;

        _manager = null;
        DetachSession();
        Publish(null);
    }

    public void Dispose() => Stop();

    private void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args) =>
        RunOnUiThread(AttachCurrentSession);

    private void OnMediaPropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args) =>
        RunOnUiThread(() => _ = RefreshAsync());

    private void OnPlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args) =>
        RunOnUiThread(UpdatePlaybackState);

    private void OnTimelinePropertiesChanged(GlobalSystemMediaTransportControlsSession sender, TimelinePropertiesChangedEventArgs args) =>
        RunOnUiThread(UpdatePlaybackState);

    private void RunOnUiThread(Action action) =>
        _dispatcher.BeginInvoke(() =>
        {
            if (_isRunning)
                action();
        });

    private void AttachCurrentSession()
    {
        DetachSession();

        try
        {
            _session = _manager?.GetCurrentSession();

            if (_session is not null)
            {
                _session.MediaPropertiesChanged += OnMediaPropertiesChanged;
                _session.PlaybackInfoChanged += OnPlaybackInfoChanged;
                _session.TimelinePropertiesChanged += OnTimelinePropertiesChanged;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo abrir la sesión multimedia: {ex.Message}");
            DetachSession();
        }

        _ = RefreshAsync();
    }

    private void DetachSession()
    {
        var session = _session;
        _session = null;

        if (session is null)
            return;

        try
        {
            session.MediaPropertiesChanged -= OnMediaPropertiesChanged;
            session.PlaybackInfoChanged -= OnPlaybackInfoChanged;
            session.TimelinePropertiesChanged -= OnTimelinePropertiesChanged;
        }
        catch (Exception ex)
        {
            // La app que reproducía puede haberse cerrado.
            Debug.WriteLine($"La sesión multimedia ya no existe: {ex.Message}");
        }
    }

    private async Task RefreshAsync()
    {
        // Si llega otro cambio mientras esperamos, este resultado queda obsoleto y se descarta.
        int version = ++_refreshVersion;
        NowPlaying? nowPlaying = null;

        try
        {
            if (_session is { } session)
                nowPlaying = await ReadAsync(session);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo leer la sesión multimedia: {ex.Message}");
        }

        if (version == _refreshVersion && _isRunning)
            PublishOrHide(nowPlaying);
    }

    private void UpdatePlaybackState()
    {
        if (_session is null || Current is null)
            return;

        try
        {
            Publish(WithPlayback(Current, _session));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo leer el estado de reproducción: {ex.Message}");
        }
    }

    /// <summary>Si la música desaparece, la oculta solo tras una espera, por si vuelve enseguida.</summary>
    private void PublishOrHide(NowPlaying? nowPlaying)
    {
        if (nowPlaying is not null)
        {
            _hideTimer.Stop();
            Publish(nowPlaying);
        }
        else if (Current is not null)
        {
            _hideTimer.Start();
        }
    }

    private void OnHideTimerTick(object? sender, EventArgs e)
    {
        _hideTimer.Stop();
        Publish(null);
    }

    private async Task SendAsync(Func<GlobalSystemMediaTransportControlsSession, IAsyncOperation<bool>> command)
    {
        if (_session is not { } session)
            return;

        try
        {
            await command(session);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"La app no aceptó el control: {ex.Message}");
        }
    }

    private void Publish(NowPlaying? nowPlaying)
    {
        if (nowPlaying == Current)
            return;

        Current = nowPlaying;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task<NowPlaying?> ReadAsync(GlobalSystemMediaTransportControlsSession session)
    {
        var properties = await session.TryGetMediaPropertiesAsync();

        if (properties is null || string.IsNullOrWhiteSpace(properties.Title))
            return null;

        string artist = string.IsNullOrWhiteSpace(properties.Artist) ? properties.AlbumArtist : properties.Artist;
        BitmapSource? thumbnail = await LoadThumbnailAsync(properties.Thumbnail);

        var song = new NowPlaying
        {
            Title = properties.Title.Trim(),
            Artist = artist?.Trim() ?? "",
            SourceAppId = session.SourceAppUserModelId,
            Thumbnail = thumbnail,
            AccentColor = thumbnail is null ? Colors.White : ArtworkColor.GetDominant(thumbnail),
        };

        return WithPlayback(song, session);
    }

    /// <summary>Copia la canción con el estado, los controles y la posición actuales de la sesión.</summary>
    private NowPlaying WithPlayback(NowPlaying song, GlobalSystemMediaTransportControlsSession session)
    {
        var info = session.GetPlaybackInfo();
        var controls = info?.Controls;
        bool isPlaying = info?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

        return song with
        {
            IsPlaying = isPlaying,
            CanTogglePlayPause = controls is not null
                && (controls.IsPlayPauseToggleEnabled || controls.IsPlayEnabled || controls.IsPauseEnabled),
            CanSkipPrevious = controls?.IsPreviousEnabled ?? false,
            CanSkipNext = controls?.IsNextEnabled ?? false,
            Timeline = ReadTimeline(session, isPlaying),
        };
    }

    private MediaTimeline? ReadTimeline(GlobalSystemMediaTransportControlsSession session, bool isPlaying)
    {
        var properties = session.GetTimelineProperties();

        if (properties is null || properties.EndTime <= properties.StartTime)
            return null;

        TimeSpan duration = properties.EndTime - properties.StartTime;
        var reported = (properties.Position, properties.LastUpdatedTime);

        // Sin datos nuevos de la app, se continúa desde la posición calculada. Importa al pausar y reanudar:
        // el tiempo en pausa no debe contar como reproducido.
        if (reported == _lastReported && Current is { Timeline: { } previous } && previous.Duration == duration)
        {
            if (isPlaying == Current.IsPlaying)
                return previous;

            DateTimeOffset now = DateTimeOffset.Now;
            return new MediaTimeline(previous.PositionAt(now, Current.IsPlaying), duration, now);
        }

        _lastReported = reported;

        // Algunas apps no informan la hora: queda en 1601.
        DateTimeOffset updatedAt = properties.LastUpdatedTime.Year < 2000 ? DateTimeOffset.Now : properties.LastUpdatedTime;
        return new MediaTimeline(properties.Position - properties.StartTime, duration, updatedAt);
    }

    /// <summary>Una portada ausente o dañada no impide mostrar el título.</summary>
    private static async Task<BitmapSource?> LoadThumbnailAsync(IRandomAccessStreamReference? reference)
    {
        if (reference is null)
            return null;

        try
        {
            using var source = await reference.OpenReadAsync();
            using var buffer = new MemoryStream();
            using (var stream = source.AsStreamForRead())
                await stream.CopyToAsync(buffer);

            buffer.Position = 0;

            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.DecodePixelWidth = ThumbnailPixelWidth;
            image.StreamSource = buffer;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo cargar la portada: {ex.Message}");
            return null;
        }
    }
}
