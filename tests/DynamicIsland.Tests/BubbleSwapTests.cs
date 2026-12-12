using DynamicIsland.Activities;

namespace DynamicIsland.Tests;

public class BubbleSwapTests
{
    private readonly FakeClock _clock = new();
    private readonly IslandController _controller;
    private readonly FakeActivity _music = new("music", priority: 100);
    private readonly FakeActivity _timer = new("timer", priority: 50);
    private readonly FakeActivity _stopwatch = new("stopwatch", priority: 40);
    private readonly FakeActivity _volume = new("volume", priority: 1000, TimeSpan.FromSeconds(2));
    private readonly FakeActivity _launcher = new("launcher", priority: 1500, isAlwaysExpanded: true);

    public BubbleSwapTests()
    {
        _controller = new IslandController(_clock.Schedule);

        foreach (FakeActivity activity in new[] { _music, _timer, _stopwatch, _volume, _launcher })
            _controller.Add(activity);

        _music.Set(true);
        _timer.Set(true);
    }

    [Fact]
    public void Looking_at_the_bubble_swaps_it_and_leaving_swaps_it_back()
    {
        _controller.Peek();
        AssertShowing(_timer, _music);

        _controller.EndPeek();
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Looking_without_a_bubble_does_nothing()
    {
        _timer.Set(false);

        _controller.Peek();
        _controller.Swap();

        AssertShowing(_music, null);

        _timer.Set(true);
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void A_click_pins_it_even_if_the_mouse_leaves()
    {
        _controller.Peek();
        _controller.PinPeeked();
        _controller.EndPeek();

        AssertShowing(_timer, _music);
    }

    [Fact]
    public void A_second_click_returns_it()
    {
        _controller.Swap();
        AssertShowing(_timer, _music);

        _controller.Swap();
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void With_a_pinned_one_the_other_can_still_be_looked_at()
    {
        _controller.Swap();

        _controller.Peek();
        AssertShowing(_music, _timer);

        _controller.EndPeek();
        AssertShowing(_timer, _music);
    }

    [Fact]
    public void A_click_while_looking_at_the_other_undoes_the_pinned_one()
    {
        _controller.Swap();
        _controller.Peek();
        _controller.PinPeeked();
        _controller.EndPeek();

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void A_click_on_the_new_bubble_while_looking_returns_it()
    {
        _controller.Peek();
        _controller.PinPeeked();
        _controller.Swap();

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Another_song_takes_the_pill_back()
    {
        _controller.Swap();
        _music.Reclaim();

        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Another_song_does_not_interrupt_while_looking()
    {
        _controller.Peek();
        _music.Reclaim();
        AssertShowing(_timer, _music);

        _controller.EndPeek();
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void Just_any_change_does_not_take_the_pill_back()
    {
        _controller.Swap();
        _music.Set(true);

        AssertShowing(_timer, _music);
    }

    [Fact]
    public void If_the_pinned_one_ends_the_other_comes_back()
    {
        _controller.Swap();
        _timer.Set(false);
        AssertShowing(_music, null);

        // And it isn't remembered for the next time.
        _timer.Set(true);
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void If_the_other_one_ends_and_comes_back_it_takes_the_pill_again()
    {
        _controller.Swap();
        _music.Set(false);
        AssertShowing(_timer, null);

        _music.Set(true);
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void If_it_ends_while_being_looked_at_the_other_comes_back()
    {
        _controller.Peek();
        _timer.Set(false);

        AssertShowing(_music, null);
    }

    [Fact]
    public void A_transient_one_covers_the_swapped_pill()
    {
        _controller.Swap();
        _volume.Set(true);

        AssertShowing(_volume, _music);
        Assert.Same(_timer, _controller.Underlying);

        _clock.Advance(2);
        AssertShowing(_timer, _music);
    }

    [Fact]
    public void The_launcher_does_not_go_to_the_bubble()
    {
        _controller.Swap();
        _launcher.Set(true);
        Assert.Same(_launcher, _controller.Main);

        _music.Set(false);
        Assert.Same(_launcher, _controller.Main);

        _launcher.Set(false);
        AssertShowing(_timer, null);
    }

    [Fact]
    public void Closing_the_launcher_keeps_the_pinned_one()
    {
        _controller.Swap();
        _launcher.Set(true);
        _launcher.Set(false);

        AssertShowing(_timer, _music);
    }

    [Fact]
    public void One_that_was_not_even_in_the_bubble_can_be_brought()
    {
        _stopwatch.Set(true);

        _controller.Peek(_stopwatch);
        AssertShowing(_stopwatch, _music);

        _controller.EndPeek();
        AssertShowing(_music, _timer);
    }

    [Fact]
    public void What_takes_up_the_whole_island_waits_to_show_the_requested_one()
    {
        _launcher.Set(true);

        _controller.Peek(_timer);
        Assert.Same(_launcher, _controller.Main);

        _launcher.Set(false);
        AssertShowing(_timer, _music);
    }

    private void AssertShowing(IIslandActivity? main, IIslandActivity? secondary)
    {
        Assert.Same(main, _controller.Main);
        Assert.Same(secondary, _controller.Secondary);
    }
}
