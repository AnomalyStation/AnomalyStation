using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>
/// DV1733: a radiation pulse on the multi-z fixture (two linked levels, a 3 x 3 room each from (2, 2) to (4, 4), open space at (3, 3, 2)) gets
/// to the level above along a straight line through the open space, not through a solid floor.
/// </summary>
public class RadiationAcrossLevelsTests
{
    [Fact]
    public void APulseUnderTheHoleTakesInTheLevelAboveAndOneUnderTheFloorDoesNot()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            bool Reached(int x, int y)
            {
                mob_living_carbon_human above = Dm.@new<mob_living_carbon_human>(locate(2, 3, 2)); // beside the hole
                Assert.True(Dm.truthy(radiation_pulse(locate(x, y, 1), 3, 0.1f, 100)));
                SSradiation.state = SS_RUNNING; // (the Master runs it in a round only)
                Waiting.NoSleep(SSradiation.fire(Dm.FALSE));
                bool hit = HAS_TRAIT(above, TRAIT_IRRADIATED);
                qdel(above);
                return hit;
            }
            Assert.True(Reached(3, 3));
            Assert.False(Reached(2, 2));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
