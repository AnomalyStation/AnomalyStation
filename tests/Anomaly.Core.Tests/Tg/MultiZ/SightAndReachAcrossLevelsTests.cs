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
/// DV1734: on the multi-z fixture (two linked levels, a 3 x 3 room each from (2, 2) to (4, 4), open space at (3, 3, 2)) tg's <c>can_see</c> and the
/// long reach of a tool go through the open space to the other level, never through a solid floor.
/// </summary>
public class SightAndReachAcrossLevelsTests
{
    [Fact]
    public void TheLineOfSightGoesThroughTheHoleNotThroughTheFloor()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            bool Sees(int x1, int y1, int z1, int x2, int y2, int z2) => Dm.truthy(can_see((turf)locate(x1, y1, z1), (turf)locate(x2, y2, z2), 5));
            Assert.True(Sees(3, 3, 1, 4, 4, 2)); // up through the hole over the source
            Assert.True(Sees(2, 2, 2, 3, 3, 1)); // down through the hole over the target
            Assert.False(Sees(2, 2, 1, 4, 4, 2)); // floors over the one and under the other
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }

    [Fact]
    public void ALongReachGetsALampOverTheHoleFromTheFloorBelowAndNothingOnAFloorAbove()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            var lamp = Dm.@new<obj_machinery_light>(locate(3, 3, 2));
            var wrench = Dm.@new<obj_item_wrench>(locate(4, 4, 2));
            mob_living_carbon_human bob = Dm.@new<mob_living_carbon_human>(locate(2, 2, 1));
            world.Step(2);
            Assert.Same(locate(3, 3, 2), lamp.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(RangedReachCheck(bob, lamp, 2)))); // a step to the hole's column and one level up
            Assert.False(Dm.truthy(Waiting.NoSleep(RangedReachCheck(bob, lamp, 1))));
            Assert.False(Dm.truthy(Waiting.NoSleep(RangedReachCheck(bob, wrench, 5))));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
