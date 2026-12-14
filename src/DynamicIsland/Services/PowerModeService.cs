using System.Diagnostics;
using DynamicIsland.Native;

namespace DynamicIsland.Services;

public enum PowerModeKind { Overlay, Plan }

/// <summary>A power mode of Windows 11 (Overlay) or a power plan. Two are the same if Kind and Id match.</summary>
public sealed record PowerMode(PowerModeKind Kind, Guid Id, string Name)
{
    public bool Equals(PowerMode? other) => other is not null && other.Kind == Kind && other.Id == Id;

    public override int GetHashCode() => HashCode.Combine(Kind, Id);
}

public interface IPowerModes
{
    /// <summary>The ones it goes through, in order. Empty if they can't be read.</summary>
    IReadOnlyList<PowerMode> List();

    PowerMode? Current { get; }

    /// <summary>The fastest one; null if there is none, for example only one plan.</summary>
    PowerMode? Performance { get; }

    /// <summary>Returns false if Windows didn't allow it.</summary>
    bool Set(PowerMode mode);
}

/// <summary>
/// With the power modes of Windows 11 (only on the Balanced plan), it goes through those three. Otherwise, through
/// the plans that exist. It is read every time: Windows doesn't report the changes and they are rare.
/// </summary>
public sealed class PowerModeService : IPowerModes
{
    public static readonly Guid BalancedPlan = new("381B4222-F694-41F0-9685-FF5BB260DF2E");
    public static readonly Guid EfficiencyOverlay = new("961CC777-2547-4F9D-8174-7D86181B8A7A");
    public static readonly Guid BalancedOverlay = Guid.Empty;
    public static readonly Guid PerformanceOverlay = new("DED574B5-45A0-4F42-8737-46345C09C238");

    // Older name of the fastest overlay; it counts as the same.
    private static readonly Guid BetterPerformanceOverlay = new("3AF9B8D9-7C97-431D-AD78-34A8BFEA439F");
    private static readonly Guid HighPerformancePlan = new("8C5E7FDA-E8BF-4A96-9A85-A6E23A8C635C");
    private static readonly Guid UltimatePerformancePlan = new("E9A42B02-D5DF-448D-AA00-03F14749EB61");

    public IReadOnlyList<PowerMode> List() => Try(() => UsesOverlays() ? Overlays() : Plans(), []);

    public PowerMode? Current => Try(() =>
    {
        if (UsesOverlays() && PowerApi.GetOverlay() is { } overlay)
            return Overlays().First(mode => mode.Id == Normalize(overlay));

        return PowerApi.GetActivePlan() is { } plan ? Plans().FirstOrDefault(mode => mode.Id == plan) : null;
    }, null);

    public PowerMode? Performance => Try(() =>
    {
        IReadOnlyList<PowerMode> modes = List();
        return modes.FirstOrDefault(mode => mode.Id == PerformanceOverlay && mode.Kind == PowerModeKind.Overlay)
            ?? modes.FirstOrDefault(mode => mode.Id == UltimatePerformancePlan)
            ?? modes.FirstOrDefault(mode => mode.Id == HighPerformancePlan);
    }, null);

    public bool Set(PowerMode mode) => Try(() => mode.Kind == PowerModeKind.Overlay
        ? PowerApi.GetActivePlan() == BalancedPlan && PowerApi.SetOverlay(mode.Id)
        : PowerApi.SetActivePlan(mode.Id), false);

    /// <summary>The next one in the list, going back to the first one at the end.</summary>
    public static PowerMode? Next(IReadOnlyList<PowerMode> modes, PowerMode? current)
    {
        if (modes.Count == 0)
            return null;

        int index = current is null ? -1 : modes.ToList().IndexOf(current);
        return modes[(index + 1) % modes.Count];
    }

    private static bool UsesOverlays() => PowerApi.GetActivePlan() == BalancedPlan && PowerApi.GetOverlay() is not null;

    private static Guid Normalize(Guid overlay) =>
        overlay == EfficiencyOverlay ? EfficiencyOverlay
        : overlay == PerformanceOverlay || overlay == BetterPerformanceOverlay ? PerformanceOverlay
        : BalancedOverlay;

    private static List<PowerMode> Overlays() =>
    [
        new(PowerModeKind.Overlay, EfficiencyOverlay, Localizer.Current.Get("PowerEfficiency")),
        new(PowerModeKind.Overlay, BalancedOverlay, Localizer.Current.Get("PowerBalanced")),
        new(PowerModeKind.Overlay, PerformanceOverlay, Localizer.Current.Get("PowerPerformance")),
    ];

    private static List<PowerMode> Plans() =>
        PowerApi.GetPlans()
            .Select(plan => new PowerMode(PowerModeKind.Plan, plan, PowerApi.GetPlanName(plan) ?? Localizer.Current.Get("PowerPlan")))
            .ToList();

    private static T Try<T>(Func<T> action, T fallback)
    {
        try
        {
            return action();
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or ArgumentException)
        {
            Debug.WriteLine($"Couldn't use the power modes: {ex.Message}");
            return fallback;
        }
    }
}
