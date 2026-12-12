using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

public class IslandControllerTests
{
    private readonly FakeClock _clock = new();
    private readonly IslandController _controller;
    private readonly FakeActivity _music = new("music", priority: 100);
    private readonly FakeActivity _timer = new("timer", priority: 50);
    private readonly FakeActivity _test = new("test", priority: 10);
    private readonly FakeActivity _volume = new("volume", priority: 1, TimeSpan.FromSeconds(2));
    private readonly FakeActivity _battery = new("battery", priority: 5, TimeSpan.FromSeconds(3));

    public IslandControllerTests()
    {
        _controller = new IslandController(_clock.Schedule);

        foreach (FakeActivity activity in new[] { _test, _music, _volume, _timer, _battery })
            _controller.Add(activity);
    }

    [Fact]
    public void Without_active_activities_it_is_empty()
    {
        AssertShowing(main: null, secondary: null);
    }

    [Fact]
    public void A_single_activity_goes_in_the_pill_without_a_bubble()
    {
        _test.Set(true);

        AssertShowing(_test, null);
    }

    [Fact]
    public void An_activity_already_active_is_shown_when_added()
    {
        var active = new FakeActivity("another", priority: 1);
        active.Set(true);

        _controller.Add(active);

        AssertShowing(active, null);
    }

    [Fact]
    public void The_highest_priority_goes_in_the_pill_and_the_second_in_the_bubble()
    {
        _test.Set(true);
        _music.Set(true);

        AssertShowing(_music, _test);
    }

    [Fact]
    public void With_three_active_the_third_is_not_shown()
    {
        _test.Set(true);
        _music.Set(true);
        _timer.Set(true);

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void When_the_main_one_ends_the_one_in_the_bubble_moves_up()
    {
        _music.Set(true);
        _timer.Set(true);
        _test.Set(true);

        _music.Set(false);

        AssertShowing(_timer, _test);
    }

    [Fact]
    public void A_transient_one_covers_the_pill_and_the_previous_one_returns_when_it_expires()
    {
        _music.Set(true);

        _volume.Set(true);
        AssertShowing(_volume, null);

        _clock.Advance(1.9);
        AssertShowing(_volume, null);

        _clock.Advance(0.2);
        AssertShowing(_music, null);
    }

    [Fact]
    public void Under_a_transient_one_the_waiting_activity_is_known()
    {
        _music.Set(true);

        _volume.Set(true);

        Assert.Equal(_volume, _controller.Main);
        Assert.Equal(_music, _controller.Underlying);
    }

    [Fact]
    public void A_transient_one_does_not_change_the_bubble()
    {
        _music.Set(true);
        _test.Set(true);

        _volume.Set(true);

        AssertShowing(_volume, _test);
    }

    [Fact]
    public void A_transient_one_with_nothing_below_leaves_the_pill_empty_when_it_expires()
    {
        _volume.Set(true);
        _clock.Advance(2);

        AssertShowing(null, null);
    }

    [Fact]
    public void If_the_transient_one_repeats_it_restarts_its_duration()
    {
        _music.Set(true);
        _volume.Set(true);
        _clock.Advance(1.5);

        _volume.Set(true);
        _clock.Advance(1.5);
        AssertShowing(_volume, null);

        _clock.Advance(0.5);
        AssertShowing(_music, null);
    }

    [Fact]
    public void If_the_transient_one_is_deactivated_early_it_leaves_immediately()
    {
        _music.Set(true);
        _volume.Set(true);

        _volume.Set(false);

        AssertShowing(_music, null);
    }

    [Fact]
    public void Between_two_transient_ones_the_higher_priority_wins()
    {
        _battery.Set(true);
        _volume.Set(true);
        AssertShowing(_battery, null);

        _battery.Set(false);
        AssertShowing(_volume, null);
    }

    [Fact]
    public void Reports_when_a_transient_one_expires()
    {
        _volume.Set(true);
        int changes = 0;
        _controller.Changed += (_, _) => changes++;

        _clock.Advance(2);

        Assert.Equal(1, changes);
    }

    private void AssertShowing(IIslandActivity? main, IIslandActivity? secondary)
    {
        Assert.Equal(main?.Id, _controller.Main?.Id);
        Assert.Equal(secondary?.Id, _controller.Secondary?.Id);
    }
}
