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

/// <summary>Detecta cuándo la batería baja a 20 % y a 10 %, una sola vez por cruce.</summary>
public sealed class LowBatteryWatch
{
    private const int Full = 100;

    // Cuánto debe subir para volver a avisar: el nivel puede oscilar justo en el límite.
    private const int RearmMargin = 5;

    // El último límite cruzado; null hasta la primera lectura.
    private int? _crossed;

    /// <summary>Devuelve true si con esta lectura cruzó un límite. La primera solo sirve de punto de partida.</summary>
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
