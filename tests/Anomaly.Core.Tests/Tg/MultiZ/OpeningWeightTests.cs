using System.Linq;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using Xunit;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>DV2063: an opening in a deck weighs nothing while nothing under it has weight, however many openings are between.</summary>
public class OpeningWeightTests
{
    private const int At = 6, Levels = 4;

    // A room of four levels with weight and no air (which would blow out through the hole), all of them open at one place.
    private static T2Room Shaft(out mob_living_carbon_human man)
    {
        var r = new T2Room(77, Levels);
        man = r.In(() =>
        {
            for (int z = 2; z <= Levels; z++)
                Turn(z, typeof(turf_open_openspace));
            foreach (turf_open t in Dm.each<turf_open>(block(1, 1, 1, T2Room.Size, T2Room.Size, Levels)))
                t.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
            return Dm.@new<mob_living_carbon_human>(locate(3, 3, 1));
        });
        r.Step(2);
        return r;
    }

    private static void Turn(int z, Type type) => Waiting.NoSleep(locate(At, At, z).ChangeTurf(type));

    // On which levels of the shaft one has weight, from the lowest up.
    private static string Weight(mob_living_carbon_human man)
        => string.Concat(Enumerable.Range(1, Levels).Select(z => Dm.truthy(man.has_gravity(locate(At, At, z))) ? "x" : "-"));

    [Fact]
    public void ItFollowsWhatIsUnderIt()
    {
        T2Room r = Shaft(out mob_living_carbon_human man);
        r.In(() =>
        {
            Assert.Equal("xxxx", Weight(man));
            Turn(1, typeof(turf_open_space));
            Assert.Equal("----", Weight(man)); // a hole through all of them
            Turn(2, typeof(turf_open_floor_plating));
            Assert.Equal("-xxx", Weight(man)); // a floor half way up
            Turn(2, typeof(turf_open_openspace));
            Assert.Equal("----", Weight(man));
            Turn(3, typeof(turf_open_openspace)); // (one made anew)
            Assert.Equal("----", Weight(man));
            Turn(1, typeof(turf_open_floor_plating));
            Assert.Equal("xxxx", Weight(man));
            turf floor = locate(At, At, 1);
            var room = (area)floor.loc;
            floor.change_area(room, Dm.@new<area_space_nearstation>());
            Assert.Equal("----", Weight(man)); // a floor outside, which has none itself
            floor.change_area((area)floor.loc, room);
            Assert.Equal("xxxx", Weight(man));
        });
    }

    [Fact]
    public void WhoFloatsInItFallsWhenItGetsWeight()
    {
        T2Room r = Shaft(out mob_living_carbon_human man);
        obj_item_wrench wrench = r.In(() =>
        {
            Turn(1, typeof(turf_open_space));
            Waiting.NoSleep(man.forceMove(locate(At, At, 3)));
            return Dm.@new<obj_item_wrench>(locate(At, At, 4));
        });
        r.Step(40);
        Assert.Equal((3, 4), r.In(() => ((int)man.z, (int)wrench.z)));
        r.In(() => Turn(1, typeof(turf_open_floor_plating_airless)));
        r.Step(60);
        Assert.Equal((1, 1), r.In(() => ((int)man.z, (int)wrench.z)));
    }

    [Fact]
    public void CreaturesKeepAwayFromItUnlessSomethingHoldsThem()
    {
        T2Room r = Shaft(out _);
        r.In(() =>
        {
            var mouse = Dm.@new<mob_living_basic_mouse>(locate(3, 3, 2));
            bool Dares() => Dm.truthy(locate(At, At, 2).can_cross_safely(mouse));
            Assert.False(Dares()); // it would fall
            Turn(1, typeof(turf_open_space));
            Assert.False(Dares()); // it would float off
            ADD_TRAIT(mouse, TRAIT_SPACEWALK, "test");
            Assert.True(Dares());
            REMOVE_TRAIT(mouse, TRAIT_SPACEWALK, "test");
            _ = Dm.@new<obj_structure_lattice_catwalk>(locate(At, At, 2));
            Assert.True(Dares());
        });
    }
}
