using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>
/// DV1733: a radiation pulse on the multi-z fixture (two linked levels, a 3 x 3 room each from (2, 2) to (4, 4), open space at (3, 3, 2)) takes
/// in the level above through the open space over its source, not through a solid floor.
/// </summary>
public class RadiationAcrossLevelsTests
{
    [Fact]
    public void APulseUnderTheHoleTakesInTheLevelAboveAndOneUnderTheFloorDoesNot()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            DmList TurfsOf(int x, int y)
            {
                Assert.True(Dm.truthy(radiation_pulse(locate(x, y, 1), 3, 0.1f, 100)));
                return ((datum_radiation_pulse_information)SSradiation.processing[(float)SSradiation.processing.Count]).turfs_to_process;
            }
            Assert.True(Dm.@in(locate(2, 3, 2), TurfsOf(3, 3)));
            Assert.False(Dm.@in(locate(2, 3, 2), TurfsOf(2, 2)));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
