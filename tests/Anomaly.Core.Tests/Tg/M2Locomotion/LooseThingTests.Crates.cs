using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M2Locomotion;

// What lies in an open crate or locker, or on a rolling table, goes where that goes.
public partial class LooseThingTests
{
    // An open crate or locker, and two things that came out of it as it opened: they lie in it.
    private static (T Crate, obj_item[] Items) Opened<T>(T2Room r, mob_living who, int x, int y, int z = 1) where T : obj_structure_closet
    {
        var crate = Make<T>(r, x, y, z);
        obj_item[] items = r.In(() => new obj_item[] { Dm.@new<obj_item_wrench>(crate), Dm.@new<obj_item_screwdriver>(crate) });
        r.In(() => Waiting.NoSleep(crate.open(who, force: TRUE)));
        r.Step(2);
        AssertIn(r, crate, items);
        return (crate, items);
    }

    // For tg each is on its tile, and for a hand and in the clients' pictures it is where that is.
    private static void AssertIn(T2Room r, atom_movable crate, params obj_item[] items)
        => r.In(() =>
        {
            MotionState at = LocomotionSeam.WhereIs(r.World, crate, (turf)crate.loc);
            foreach (obj_item item in items)
            {
                (double x, double y, double lift) = FlightSeam.LiesAt(r.World, item);
                Assert.True(item.dm_lies_in == crate && item.loc == crate.loc, $"{item.name} on ({item.x}, {item.y}, {item.z}) lies in {item.dm_lies_in?.name}, {crate.name} is on ({crate.x}, {crate.y}, {crate.z})");
                double off = Math.Max(Math.Abs(x - at.X / (double)C), Math.Abs(y - at.Y / (double)C)), up = lift - at.Height / 8.0 - (crate is obj_structure_table ? FlightSeam.TableTopPixels : 0);
                Assert.True(off <= (crate is obj_structure_table ? 0.45 : 0.18) + 1e-6 && Math.Abs(up) < 1e-6, $"{item.name} lies at ({x:F2}, {y:F2}) {lift:F1} px up, {crate.name} is at {At(in at)}");
            }
        });

