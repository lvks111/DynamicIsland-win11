using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class AirPodsCaseMemoryTests
{
    private readonly FakeClock _clock = new();
    private readonly AirPodsCaseMemory _memory;

    public AirPodsCaseMemoryTests() => _memory = new AirPodsCaseMemory(_clock);

    [Fact]
    public void Without_ever_hearing_it_there_is_no_data() => Assert.Null(_memory.Update(null));

    [Fact]
    public void Remembers_the_level_but_not_whether_it_was_charging()
    {
        Assert.Equal(new BatteryPart(80, true), _memory.Update(new(80, true)));

        Assert.Equal(new BatteryPart(80, false), _memory.Update(null));
    }

    [Fact]
    public void Forgets_a_level_that_is_no_longer_recent()
    {
        _memory.Update(new(80, false));

        _clock.Advance(AirPodsCaseMemory.Duration.TotalSeconds);
        Assert.NotNull(_memory.Update(null));

        _clock.Advance(1);
        Assert.Null(_memory.Update(null));
    }
}
