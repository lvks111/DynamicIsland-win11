using DynamicIsland.Activities;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class VolumeActivityTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void Each_wheel_step_changes_the_chosen_amount(int step)
    {
        var control = new FakeVolume();
        var volume = new VolumeActivity(control) { Step = step };

        volume.Scroll(240);
        volume.Scroll(-60);
        volume.Scroll(-60);

        Assert.Equal([2 * step, -step], control.Changes);
    }

    private sealed class FakeVolume : IVolumeControl
    {
        public List<int> Changes { get; } = [];
        public int Level => 50;
        public bool IsMuted => false;

        public event EventHandler? Changed
        {
            add { }
            remove { }
        }

        public void ChangeBy(int amount) => Changes.Add(amount);

        public void ToggleMute()
        {
        }
    }
}
