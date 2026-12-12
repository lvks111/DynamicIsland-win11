using System.Windows.Media;

namespace DynamicIsland.Services;

public static class BatteryLevels
{
    public const int Low = 20;
    public const int Critical = 10;

    public static readonly Color Green = Color.FromRgb(0x30, 0xD1, 0x58);
    public static readonly Color Yellow = Color.FromRgb(0xFF, 0xD6, 0x0A);
    public static readonly Color Red = Color.FromRgb(0xFF, 0x45, 0x3A);

    public static Color GetColor(int level) => level switch
    {
        > Low => Green,
        >= Critical => Yellow,
        _ => Red,
    };
}

/// <summary>Detects when the battery drops to 20% and to 10%, once per crossing.</summary>
public sealed class LowBatteryWatch
{
    private const int Full = 100;

    // How much it must rise to notify again: the level can swing right at the limit.
    private const int RearmMargin = 5;

    // The last limit crossed; null until the first reading.
    private int? _crossed;

    /// <summary>Returns true if this reading crossed a limit. The first one is only a starting point.</summary>
    public bool Update(int level)
    {
        int zone = level <= BatteryLevels.Critical ? BatteryLevels.Critical
            : level <= BatteryLevels.Low ? BatteryLevels.Low
            : Full;

        bool isCrossing = zone < _crossed;

        if (_crossed is null || isCrossing || level >= _crossed + RearmMargin)
            _crossed = zone;

        return isCrossing;
    }
}
