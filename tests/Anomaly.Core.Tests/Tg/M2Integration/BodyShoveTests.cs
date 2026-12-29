using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;

namespace Anomaly.Core.Tests.Tg.M2Integration;

/// <summary>
/// What a shoved body is shoved into (DV2013): the nearest thing or person it meets head on within two metres of its middle, wherever on the tiles they are; tg's results of it stay.
/// </summary>
public class BodyShoveTests
{
    private const int C = MotionMath.SubunitsPerTile, Radius = 45;

    private static bool Down(T2Room r, mob_living who) => truthy(r.In(() => who.IsKnockdown()));

    // A body on its tile, so many subunits off its middle.
    private static mob_living_carbon_human Body(T2Room r, int x, int y, int east = 0, int north = 0)
    {
        mob_living_carbon_human who = r.Dummy(x, y);
        ref MotionState s = ref LocomotionSeam.Seam.Of(r.World).Capsules[who.dm_id].State;
        (s.X, s.Y) = (x * C + east, y * C + north);
        return who;
    }

    private static MotionState Shove(T2Room r, mob_living shover, mob_living target)
    {
        r.In(() => Waiting.NoSleep(shover.disarm(target)));
        r.Step(Lurch.Ticks + 1);
        return r.State(target);
    }

    [Fact]
    public void AWallWithinTwoMetresKnocksDownWhereverTheTileBeginsAndOneFartherDoesNot()
    {
        var r = new T2Room(1601);
        r.In(() => Waiting.NoSleep(locate(8, 8, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE)));
        // the wall's side is at 7.5 tiles; from the far side of the tile before it: 1.65 m to go
        mob_living_carbon_human near = Body(r, 7, 8, east: -83), a = Body(r, 6, 8, east: -83);
        Assert.Equal(7 * C + 128 - Radius, Shove(r, a, near).X);
        Assert.True(Down(r, near));
        // one tile farther off it has room
        mob_living_carbon_human far = Body(r, 6, 10, east: 83), b = Body(r, 5, 10, east: 83);
        r.In(() => Waiting.NoSleep(locate(8, 10, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE)));
        Assert.Equal(7 * C + 83, Shove(r, b, far).X);
        Assert.False(Down(r, far));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AslantAlongAWallItIsNotShovedIntoIt()
    {
        var r = new T2Room(1602);
        r.In(() =>
        {
            for (int y = 7; y <= 11; y++)
                Waiting.NoSleep(locate(8, y, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
        });
        mob_living_carbon_human b = Body(r, 7, 8, east: 40), a = Body(r, 7, 8, east: -10, north: -100);
        MotionState to = Shove(r, a, b);
        Assert.Equal(7 * C + 128 - Radius, to.X);
        Assert.InRange(to.Y, 8 * C + 215, 8 * C + 240);
        Assert.False(Down(r, b));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void APersonInTheWayFallsWithTheOneWhoIsShoved(bool lies)
    {
        var r = new T2Room(1603);
        mob_living_carbon_human a = Body(r, 6, 8), b = Body(r, 7, 8), c = Body(r, 8, 8, east: -40, north: 30);
        if (lies)
        {
            r.In(() => Waiting.NoSleep(c.set_resting(TRUE, TRUE)));
            r.Step(10);
        }
        r.In(() => Waiting.NoSleep(a.disarm(b)));
        Assert.True(Down(r, b) && Down(r, c));
        r.Step(Lurch.Ticks);
        MotionState to = r.State(b);
        int east = 8 * C - 40 - to.X, north = 8 * C + 30 - to.Y;
        Assert.InRange(Math.Sqrt(east * east + north * north), 2 * Radius - 2, 2 * Radius + 3); // it got as far as them
        r.AssertNoRuntimes();
    }

    [Fact]
    public void APersonBesideTheWayIsNotMet()
    {
        var r = new T2Room(1604);
        mob_living_carbon_human a = Body(r, 6, 8), b = Body(r, 7, 8), c = Body(r, 8, 8, north: 100);
        MotionState to = Shove(r, a, b);
        Assert.False(Down(r, b) || Down(r, c));
        Assert.Equal((8 * C, 8 * C), (to.X, to.Y));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OneStandsBeforeAWindowAndIsNotShovedIntoThePersonBehindIt()
    {
        var r = new T2Room(1605);
        mob_living_carbon_human a = Body(r, 6, 8), b = Body(r, 7, 8), c = Body(r, 8, 8);
        r.In(() =>
        {
            var window = Dm.@new<obj_structure_window>(locate(7, 8, 1));
            Waiting.NoSleep(window.setDir(EAST));
            window.anchored = TRUE;
        });
        MotionState to = Shove(r, a, b);
        Assert.True(Down(r, b));
        Assert.False(Down(r, c));
        Assert.InRange(to.X, 7 * C + 40, 7 * C + 128 - Radius);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnOpenLockerTakesInWhoIsShovedOverIt()
    {
        var r = new T2Room(1606);
        obj_structure_closet locker = r.In(() =>
        {
            var made = Dm.@new<obj_structure_closet>(locate(8, 8, 1));
            Waiting.NoSleep(made.open());
            return made;
        });
        mob_living_carbon_human a = Body(r, 6, 8), b = Body(r, 7, 8);
        r.In(() => Waiting.NoSleep(a.disarm(b)));
        r.Step(Lurch.Ticks + 1);
        Assert.Same(locker, r.In(() => b.loc));
        Assert.False(truthy(locker.opened));

        // past it, more than 0.6 m from its middle, one goes on
        mob_living_carbon_human c = Body(r, 6, 10, north: 80), d = Body(r, 7, 10, north: 80);
        r.In(() => Waiting.NoSleep(Dm.@new<obj_structure_closet>(locate(8, 10, 1)).open()));
        MotionState to = Shove(r, c, d);
        Assert.Equal((8 * C, 10 * C + 80), (to.X, to.Y));
        Assert.Equal((8, 10, 1), r.LocOf(d));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ALooseLockerIsPushedAlongAndOneThatCannotGiveWayOpensOnThem()
    {
        var r = new T2Room(1607);
        obj_structure_closet Locker(int x, int y) => r.In(() => Dm.@new<obj_structure_closet>(locate(x, y, 1)));
        obj_structure_closet loose = Locker(8, 8), held = Locker(8, 10);
        r.In(() => Waiting.NoSleep(locate(9, 10, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE)));
        mob_living_carbon_human a = Body(r, 6, 8), b = Body(r, 7, 8), c = Body(r, 6, 10, east: 100), d = Body(r, 7, 10, east: 100); // (that locker has half a metre to the wall)
        MotionState to = Shove(r, a, b);
        Assert.False(Down(r, b));
        MotionState there = r.In(() => LocomotionSeam.WhereIs(r.World, loose, (turf)loose.loc));
        Assert.True(there.X > 8 * C + 50 && there.X - to.X is > 100 and < 108, $"the locker went from {8 * C} to {there.X}, who was shoved into it to {to.X}"); // (it is against them)
        Shove(r, c, d);
        Assert.True(Down(r, d));
        Assert.True(truthy(held.opened));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACreatureKnowsWhetherItsShoveWouldKnockDown()
    {
        var r = new T2Room(1608);
        r.In(() => Waiting.NoSleep(locate(8, 8, 1).ChangeTurf(typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE)));
        mob_living_carbon_human a = Body(r, 6, 8), b = Body(r, 7, 8), c = Body(r, 6, 10), d = Body(r, 7, 10);
        var check = r.In(() => Dm.@new<datum_bt_node_decorator_target_can_be_shove_stunned>());
        Assert.True(truthy(r.In(() => Waiting.NoSleep(check.shove_will_knockdown(a, b)))));
        Assert.False(truthy(r.In(() => Waiting.NoSleep(check.shove_will_knockdown(c, d)))));
        Assert.False(r.State(b).Lurch.Active || r.State(d).Lurch.Active); // it only asked
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AMechOrAHulkDrivesABodyStraightAwayAndAVortexPullsItUpToItsMiddle()
    {
        var r = new T2Room(1609);
        mob_living_carbon_human a = Body(r, 6, 8, north: 60), b = Body(r, 7, 8);
        Assert.True(r.In(() => LocomotionSeam.PushAway(b, a, 2)));
        r.Step(Lurch.Ticks);
        MotionState to = r.State(b);
        double length = Math.Sqrt(256 * 256 + 60 * 60);
        Assert.InRange(to.X - 7 * C - 512 * 256 / length, -3, 3);
        Assert.InRange(to.Y - 8 * C + 512 * 60 / length, -3, 3);

        mob_living_carbon_human c = Body(r, 5, 12, north: 40);
        Assert.True(r.In(() => LocomotionSeam.PushToward(c, locate(6, 12, 1), 3)));
        r.Step(Lurch.Ticks);
        Assert.InRange(r.State(c).X - 6 * C, -3, 1);
        Assert.InRange(r.State(c).Y - 12 * C, -1, 3);
        r.AssertNoRuntimes();
    }
}
