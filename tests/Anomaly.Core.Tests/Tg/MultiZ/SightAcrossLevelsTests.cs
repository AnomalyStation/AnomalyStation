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
/// DV2029: on the multi-z fixture (two linked levels, a 3 x 3 room each from (2, 2) to (4, 4), open space at (3, 3, 2)) tg's <c>can_see</c> goes along a straight
/// line through the open space to the other level, never through a solid floor.
/// </summary>
public class SightAcrossLevelsTests
{
    [Fact]
    public void TheLineOfSightGoesThroughTheHoleNotThroughTheFloor()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            bool Sees(int x1, int y1, int z1, int x2, int y2, int z2) => Dm.truthy(can_see((turf)locate(x1, y1, z1), (turf)locate(x2, y2, z2), 5));
            Assert.True(Sees(3, 3, 1, 4, 4, 2)); // up through the hole over the source
            Assert.True(Sees(2, 3, 2, 4, 3, 1)); // down through the hole beside the source
            Assert.False(Sees(2, 2, 2, 2, 3, 1)); // past the hole
            // so a creature finds the turret below it as an enemy
            var turret = Dm.@new<obj_machinery_porta_turret>(locate(4, 3, 1));
            var carp = Dm.@new<mob_living_basic_carp>(locate(2, 3, 2));
            var enemies = Dm.@new<datum_target_source_hearers>();
            bool Finds() => Dm.@in(turret, enemies.collect_candidates(carp, range: 9f));
            Assert.True(Finds());
            Waiting.NoSleep(((turf)locate(3, 3, 2)).ChangeTurf(typeof(turf_open_floor_iron)));
            Assert.False(Sees(3, 3, 1, 4, 4, 2));
            Assert.False(Sees(2, 3, 2, 4, 3, 1));
            Assert.False(Finds());
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
