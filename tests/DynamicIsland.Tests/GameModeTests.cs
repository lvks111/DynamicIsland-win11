using System.IO;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public sealed class GameModeTests : IDisposable
{
    private static readonly PowerMode Balanced = new(PowerModeKind.Overlay, PowerModeService.BalancedOverlay, "Balanced");
    private static readonly PowerMode Fastest = new(PowerModeKind.Overlay, PowerModeService.PerformanceOverlay, "Best performance");

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"di-game-{Guid.NewGuid():N}.json");
    private readonly FakeClock _clock = new();
    private readonly FakePower _power = new(Balanced);
    private readonly GameModeController _game;

    public GameModeTests()
    {
        _game = new GameModeController(_power, new GameModeStore(_path), _clock.Schedule);
    }

    [Theory]
    [InlineData(true, 0, "eldenring", true)]
    [InlineData(true, 0, "EldenRing.exe", true)]
    [InlineData(false, 0, "eldenring", false)]
    [InlineData(false, ScreenRules.QunsRunningD3DFullScreen, "eldenring", true)]
    [InlineData(true, 0, "chrome", false)]
    [InlineData(true, 0, "CHROME.EXE", false)]
    [InlineData(false, ScreenRules.QunsRunningD3DFullScreen, "vlc", false)]
    [InlineData(true, ScreenRules.QunsPresentationMode, "eldenring", false)]
    [InlineData(true, 0, null, false)]
    public void Decides_whether_it_is_a_game(bool isFullscreen, int state, string? process, bool isGame)
    {
        Assert.Equal(isGame, GameRules.IsGame(isFullscreen, state, process, GameRules.DefaultExclusions));
    }

    [Fact]
    public void An_edited_list_of_exclusions_is_respected()
    {
        Assert.False(GameRules.IsGame(true, 0, "obs64", ["obs64.exe"]));
        Assert.True(GameRules.IsGame(true, 0, "chrome", ["obs64"]));
    }

    [Fact]
    public void A_game_switches_to_the_fastest_mode_and_leaving_puts_back_the_previous_one()
    {
        _game.SetGameDetected(true);

        Assert.True(_game.IsActive);
        Assert.Equal(Fastest, _power.Current);
        Assert.True(File.Exists(_path));

        _game.SetGameDetected(false);
        _clock.Advance(9);
        Assert.True(_game.IsActive);

        _clock.Advance(1);
        Assert.False(_game.IsActive);
        Assert.Equal(Balanced, _power.Current);
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void An_alt_tab_shorter_than_ten_seconds_does_not_end_it()
    {
        _game.SetGameDetected(true);
        _game.SetGameDetected(false);
        _clock.Advance(5);
        _game.SetGameDetected(true);
        _clock.Advance(30);

        Assert.True(_game.IsActive);
        Assert.Equal([Fastest], _power.Changes);
    }

    [Fact]
    public void After_a_crash_the_next_start_puts_back_the_power_mode()
    {
        _game.SetGameDetected(true);

        // The app ended without restoring anything: a new run finds the file.
        var restarted = new FakePower(Fastest, Balanced);
        GameModeController.RecoverAfterCrash(restarted, new GameModeStore(_path));

        Assert.Equal(Balanced, restarted.Current);
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void Without_a_saved_mode_the_start_changes_nothing()
    {
        GameModeController.RecoverAfterCrash(_power, new GameModeStore(_path));

        Assert.Empty(_power.Changes);
    }

    [Fact]
    public void Closing_the_app_while_playing_puts_everything_back()
    {
        _game.SetGameDetected(true);

        _game.Dispose();

        Assert.False(_game.IsActive);
        Assert.Equal(Balanced, _power.Current);
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void Turned_off_by_hand_during_a_game_it_waits_for_the_next_one()
    {
        _game.SetGameDetected(true);
        _game.Toggle();
        Assert.False(_game.IsActive);
        Assert.Equal(Balanced, _power.Current);

        _game.SetGameDetected(false);
        _clock.Advance(20);
        _game.SetGameDetected(true);
        Assert.True(_game.IsActive);
    }

    [Fact]
    public void By_hand_it_stays_on_until_turned_off()
    {
        _game.Toggle();
        _game.SetGameDetected(true);
        _game.SetGameDetected(false);
        _clock.Advance(60);

        Assert.True(_game.IsActive);

        _game.Toggle();
        Assert.False(_game.IsActive);
        Assert.Equal(Balanced, _power.Current);
    }

    [Fact]
    public void Without_automatic_a_game_does_not_turn_it_on()
    {
        _game.IsAutomatic = false;
        _game.SetGameDetected(true);

        Assert.False(_game.IsActive);
        Assert.Empty(_power.Changes);
    }

    [Fact]
    public void Without_the_power_action_the_mode_is_left_alone()
    {
        _game.BoostsPower = false;
        _game.SetGameDetected(true);

        Assert.True(_game.IsActive);
        Assert.Empty(_power.Changes);
    }

    [Fact]
    public void Turning_off_the_power_action_while_playing_puts_it_back_right_away()
    {
        _game.SetGameDetected(true);
        _game.BoostsPower = false;

        Assert.Equal(Balanced, _power.Current);
        Assert.False(File.Exists(_path));
    }

    [Fact]
    public void If_it_is_already_the_fastest_there_is_nothing_to_put_back()
    {
        var power = new FakePower(Fastest);
        var game = new GameModeController(power, new GameModeStore(_path), _clock.Schedule);

        game.SetGameDetected(true);
        game.Dispose();

        Assert.Empty(power.Changes);
        Assert.False(File.Exists(_path));
    }

    public void Dispose() => File.Delete(_path);

    /// <summary>Overlay modes, in memory.</summary>
    private sealed class FakePower(PowerMode current, params PowerMode[] extra) : IPowerModes
    {
        public List<PowerMode> Changes { get; } = [];

        public PowerMode? Current { get; private set; } = current;

        public PowerMode? Performance => Fastest;

        public IReadOnlyList<PowerMode> List() => [Balanced, Fastest, .. extra];

        public bool Set(PowerMode mode)
        {
            Changes.Add(mode);
            Current = mode;
            return true;
        }
    }
}
