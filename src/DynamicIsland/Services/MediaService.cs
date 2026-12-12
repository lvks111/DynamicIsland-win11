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

/// <summary>Where the music that is shown comes from.</summary>
public interface IMediaSource
{
    /// <summary>null if there is nothing to show.</summary>
    NowPlaying? Current { get; }

    event EventHandler? Changed;

    Task TogglePlayPauseAsync();
    Task SkipPreviousAsync();
    Task SkipNextAsync();
}

/// <summary>
/// Reports what is playing in the current Windows media session, only with events.
/// WinRT reports from other threads: everything moves to the Dispatcher, so the state lives on a single thread.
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

    /// <summary>Must be called from the UI thread, same as Stop.</summary>
    public async Task StartAsync()
    {
        _isRunning = true;

        try
        {
            var manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();

            // It was stopped while waiting, or was already started again.
            if (!_isRunning || _manager is not null)
                return;

            _manager = manager;
            _manager.CurrentSessionChanged += OnCurrentSessionChanged;
            AttachCurrentSession();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Media service not available: {ex.Message}");
        }
    }

    public Task TogglePlayPauseAsync() => SendAsync(session => session.TryTogglePlayPauseAsync());

    public Task SkipPreviousAsync() => SendAsync(session => session.TrySkipPreviousAsync());

    public Task SkipNextAsync() => SendAsync(session => session.TrySkipNextAsync());

    /// <summary>Stops listening to Windows and forgets what was playing. It can be started again.</summary>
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
            Debug.WriteLine($"Couldn't open the media session: {ex.Message}");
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
            // The app that was playing may have closed.
            Debug.WriteLine($"The media session no longer exists: {ex.Message}");
        }
    }

    private async Task RefreshAsync()
    {
        // If another change arrives while waiting, this result is outdated and gets discarded.
        int version = ++_refreshVersion;
        NowPlaying? nowPlaying = null;

        try
        {
            if (_session is { } session)
                nowPlaying = await ReadAsync(session);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Couldn't read the media session: {ex.Message}");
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
            Debug.WriteLine($"Couldn't read the playback state: {ex.Message}");
        }
    }

    /// <summary>If the music goes away, hides it only after a delay, in case it comes right back.</summary>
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
            Debug.WriteLine($"The app didn't accept the command: {ex.Message}");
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

    /// <summary>Copies the song with the current state, controls and position of the session.</summary>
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

        // Without new data from the app, it continues from the computed position. It matters when pausing and resuming:
        // the paused time must not count as played.
        if (reported == _lastReported && Current is { Timeline: { } previous } && previous.Duration == duration)
        {
            if (isPlaying == Current.IsPlaying)
                return previous;

            DateTimeOffset now = DateTimeOffset.Now;
            return new MediaTimeline(previous.PositionAt(now, Current.IsPlaying), duration, now);
        }

        _lastReported = reported;

        // Some apps don't report the time: it stays in 1601.
        DateTimeOffset updatedAt = properties.LastUpdatedTime.Year < 2000 ? DateTimeOffset.Now : properties.LastUpdatedTime;
        return new MediaTimeline(properties.Position - properties.StartTime, duration, updatedAt);
    }

    /// <summary>A missing or damaged cover doesn't prevent showing the title.</summary>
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
            Debug.WriteLine($"Couldn't load the cover: {ex.Message}");
            return null;
        }
    }
}
