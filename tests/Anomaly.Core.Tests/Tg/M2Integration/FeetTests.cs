using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tests.Tg.M2Integration;

/// <summary>What feet step on (DV2014): a thing on the floor reacts when they come over it as it is drawn, not when a body comes into its tile; what fills the tile keeps tg's rule.</summary>
public class FeetTests
{
    private const int C = MotionMath.SubunitsPerTile;

    // A thing on the middle of its tile.
    private static T Put<T>(T2Room r, int x, int y) where T : atom_movable
        => r.In(() =>
        {
            var thing = Dm.@new<T>(locate(x, y, 1));
            (thing.pixel_x, thing.pixel_y) = (0, 0);
            return thing;
        });

    // Runs north from the row under the tile (8, 8), so many subunits east of its middle, until it is told to stop or is two tiles past it. Where it was then.
    private static int Run(T2Room r, mob_living who, int east, Func<bool> until)
    {
        r.In(() => Waiting.NoSleep(who.forceMove(locate(3, 3, 1)))); // (a move of a tile or less passes over what lies between)
        r.Step();
        r.In(() => Waiting.NoSleep(who.forceMove(locate(8, 7, 1))));
        r.Step();
        LocomotionSeam.Seam.Of(r.World).Capsules[who.dm_id].State.X = 8 * C + east;
        r.Step();
        for (int i = 0; i < 30 && r.State(who).Y < 10 * C && !until(); i++)
            r.Go(who, 0, 127, 0);
        r.Frame(who, 0, 0, 0);
        r.Step();
        return r.State(who).Y;
    }

    private static bool Down(T2Room r, mob_living who) => r.In(() => truthy(who.IsKnockdown()) || truthy(who.IsParalyzed()) || truthy(who.IsStun()));

    private static float Hurt(T2Room r, mob_living who) => r.In(() => num(who.get_brute_loss()));

