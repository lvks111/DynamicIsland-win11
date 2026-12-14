using System.Windows;

namespace DynamicIsland;

/// <summary>Size of the island in one state. The corner radius is half the height, up to MaxCornerRadius.</summary>
public readonly record struct IslandShape(double Width, double Height, double MaxCornerRadius = 30)
{
    public double CornerRadius => Math.Min(Height / 2, MaxCornerRadius);
}

/// <summary>Dimensions of the island, in DIP, and timings of its transitions.</summary>
public static class IslandMetrics
{
    // Canvas: fixed space for the expanded island and the bubble next to it, including the largest bounce.
    // The window measures this times the chosen scale. See IslandAppearance.
    public const double CanvasWidth = 500;
    public const double CanvasHeight = 220;

    // States.
    public static readonly IslandShape Compact = new(180, 34);
    public static readonly IslandShape CompactHover = new(196, 36);
    public static readonly IslandShape CompactMusic = new(230, 34);
    public static readonly IslandShape Expanded = new(360, 84);
    public static readonly IslandShape ExpandedMusic = new(380, 150, MaxCornerRadius: 36);

    // Volume.
    public static readonly IslandShape Volume = new(260, 34);
    public static readonly Thickness VolumeMargin = new(14, 0, 16, 0);
    public static readonly TimeSpan VolumeDuration = TimeSpan.FromSeconds(1.5);

    // Control center.
    public static readonly IslandShape ControlCenter = new(380, 176, MaxCornerRadius: 36);
    public static readonly IslandShape ControlCenterOneRow = new(380, 100, MaxCornerRadius: 36);
    public const double ControlButtonSize = 52;
    public const double ControlGlyphSize = 20;
    public const double ControlCaptionSize = 10;
    public const double ControlPressedPercent = 90;

    // Stopwatch and timer.
    public static readonly IslandShape StopwatchExpanded = new(360, 84);
    public static readonly IslandShape TimerExpanded = new(360, 84);
    public static readonly IslandShape TimerAlert = new(320, 104);
    public static readonly TimeSpan TimerAlertDuration = TimeSpan.FromSeconds(60);
    public const double RingThickness = 2.5;
    public const int RingFrameRate = 30;

    /// <summary>Minimum progress, measured along the ring, worth animating. Less than this can't be noticed.</summary>
    public const double RingMinAnimatedStep = 1;
    public static readonly TimeSpan RingStepDuration = TimeSpan.FromMilliseconds(250);

    // Pulse of the alert.
    public const double PulseScale = 1.04;
    public const int PulseCount = 3;

    /// <summary>How long it takes to grow, and the same again to come back.</summary>
    public static readonly TimeSpan PulseHalfBeat = TimeSpan.FromMilliseconds(300);

    // File shelf.
    public static readonly IslandShape DropZone = new(360, 84);
    public static readonly IslandShape ShelfExpanded = new(360, 98);
    public static readonly IslandShape Notice = new(260, 34);
    public static readonly TimeSpan NoticeDuration = TimeSpan.FromSeconds(2.5);

    /// <summary>From the moment a drag leaves until it counts as over: going from one element to another also "leaves".</summary>
    public static readonly TimeSpan DragLeaveDelay = TimeSpan.FromMilliseconds(120);

    public const double ShelfThumbnailSize = 48;
    public const double ShelfItemWidth = 64;

    // Headphones.
    public static readonly IslandShape Headphones = new(320, 40);
    public static readonly TimeSpan HeadphonesDuration = TimeSpan.FromSeconds(4);
    public static readonly TimeSpan HeadphonesDisconnectedDuration = TimeSpan.FromSeconds(2);
    public const double HeadphonesLevelSize = 11;

    // Weather.
    public static readonly IslandShape WeatherExpanded = new(360, 96);
    public const double WeatherHourWidth = 34;
    public static readonly IslandShape RainAlert = new(260, 34);
    public static readonly TimeSpan RainAlertDuration = TimeSpan.FromSeconds(4);

    // Small icons on the compact pill: muted microphone, keep awake.
    public const double StatusIconSize = 11;
    public const double StatusIconSpace = 15;
    public static readonly Thickness StatusIconsMargin = new(0, 0, 12, 0);

    // Indicator over any activity (microphone and camera).
    public const double IndicatorSize = 6;
    public const double IndicatorTextSize = 11;

    /// <summary>With the mouse over it and no activity: only the text of the indicator.</summary>
    public static readonly IslandShape IndicatorExpanded = new(300, 40);

    /// <summary>How much the pill widens so that the dot doesn't touch the content.</summary>
    public const double IndicatorSpace = 12;
    public static readonly Thickness IndicatorMargin = new(0, 14, 8, 0);

    // Extra rows below the expanded content.
    public const double ActivityRowHeight = 28;
    public const double IndicatorRowHeight = 20;

    /// <summary>How far the rows go up over the bottom margin of the content.</summary>
    public const double RowOverlap = 8;

    // Secondary bubble.
    public const double BubbleSize = 34;
    public const double BubbleGap = 8;
    public const double BubbleHiddenScale = 0.4;

    /// <summary>When swapping with the pill: the time it spends inside before coming out again.</summary>
    public static readonly TimeSpan BubbleHopDelay = TimeSpan.FromMilliseconds(140);
    public static readonly IslandShape Bubble = new(BubbleSize, BubbleSize);
    public static readonly CornerRadius BubbleCorner = new(BubbleSize / 2);

    // Compact content.
    public const double CompactArtSize = 22;
    public static readonly Thickness CompactContentMargin = new(10, 0, 12, 0);
    public static readonly CornerRadius CompactArtCorner = new(6);

    // Expanded content.
    public const double ExpandedArtSize = 52;
    public const double ExpandedTitleSize = 15;
    public const double ExpandedArtistSize = 13;
    public static readonly Thickness ExpandedPadding = new(14);
    public static readonly CornerRadius ExpandedArtCorner = new(12);

    public const double ProgressBarHeight = 4;
    public const double ProgressTimeSize = 11;
    public static readonly CornerRadius ProgressBarCorner = new(ProgressBarHeight / 2);
    public static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(500);

    public const double ControlRowHeight = 36;
    public const double ControlButtonWidth = 48;
    public const double SkipGlyphSize = 18;
    public const double PlayGlyphSize = 26;

    // Content transitions.
    public static readonly TimeSpan ContentDelay = TimeSpan.FromMilliseconds(80);
    public static readonly TimeSpan ContentFadeOut = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan CrossfadeDuration = TimeSpan.FromMilliseconds(250);
    public static readonly TimeSpan IconFadeDuration = TimeSpan.FromMilliseconds(120);

    /// <summary>Grace period before hiding the music, in case it comes right back (ads, song changes).</summary>
    public static readonly TimeSpan MusicHideDelay = TimeSpan.FromSeconds(1.5);

    // Full screen and monitor changes.
    public const double ConcealedScale = 0.9;
    public static readonly TimeSpan ConcealDuration = TimeSpan.FromMilliseconds(220);
    public static readonly TimeSpan MonitorFadeDuration = TimeSpan.FromMilliseconds(150);

    // Hover.
    public static readonly TimeSpan ExpandDelay = TimeSpan.FromMilliseconds(60);
    public static readonly TimeSpan CollapseDelay = TimeSpan.FromMilliseconds(350);

    /// <summary>How long the preview stays expanded, since the last appearance change.</summary>
    public static readonly TimeSpan PreviewDuration = TimeSpan.FromMilliseconds(900);
}
