using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.Flight;

/// <summary>A thrown item hits the first shape on its way (ThrowLine, docs/ai/specs/real-3d.md, section 5.3), not what shares a tile with it.</summary>
public class ThrowLineTests
{
    private const double Eye = 20.8; // pixels, 1.3 m

    // Bob at (3, 8) throws a wrench along the line from his eye to a point: tiles east and north, metres over the floor.
    private static obj_item_wrench Throw(T2Room r, mob_living_carbon_human bob, atom target, double x, double y, double up = 0)
    {
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(bob.loc));
        r.In(() =>
        {
            Waiting.NoSleep(bob.put_in_hands(wrench));
            bob.throw_mode_on(THROW_MODE_TOGGLE);
        });
        double dx = (x - bob.x) * 32, dy = (y - bob.y) * 32;
        string aim = ClientSeam.AimParam(bob.x * 32, bob.y * 32, Eye, Math.Atan2(dx, dy) * 180 / Math.PI, Math.Atan2(up * 16 - Eye, Math.Sqrt(dx * dx + dy * dy)) * 180 / Math.PI);
        r.Command(() =>
        {
            FlightSeam.NoteAim(bob, params2list(aim));
            Waiting.Detach(bob.throw_item(target));
        });
        r.Step(30);
        r.In(() => Assert.Null(wrench.throwing));
        return wrench;
    }

    private static T2Room Room(ulong seed, out mob_living_carbon_human bob)
    {
        var r = new T2Room(seed);
        bob = r.Join(3, 8, "Bob", name: "bob");
        return r;
    }

    [Fact]
    public void ItFliesPastALockerAndHitsOneInItsWay()
    {
        T2Room r = Room(4450, out mob_living_carbon_human bob);
        var locker = r.In(() => Dm.@new<obj_structure_closet>(locate(5, 8, 1)));
        // through the locker's tile, 0.8 m beside its middle
        obj_item beside = Throw(r, bob, r.In(() => locate(8, 9, 1)), 8, 9);
        r.In(() => Assert.Same(locate(8, 9, 1), beside.loc));
        Assert.Equal(locker.max_integrity, r.In(() => Dm.num(locker.get_integrity())));
        obj_item at = Throw(r, bob, r.In(() => locate(8, 8, 1)), 8, 8);
        r.In(() => Assert.Same(locate(4, 8, 1), at.loc)); // before the locker's tile
        Assert.True(r.In(() => Dm.num(locker.get_integrity())) < locker.max_integrity);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ItHitsAChairItTouchesAndFliesOverALowOne()
    {
        T2Room r = Room(4451, out mob_living_carbon_human bob);
        var chair = r.In(() => Dm.@new<obj_structure_chair>(locate(5, 8, 1)));
        obj_item over = Throw(r, bob, r.In(() => locate(10, 8, 1)), 10, 8.45); // 1.1 m high there, and beside its back
        r.In(() => Assert.True(over.x > 7, "it fell at " + over.x));
        Assert.Equal(chair.max_integrity, r.In(() => Dm.num(chair.get_integrity())));
        obj_item into = Throw(r, bob, r.In(() => locate(6, 8, 1)), 5.75, 8); // a hand's breadth over the floor behind it: through its seat
        r.In(() => Assert.Same(chair.loc, into.loc));
        Assert.True(r.In(() => Dm.num(chair.get_integrity())) < chair.max_integrity);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ARailingStopsWhatFliesLowerThanIt()
    {
        T2Room r = Room(4452, out mob_living_carbon_human bob);
        var railing = r.In(() => Dm.@new<obj_structure_railing>(locate(3, 8, 1)));
        r.In(() => Waiting.NoSleep(railing.setDir(EAST)));
        r.Step(2);
        obj_item over = Throw(r, bob, r.In(() => locate(6, 8, 1)), 6, 8);
        r.In(() => Assert.Same(locate(6, 8, 1), over.loc));
        obj_item low = Throw(r, bob, r.In(() => locate(4, 8, 1)), 4, 8);
        r.In(() => Assert.Same(locate(3, 8, 1), low.loc));
        // a pane stops both
        r.In(() => qdel(railing));
        var pane = r.In(() => Dm.@new<obj_structure_window>(locate(4, 8, 1)));
        r.In(() => Waiting.NoSleep(pane.setDir(WEST)));
        r.Step(2);
        obj_item at = Throw(r, bob, r.In(() => locate(6, 8, 1)), 6, 8);
        r.In(() => Assert.Same(locate(3, 8, 1), at.loc)); // on the near side of a pane at the next tile's edge
        Assert.True(r.In(() => Dm.num(pane.get_integrity())) < pane.max_integrity);
        r.AssertNoRuntimes();
    }

    // What lies on a table's tile lies on the table, so nothing thrown comes to lie under it.
    [Fact]
    public void WhatIsThrownBetweenTheLegsOfATableComesDownBeforeIt()
    {
        T2Room r = Room(4465, out mob_living_carbon_human bob);
        var table = r.In(() => Dm.@new<obj_structure_table>(locate(6, 8, 1)));
        r.Step(2);
        obj_item under = Throw(r, bob, r.In(() => locate(6, 8, 1)), 6, 8, 0.2);
        r.In(() => Assert.Same(locate(5, 8, 1), under.loc));
        obj_item onto = Throw(r, bob, table, 6, 8, 0.75);
        r.In(() => Assert.Same(table.loc, onto.loc));
        Assert.Equal(FlightSeam.TableTopPixels, r.In(() => FlightSeam.LiesAt(r.World, onto).Lift));
        r.AssertNoRuntimes();
    }

    // The top of a flipped table is a board across its tile: an item thrown at it from behind comes down behind it, one from the other side before the tile.
    [Fact]
    public void AFlippedTableIsInTheWayFromBothSides()
    {
        T2Room r = Room(4461, out mob_living_carbon_human bob);
        var table = r.In(() => Dm.@new<obj_structure_table>(locate(6, 8, 1)));
        var cup = r.In(() => Dm.@new<obj_item_reagent_containers_cup_glass_coffee>(locate(6, 8, 1)));
        r.Step(2);
        r.In(() => Waiting.NoSleep(table.flip_table(EAST)));
        r.Step(30);
        r.In(() => Assert.Same(locate(7, 8, 1), cup.loc)); // its own flip threw it over the top
        obj_item behind = Throw(r, bob, r.In(() => locate(9, 8, 1)), 9, 8, 1);
        r.In(() => Assert.Same(table.loc, behind.loc));
        Assert.InRange(r.In(() => FlightSeam.LiesAt(r.World, behind).X), 5.9, 6.125); // right behind the top
        Assert.True(r.In(() => Dm.num(table.get_integrity())) < table.max_integrity);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(6, 8, 1))));
        r.Step(5);
        obj_item near = Throw(r, bob, r.In(() => locate(9, 8, 1)), 9, 8, 1);
        r.In(() => Assert.Same(table.loc, near.loc)); // from its own tile
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(10, 8, 1))));
        r.Step(5);
        obj_item before = Throw(r, bob, r.In(() => locate(3, 8, 1)), 3, 8, 1);
        r.In(() => Assert.Same(locate(7, 8, 1), before.loc));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AStandingManIsHitWhereHeStandsNotOnHisTile()
    {
        T2Room r = Room(4453, out mob_living_carbon_human bob);
        mob_living_carbon_human carl = r.In(() => Dm.@new<mob_living_carbon_human>(locate(6, 8, 1)));
        r.Step(2);
        obj_item beside = Throw(r, bob, r.In(() => locate(10, 9, 1)), 10, 8.95); // 0.8 m beside him, on his tile
        r.In(() => Assert.True(beside.x > 7, "it fell at " + beside.x));
        Assert.Equal(0, r.In(() => Dm.num(carl.get_brute_loss())));
        Throw(r, bob, carl, 6, 8, 1);
        Assert.True(r.In(() => Dm.num(carl.get_brute_loss())) > 0);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AThrowGoesToAPointOnTheFloorBelow()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        mob_living_carbon_human bob;
        obj_item_wrench wrench;
        using (world.Enter())
        {
            bob = Dm.@new<mob_living_carbon_human>(locate(2, 3, 2));
            wrench = Dm.@new<obj_item_wrench>(bob.loc);
            Waiting.NoSleep(bob.put_in_hands(wrench));
            bob.throw_mode_on(THROW_MODE_TOGGLE);
            // through the hole at (3, 3) to a point 3 m off on the floor 3.3 m under the eye
            FlightSeam.NoteAim(bob, params2list(ClientSeam.AimParam(2 * 32, 3 * 32, Eye, 90, -Math.Atan2(3.3, 3) * 180 / Math.PI)));
            Waiting.Detach(bob.throw_item(locate(3, 3, 1)));
        }
        world.Step(40);
        using (world.Enter())
        {
            Assert.Same(locate(3, 3, 1), wrench.loc);
            Assert.Equal(3.49, wrench.dm_flight.X0, 1);
            Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
        }
    }
}
