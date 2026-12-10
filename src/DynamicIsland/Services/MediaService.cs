using System.Diagnostics;
using System.IO;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using DynamicIsland.Models;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace DynamicIsland.Services;

/// <summary>
/// Informa qué suena en la sesión multimedia actual de Windows, solo con eventos.
/// WinRT avisa desde otros hilos: todo se traslada al Dispatcher, así que el estado vive en un único hilo.
/// </summary>
public sealed class MediaService : IDisposable
{
    private const int ThumbnailPixelWidth = 128;

    private readonly Dispatcher _dispatcher;
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _session;
    private int _refreshVersion;
    private bool _isDisposed;

    public MediaService(Dispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    /// <summary>null si no hay nada que mostrar.</summary>
    public NowPlaying? Current { get; private set; }

    public event EventHandler? Changed;

    /// <summary>Debe llamarse desde el hilo de la interfaz.</summary>
    public async Task StartAsync()
    {
        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();

            if (_isDisposed)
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

    public void Dispose()
    {
        _isDisposed = true;

        if (_manager is not null)
            _manager.CurrentSessionChanged -= OnCurrentSessionChanged;

        DetachSession();
    }

    private void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args) =>
        RunOnUiThread(AttachCurrentSession);

    private void OnMediaPropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args) =>
        RunOnUiThread(() => _ = RefreshAsync());

    private void OnPlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args) =>
        RunOnUiThread(UpdatePlaybackState);

    private void RunOnUiThread(Action action) =>
        _dispatcher.BeginInvoke(() =>
        {
            if (!_isDisposed)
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

        if (version == _refreshVersion && !_isDisposed)
            Publish(nowPlaying);
    }

    private void UpdatePlaybackState()
    {
        if (_session is null || Current is null)
            return;

        try
        {
            Publish(Current with { IsPlaying = IsPlaying(_session) });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"No se pudo leer el estado de reproducción: {ex.Message}");
        }
    }

    private void Publish(NowPlaying? nowPlaying)
    {
        if (nowPlaying == Current)
            return;

        Current = nowPlaying;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private static async Task<NowPlaying?> ReadAsync(GlobalSystemMediaTransportControlsSession session)
    {
        var properties = await session.TryGetMediaPropertiesAsync();

        if (properties is null || string.IsNullOrWhiteSpace(properties.Title))
            return null;

        string artist = string.IsNullOrWhiteSpace(properties.Artist) ? properties.AlbumArtist : properties.Artist;
        BitmapSource? thumbnail = await LoadThumbnailAsync(properties.Thumbnail);

        return new NowPlaying(
            properties.Title.Trim(),
            artist?.Trim() ?? "",
            thumbnail,
            IsPlaying(session),
            session.SourceAppUserModelId);
    }

    private static bool IsPlaying(GlobalSystemMediaTransportControlsSession session) =>
        session.GetPlaybackInfo()?.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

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