    private static void AssertOut(T2Room r, params obj_item[] items) => r.In(() => Assert.All(items, i => Assert.Null(i.dm_lies_in)));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatLiesInAnOpenCrateGoesWithItAndWhatLiesOnTheFloorStays(bool locker)
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 5, 8);
        (obj_structure_closet crate, obj_item[] items) = locker ? Opened<obj_structure_closet>(r, bob, 4, 8) : Opened<obj_structure_closet_crate>(r, bob, 4, 8);
        var crowbar = Make<obj_item_crowbar>(r, 8, 8);
        var sheets = Make<obj_item_stack_sheet_iron>(r, 9, 8);
        var more = r.In(() => Dm.@new<obj_item_stack_sheet_iron>(crate.loc));
        r.In(() => LocomotionSeam.NoteInto(more, crate, put: true));
        r.Step(2);
        AssertIn(r, crate, more);
        Pull(r, bob, crate);
        for (int i = 0; i < (locker ? 90 : 42); i++)
        {
            r.Go(bob, 127, 0, T2Room.Yaw(EAST));
            AssertIn(r, crate, [.. items, more]);
        }
        Assert.True(Where(r, crate).TileX >= 11, At(Where(r, crate)));
        AssertOut(r, crowbar, sheets);
        r.In(() =>
        {
            Assert.Same(locate(8, 8, 1), crowbar.loc);
            Assert.Same(locate(9, 8, 1), sheets.loc); // (tg would have put the two heaps together)
            Assert.Equal(1f, Dm.num(sheets.amount));
        });

        // one is taken out, the others go into it as it shuts, and lie in it again as it opens
        r.In(() => Waiting.NoSleep(bob.stop_pulling()));
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_hands(items[0])))));
        r.Step(2);
        AssertOut(r, items[0]);
        AssertIn(r, crate, items[1], more);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(crate.close(bob)))));
        r.Step(2);
        AssertOut(r, items[1], more);
        r.In(() => Assert.Same(crate, items[1].loc));
        r.In(() => Waiting.NoSleep(crate.open(bob, force: TRUE)));
        r.Step(2);
        AssertIn(r, crate, items[1], more);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ALockerShutsBesideAnotherOnItsTileButNotInIt()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 8, 7);
        (obj_structure_closet one, obj_item[] inOne) = Opened<obj_structure_closet>(r, bob, 8, 8);
        var other = Make<obj_structure_closet>(r, 8, 8);
        r.Step(20); // (its door has swung open)
        r.In(() => Assert.False(Dm.truthy(Waiting.NoSleep(one.close(bob)))));

        Pull(r, bob, other);
        while (Where(r, other).Y < 8.35 * C)
            r.Go(bob, 0, 127, T2Room.Yaw(NORTH));
        r.Go(bob, 0, 0, T2Room.Yaw(NORTH), 5);
        string at = $"{At(Where(r, one))} and {At(Where(r, other))}";
        r.In(() => Assert.True(one.loc == other.loc, at));
        obj_item inOther = r.In(() => Dm.@new<obj_item_crowbar>(other));
        r.In(() => Waiting.NoSleep(other.open(bob, force: TRUE)));
        r.Step(2);
        AssertIn(r, one, inOne);
        AssertIn(r, other, inOther);
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(one.close(bob))), at));
        r.Step(2);
        r.In(() => Assert.All(inOne, i => Assert.Same(one, i.loc)));
        AssertIn(r, other, inOther); // (it lies in that one)
        r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(other.close(bob))), at));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ALockerStopsAtAnOpenOneThatItsPullerWalksThrough()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 5, 8);
        var stands = Make<obj_structure_closet>(r, 8, 8);
        r.In(() =>
        {
            Waiting.NoSleep(stands.set_anchored(TRUE));
            Waiting.NoSleep(stands.open(bob, force: TRUE));
        });
        var locker = Make<obj_structure_closet>(r, 4, 8);
        r.Step(20); // (its door has swung open)
        Pull(r, bob, locker);
        for (int i = 0; i < 50; i++)
        {
            r.Go(bob, 127, 0, T2Room.Yaw(EAST));
            r.In(() => Assert.False(AtomShapes.StandInEachOther(stands, locker), At(Where(r, locker))));
        }
        Assert.True(Where(r, locker).X > 7 * C && r.State(bob).X > 8 * C, $"{At(Where(r, locker))} behind {At(r.State(bob))}");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACrateOpensBesideSomebodyOnItsTileButNotUnderHim()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 8, 7);
        while (r.State(bob).Y < 7.6 * C)
            r.Go(bob, 0, 127, T2Room.Yaw(NORTH));
        r.Go(bob, 0, 0, T2Room.Yaw(NORTH), 5);
        obj_structure_closet_crate crate = Make<obj_structure_closet_crate>(r, 8, 8), under = Make<obj_structure_closet_crate>(r, 12, 8);
        r.In(() =>
        {
            Assert.True(bob.loc == crate.loc, At(r.State(bob)));
            Assert.True(Dm.truthy(Waiting.NoSleep(crate.open(bob))), At(r.State(bob)));
            Waiting.NoSleep(bob.forceMove(under.loc));
        });
        r.Step(2);
        r.In(() => Assert.False(Dm.truthy(Waiting.NoSleep(under.open(bob)))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatLiesInAnOpenCrateFallsWithIt()
    {
        T2Room r = Room(levels: 2);
        r.In(() =>
        {
            foreach ((int x, int y) in new[] { (8, 4), (9, 4), (8, 5), (9, 5) })
            {
                Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_openspace)));
                ((turf_open)locate(x, y, 2)).air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
            }
        });
        mob_living_carbon_human bob = Bob(r, 5, 5);
        (obj_structure_closet_crate crate, obj_item[] items) = Opened<obj_structure_closet_crate>(r, bob, 8, 7, 2);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(8, 8, 2))));
        r.Step(3);
        for (int i = 0; i < 80; i++)
        {
            r.Go(bob, 0, (sbyte)(i < 14 ? -127 : 0), T2Room.Yaw(SOUTH));
            AssertIn(r, crate, items);
        }
        MotionState end = Where(r, crate);
        Assert.True((end.Z, end.Height, end.VelH) == (1, 0, 0), At(in end));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheWindTakesTheCrateNotWhatLiesInIt()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 5, 5);
        (obj_structure_closet_crate crate, obj_item[] items) = Opened<obj_structure_closet_crate>(r, bob, 5, 8);
        var crowbar = Make<obj_item_crowbar>(r, 5, 9);
        for (int i = 0; i < 60; i++)
        {
            if (i < 40 && i % 10 == 0)
                r.In(() =>
                {
                    foreach (atom_movable thing in new atom_movable[] { crate, items[0], items[1], crowbar })
                        thing.experience_pressure_difference(200f, EAST);
                });
            r.Step();
            AssertIn(r, crate, items);
        }
        Assert.True(Where(r, crate).TileX >= 7, At(Where(r, crate)));
        Assert.True(r.In(() => (int)crowbar.x) >= 7);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatComesToRestWithinItsWallsLiesInItAndWhatLiesBesideThemDoesNot()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 5, 5);
        var crate = Make<obj_structure_closet_crate>(r, 8, 8);
        r.In(() => Waiting.NoSleep(crate.open(bob, force: TRUE)));
        obj_item inside = Make<obj_item_wrench>(r, 8, 8), beside = Make<obj_item_crowbar>(r, 8, 8), given = r.In(() => Dm.@new<obj_item_screwdriver>(bob.loc));
        r.In(() =>
        {
            (inside.pixel_x, inside.pixel_y, beside.pixel_x, beside.pixel_y) = (3, 2, 0, 14);
            FlightSeam.LetFall(inside, 20f);
            FlightSeam.LetFall(beside, 20f);
        });
        r.Step(30);
        AssertIn(r, crate, inside);
        AssertOut(r, beside);

        // what a hand puts into it lies in it too
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(8, 7, 1))));
        r.Step(3);
        r.In(() =>
        {
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(given))));
            Waiting.NoSleep(crate.item_interaction(bob, given, Dm.list()));
        });
        r.Step(3);
        AssertIn(r, crate, inside, given);

        // and all of it lies on the floor when the crate is gone
        r.In(() => qdel(crate));
        r.Step(3);
        AssertOut(r, inside, given);
        r.In(() => Assert.All(new[] { inside, given }, i => Assert.True(i.loc == locate(8, 8, 1) && FlightSeam.LiesAt(r.World, i).Lift == 0)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ARollingTableTakesAlongWhatIsPutOnItAndNotTheOneWhoDragsIt()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 5, 8);
        var table = Make<obj_structure_table_rolling>(r, 4, 8);
        obj_item wrench = Make<obj_item_wrench>(r, 5, 8), crowbar = Make<obj_item_crowbar>(r, 8, 8);
        r.In(() =>
        {
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(wrench))));
            Waiting.NoSleep(table.table_place_act(bob, wrench, Dm.list(Dm.kv(ICON_X, "24"), Dm.kv(ICON_Y, "12"))));
        });
        var screwdriver = Make<obj_item_screwdriver>(r, 4, 8);
        r.In(() =>
        {
            (screwdriver.pixel_x, screwdriver.pixel_y) = (9, -6);
            FlightSeam.LetFall(screwdriver, 28f);
            (screwdriver.pixel_x, screwdriver.pixel_y) = (0, 0);
        });
        r.Step(20);
        AssertIn(r, table, wrench, screwdriver);
        r.In(() => Assert.Equal((9f, -6f), (Dm.num(screwdriver.pixel_x), Dm.num(screwdriver.pixel_y)))); // where it came down
        Pull(r, bob, table);
        for (int i = 0; i < 42; i++)
        {
            MotionState was = r.State(bob);
            r.Go(bob, 127, 0, T2Room.Yaw(EAST));
            AssertIn(r, table, wrench, screwdriver);
            Assert.True(Apart(r.State(bob), was) < 60, $"tick {i}: from {At(in was)} to {At(r.State(bob))}"); // (tg takes everybody on its tile along)
            r.In(() => Assert.Equal(0, FlightSeam.LiesAt(r.World, crowbar).Lift)); // it rolls over that
        }
        Assert.True(Where(r, table).TileX >= 10, At(Where(r, table)));
        r.In(() => Assert.Same(locate(8, 8, 1), crowbar.loc));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void ARollingTableCarriesWhoIsOnItEvenly(bool lies, bool pushed)
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 6, 8), carol = Bob(r, 8, 11, "carol");
        var table = Make<obj_structure_table_rolling>(r, pushed ? 7 : 5, 8);
        r.In(() =>
        {
            if (lies)
                Waiting.NoSleep(carol.set_resting(TRUE, TRUE, TRUE));
            Waiting.NoSleep(carol.forceMove(table.loc));
        });
        r.Step(5);
        int top = r.State(carol).Height;
        Assert.InRange(top, 90, 100);
        if (!pushed)
            Pull(r, bob, table);
        (int X, int Y) on = (r.State(carol).X - Where(r, table).X, r.State(carol).Y - Where(r, table).Y);
        var way = new List<string>();
        for (int i = 0; i < 36; i++)
        {
            r.Go(bob, 127, 0, T2Room.Yaw(EAST));
            (MotionState who, MotionState at) = (r.State(carol), Where(r, table));
            way.Add($"{i}: bob {At(r.State(bob))}, carol {At(in who)}, table {At(in at)}");
            Assert.True((who.X - at.X, who.Y - at.Y) == on && who.Height == top, $"not at {on} over it:\n{string.Join('\n', way)}");
            r.In(() => Assert.True(get_dist(carol, table) <= 1, string.Join('\n', way)));
        }
        Assert.True(Where(r, table).TileX >= (pushed ? 11 : 9), string.Join('\n', way));

        // of their own accord they walk off it, and it goes on without them
        if (!lies)
        {
            for (int i = 0; i < 10; i++)
                r.Go(carol, 0, 127, T2Room.Yaw(NORTH));
            r.Go(carol, 0, 0, T2Room.Yaw(NORTH));
            r.Step(20);
            Assert.Equal(0, r.State(carol).Height);
        }
        r.AssertNoRuntimes();
    }
}
