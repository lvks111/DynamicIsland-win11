using DynamicIsland.Models;
using DynamicIsland.Services;

namespace DynamicIsland.Tests;

public class AirPodsCaseMemoryTests
{
    private readonly FakeClock _clock = new();
    private readonly AirPodsCaseMemory _memory;

    public AirPodsCaseMemoryTests() => _memory = new AirPodsCaseMemory(_clock);

    [Fact]
    public void Sin_haberlo_oido_nunca_no_hay_dato() => Assert.Null(_memory.Update(null));

    [Fact]
    public void Recuerda_el_nivel_pero_no_si_se_estaba_cargando()
    {
        Assert.Equal(new BatteryPart(80, true), _memory.Update(new(80, true)));

        Assert.Equal(new BatteryPart(80, false), _memory.Update(null));
    }

    [Fact]
    public void Olvida_un_nivel_que_ya_no_es_reciente()
    {
        _memory.Update(new(80, false));

        _clock.Advance(AirPodsCaseMemory.Duration.TotalSeconds);
        Assert.NotNull(_memory.Update(null));

        _clock.Advance(1);
        Assert.Null(_memory.Update(null));
    }
}
