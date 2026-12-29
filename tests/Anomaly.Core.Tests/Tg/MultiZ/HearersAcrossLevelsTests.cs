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
/// DV2029: the hearer searches on the multi-z fixture (tests/fixtures/maps/t2/multiz.dmm: two linked levels, a 3 x 3 room on each from
/// (2, 2) to (4, 4), open space at (3, 3, 2) over the middle of the lower room).
/// </summary>
public class HearersAcrossLevelsTests
{
    [Fact]
    public void TheViewSearchesCrossTheOpenSpaceAndTheRangeSearchCrossesTheFloor()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        using (world.Enter())
        {
            mob_living_carbon_human underHole = Dm.@new<mob_living_carbon_human>(locate(3, 3, 1));
            mob_living_carbon_human underFloor = Dm.@new<mob_living_carbon_human>(locate(2, 2, 1));
            mob_living_carbon_human atEdge = Dm.@new<mob_living_carbon_human>(locate(2, 3, 2));
            mob_living_carbon_human overFloor = Dm.@new<mob_living_carbon_human>(locate(4, 4, 2));
            world.Step(2);

            // through the hole
            var inView = (DmList)get_hearers_in_view(7, underHole);
            Assert.True(Dm.@in(atEdge, inView));
            Assert.True(Dm.@in(underFloor, inView));
            Assert.True(Dm.@in(atEdge, get_hearers_in_LOS(7, underHole)));
            Assert.Equal(1, Dm.each<object>(inView).Count(o => ReferenceEquals(o, atEdge))); // each once
            // round the edge of the hole
            Assert.True(Dm.@in(overFloor, get_hearers_in_view(7, underFloor)));
            // nothing goes through a solid floor, but for a search that ignores walls
            Waiting.NoSleep(((turf)locate(3, 3, 2)).ChangeTurf(typeof(turf_open_floor_iron)));
            Assert.False(Dm.@in(overFloor, get_hearers_in_view(7, underFloor)));
            Assert.False(Dm.@in(atEdge, get_hearers_in_view(7, underHole)));
            Assert.True(Dm.@in(overFloor, get_hearers_in_range(3, underFloor)));
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