    [Fact]
    public void APeelIsSlippedOnOnlyWhereItLies()
    {
        var r = new T2Room(1701);
        Put<obj_item_grown_bananapeel>(r, 8, 8);
        mob_living_carbon_human who = r.Join(8, 7, "One");
        Assert.True(Run(r, who, 90, () => Down(r, who)) >= 10 * C); // 0.7 m beside its middle
        Assert.False(Down(r, who));
        int fell = Run(r, who, 0, () => Down(r, who));
        Assert.True(Down(r, who));
        Assert.InRange(fell, 8 * C - 70, 8 * C + 90); // over it, not where its tile begins 128 before its middle
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AThrownPeelIsSlippedOnWhereItCameToRest()
    {
        var r = new T2Room(1710);
        var peel = Put<obj_item_grown_bananapeel>(r, 8, 8);
        r.In(() => FlightSeam.Glide(peel, FlightArc.Rest(r.World.Tick, 8 + 90f / C, 8, 1, 0)));
        mob_living_carbon_human who = r.Join(8, 7, "One");
        Assert.True(Run(r, who, 0, () => Down(r, who)) >= 10 * C); // through the middle of its tile, 0.7 m beside it
        Assert.False(Down(r, who));
        Run(r, who, 90, () => Down(r, who));
        Assert.True(Down(r, who));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void GlassAndATrapHurtOnlyTheFootThatComesOntoThem()
    {
        var r = new T2Room(1702);
        obj_item_shard shard = Put<obj_item_shard>(r, 8, 8);
        mob_living_carbon_human who = r.Join(8, 7, "One");
        Run(r, who, 90, () => Down(r, who));
        Assert.Equal(0f, Hurt(r, who));
        Run(r, who, 0, () => Down(r, who));
        Assert.True(Hurt(r, who) > 0f);
        r.In(() =>
        {
            GlobalProcs.qdel(shard);
            Waiting.NoSleep(who.SetKnockdown(0));
            Waiting.NoSleep(who.SetParalyzed(0));
            Waiting.NoSleep(who.fully_heal());
        });
        r.Step(10);
        obj_item_assembly_mousetrap_armed trap = Put<obj_item_assembly_mousetrap_armed>(r, 8, 8);
        r.Step();
        Run(r, who, -90, () => !r.In(() => truthy(trap.armed)));
        Assert.True(r.In(() => truthy(trap.armed)));
        Run(r, who, 0, () => !r.In(() => truthy(trap.armed)));
        Assert.False(r.In(() => truthy(trap.armed)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AMineClicksUnderTheFootAndBlowsWhenTheFootLeavesIt()
    {
        var r = new T2Room(1703);
        obj_effect_mine mine = Put<obj_effect_mine>(r, 8, 8);
        mob_living_carbon_human who = r.Join(8, 7, "One");
        bool Pressed() => r.In(() => truthy(mine.foot_on_mine?.resolve()));
        Run(r, who, 100, Pressed);
        Assert.False(Pressed());
        Assert.False(r.In(() => truthy(mine.triggered)));
        int on = Run(r, who, 0, Pressed);
        Assert.True(Pressed());
        Assert.False(r.In(() => truthy(mine.triggered)));
        r.Go(who, 0, 0, 0, 5); // it stands on it
        Assert.False(r.In(() => truthy(mine.triggered)));
        for (int i = 0; i < 10 && !r.In(() => truthy(mine.triggered)); i++)
            r.Go(who, 0, 127, 0);
        Assert.True(r.In(() => truthy(mine.triggered)));
        Assert.Equal(8, r.State(who).TileY); // it went off within the tile, when the foot left it
        Assert.True(r.State(who).Y > on);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AMineRunOverWithinOneTickBlowsToo()
    {
        var r = new T2Room(1704);
        mob_living_carbon_human who = r.Join(8, 8, "One");
        ref MotionState s = ref LocomotionSeam.Seam.Of(r.World).Capsules[who.dm_id].State;
        s.Y = 8 * C - 120;
        r.Step();
        obj_effect_mine mine = Put<obj_effect_mine>(r, 8, 8);
        s.Y = 8 * C + 120;
        r.Step();
        Assert.True(r.In(() => truthy(mine.triggered)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OneWhoCrawlsTreadsOnWhatLiesUnderTheirSides()
    {
        var r = new T2Room(1711);
        mob_living_carbon_human who = r.Join(8, 8, "One");
        r.Step(2);
        int Farthest() // from the way of its middle that a mine is still under it
        {
            LocomotionSeam.Capsule body = LocomotionSeam.Seam.Of(r.World).Capsules[who.dm_id];
            for (int east = 124; east >= 0; east -= 4)
            {
                (body.State.X, body.State.Y) = (8 * C + east, 8 * C - 120);
                r.Step();
                obj_effect_mine mine = Put<obj_effect_mine>(r, 8, 8);
                body.State.Y = 8 * C + 120;
                r.Step();
                if (r.In(() => truthy(mine.triggered)))
                    return east;
                r.In(() => GlobalProcs.qdel(mine));
            }
            return -1;
        }
        int foot = Farthest();
        r.In(() => Waiting.NoSleep(who.set_resting(TRUE, TRUE, TRUE)));
        r.Step(10);
        Assert.Equal(Posture.Lying, r.State(who).Posture);
        Assert.InRange(Farthest() - foot, 22, 30); // 0.35 m to each side, not 0.15
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AWetFloorIsSlipperyFromItsTilesEdge()
    {
        var r = new T2Room(1705);
        r.In(() => Waiting.NoSleep(((turf_open)locate(8, 8, 1)).MakeSlippery(TURF_WET_WATER, min_wet_time: 100 * SECONDS)));
        mob_living_carbon_human who = r.Join(8, 7, "One");
        int fell = Run(r, who, 90, () => Down(r, who));
        Assert.True(Down(r, who));
        Assert.True(fell < 8 * C - 20);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ARoachIsSquashedByTheFootThatComesOntoIt()
    {
        var r = new T2Room(1706);
        mob_living_basic_cockroach roach = r.Dummy<mob_living_basic_cockroach>(8, 8);
        r.In(() =>
        {
            GlobalProcs.qdel((datum)roach.ai_controller);
            ((datum_component_squashable)roach.GetComponent(typeof(datum_component_squashable))).squash_chance = 100;
        });
        mob_living_carbon_human who = r.Join(8, 7, "One");
        bool Dead() => r.In(() => GlobalProcs.QDELETED(roach) || num(roach.stat) == DEAD);
        Run(r, who, 100, Dead);
        Assert.False(Dead());
        Run(r, who, 0, Dead);
        Assert.True(Dead());
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatIsPutUnderTheFeetWaitsUntilTheyComeBack()
    {
        var r = new T2Room(1707);
        mob_living_carbon_human who = r.Join(8, 8, "One");
        r.Step(2);
        Put<obj_item_grown_bananapeel>(r, 8, 8);
        r.Step(3);
        Assert.False(Down(r, who));
        r.Go(who, 0, 127, 0, 5);
        r.Go(who, 0, 0, 0, 2);
        Assert.False(Down(r, who));
        for (int i = 0; i < 8 && !Down(r, who); i++)
            r.Go(who, 0, -127, 0);
        Assert.True(Down(r, who));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneWhoIsPutOntoAThingStepsOnIt(bool locker)
    {
        var r = new T2Room(1708);
        mob_living_carbon_human who = r.Join(4, 4, "One");
        Put<obj_item_grown_bananapeel>(r, 8, 8);
        r.In(() =>
        {
            if (locker)
            {
                var box = Dm.@new<obj_structure_closet>(locate(10, 10, 1));
                Waiting.NoSleep(who.forceMove(box));
            }
        });
        r.Step(3);
        r.In(() => Waiting.NoSleep(who.forceMove(locate(8, 8, 1))));
        r.Step(2);
        Assert.True(Down(r, who));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OneWhoIsThrownStepsOnlyOnWhatHeLandsOn()
    {
        var r = new T2Room(1709);
        obj_effect_mine under = Put<obj_effect_mine>(r, 6, 8), at = Put<obj_effect_mine>(r, 9, 8);
        mob_living_carbon_human who = r.Join(3, 8, "One");
        r.Step(2);
        r.Command(() => Waiting.Detach(who.throw_at(locate(9, 8, 1), 7, 2)));
        r.Step(40);
        Assert.Equal((9, 8, 1), r.LocOf(who));
        Assert.False(r.In(() => truthy(under.triggered) || under.foot_on_mine != null));
        Assert.True(r.In(() => truthy(at.foot_on_mine?.resolve())));
        r.AssertNoRuntimes();
    }
}
