using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.MultiZ;

/// <summary>
/// How far a hand reaches (Reach, docs/ai/specs/real-3d.md, section 5.2): so many metres from the eye to the nearest point of a thing, whatever the tiles and the floors,
/// past what tg's hand does not pass. Metres east and north are counted from the corner of the map's first tile: tile x spans 2x - 2 to 2x. Most tests set 3 metres.
/// </summary>
public class ReachInMetresTests
{
    private static AudioRoom Room(ulong seed, out mob_living_carbon_human bob, float hand = 3f)
    {
        var r = new AudioRoom(14, 7, seed: seed);
        Reach.SetHand(r.World, hand);
        r.Step(20);
        r.In(() => LocomotionSeam.Install(r.World));
        bob = Body(r.World, r.Join(5, 4, "Bob"));
        return r;
    }

    private static mob_living_carbon_human Body(World world, mob_living_carbon_human who)
    {
        using (world.Enter())
            LocomotionSeam.Register(who);
        world.Step(4);
        return who;
    }

    /// <summary>Puts a body at a point of the tile it is on.</summary>
    private static void Put(World world, mob_living who, double east, double north)
    {
        LocomotionSeam.Capsule body = LocomotionSeam.Seam.Of(world).Capsules[who.dm_id];
        (body.State.X, body.State.Y) = ((int)((east + 1) * 128), (int)((north + 1) * 128));
        Assert.Equal(((int)who.x, (int)who.y), (body.State.TileX, body.State.TileY));
    }

    private static bool Reaches(World world, mob_living who, atom thing, double east, double north, float? tiles = null)
    {
        using World.Scope _ = world.Enter();
        Put(world, who, east, north);
        return Dm.truthy(Waiting.NoSleep(thing.IsReachableBy(who, tiles)));
    }

    [Fact]
    public void AHandReachesTwoMetresFromTheEyeAndAsFarAsItIsSetTo()
    {
        AudioRoom r = Room(9200, out mob_living_carbon_human bob, Reach.DefaultHand);
        Assert.Equal(2f, Reach.HandOf(new World()));
        obj_item_wrench beside = r.In(() => Dm.@new<obj_item_wrench>(locate(6, 4, 1))), two = r.In(() => Dm.@new<obj_item_wrench>(locate(7, 4, 1)));
        Assert.True(Reaches(r.World, bob, beside, 9, 7)); // from the middle of one tile to what lies in the middle of the next
        Assert.False(Reaches(r.World, bob, beside, 8.8, 7));
        Assert.False(Reaches(r.World, bob, two, 9, 7));
        Assert.True(Reaches(r.World, bob, two, 9, 7, 2)); // a long weapon reaches 2 m further
        Assert.False(Reaches(r.World, bob, two, 8.7, 7, 2));
        Reach.SetHand(r.World, 2.4f);
        Assert.True(Reaches(r.World, bob, beside, 8.8, 7));
        Assert.True(Reaches(r.World, bob, two, 8.7, 7, 2));
        Reach.SetHand(r.World, 1.5f);
        Assert.False(Reaches(r.World, bob, beside, 9, 7));
        Assert.Throws<ArgumentOutOfRangeException>(() => Reach.SetHand(r.World, 0.5f));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheLampInTheUpperHalfOfATallRoomIsReachedFromATableOnly()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        mob_living_carbon_human bob;
        obj_machinery_light lamp;
        using (world.Enter())
        {
            LocomotionSeam.Install(world);
            Waiting.NoSleep(((turf)locate(3, 4, 2)).ChangeTurf(typeof(turf_open_openspace)));
            lamp = Dm.@new<obj_machinery_light_directional_north>(locate(3, 4, 2));
            bob = Dm.@new<mob_living_carbon_human>(locate(3, 4, 1));
        }
        Body(world, bob);
        Assert.False(Reaches(world, bob, lamp, 5, 7.6)); // right under it
        OntoATable(world, bob, 3, 4);
        Assert.True(Reaches(world, bob, lamp, 5, 7.6));
        Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
    }

    private static void OntoATable(World world, mob_living who, int x, int y)
    {
        using (world.Enter())
        {
            Dm.@new<obj_structure_table>(locate(x, y, 1));
            Waiting.NoSleep(who.forceMove(locate(x, y - 1, 1)));
            Waiting.NoSleep(who.forceMove(locate(x, y, 1)));
        }
        world.Step(15);
        Assert.Equal(96, LocomotionSeam.Seam.Of(world).Capsules[who.dm_id].State.Height);
    }

    /// <summary>1.3 m over a table is over the ceiling of a room two metres high, whether a floor is above or nothing: the hand starts from under it.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OneWhoStandsOnATableInALowRoomReachesWhatIsBesideIt(bool floorAbove)
    {
        TgTestWorld.Log log = null;
        World world = floorAbove ? T2Maps.Boot("multiz", out log) : null;
        mob_living_carbon_human bob;
        if (floorAbove)
        {
            using (world.Enter())
            {
                LocomotionSeam.Install(world);
                bob = Dm.@new<mob_living_carbon_human>(locate(2, 3, 1));
            }
            Body(world, bob);
        }
        else
            world = Room(9207, out bob, Reach.DefaultHand).World;
        obj_machinery_computer_operating console;
        obj_item_wrench wrench;
        (int x, int y) = ((int)bob.x, (int)bob.y);
        using (world.Enter())
            (console, wrench) = (Dm.@new<obj_machinery_computer_operating>(locate(x, y - 1, 1)), Dm.@new<obj_item_wrench>(locate(x + 1, y, 1)));
        OntoATable(world, bob, x, y);
        (double east, double north) = (2 * x - 1, 2 * y - 1);
        Assert.True(Reaches(world, bob, console, east, north));
        Assert.False(Reaches(world, bob, wrench, east, north)); // on the floor, 1.6 m under the eye
        Assert.True(Reaches(world, bob, wrench, east + 0.64, north));
        using (world.Enter())
        {
            Assert.True(Reach.From((turf)bob.loc, bob, console));
            Assert.False(Reach.From((turf)bob.loc, bob, wrench));
            Assert.True(Reach.From((turf)bob.loc, bob, wrench, 0.64f));
        }
        Assert.True((log?.Runtimes.Count ?? 0) == 0, string.Join("\n", log?.Runtimes ?? []));
    }

    /// <summary>An item on a rack or in an open closet is drawn on a shelf of it, whatever its own offset on the tile is: one takes it where one sees it.</summary>
    [Fact]
    public void WhatLiesOnAShelfIsReachedWhereverOnTheShelvesItIs()
    {
        AudioRoom r = Room(9208, out mob_living_carbon_human bob, Reach.DefaultHand);
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(6, 4, 1))), stored = r.In(() => Dm.@new<obj_item_wrench>(locate(4, 4, 1)));
        r.In(() => (wrench.pixel_x, stored.pixel_x) = (14, -14)); // 0.9 m farther off than the middle of the tile
        Assert.False(Reaches(r.World, bob, wrench, 9, 7));
        Assert.False(Reaches(r.World, bob, stored, 9, 7));
        obj_structure_rack rack = r.In(() => Dm.@new<obj_structure_rack>(locate(6, 4, 1)));
        obj_structure_closet closet = r.In(() => Dm.@new<obj_structure_closet>(locate(4, 4, 1)));
        r.In(() =>
        {
            Waiting.NoSleep(stored.forceMove(closet));
            Waiting.Detach(closet.open(null, force: TRUE));
            stored.pixel_x = -14;
        });
        r.Step(10);
        Assert.Same(closet, stored.dm_lies_in);
        Assert.True(Reaches(r.World, bob, wrench, 9, 7));
        Assert.True(Reaches(r.World, bob, stored, 9, 7));
        r.In(() => qdel(rack));
        r.Step(2);
        Assert.False(Reaches(r.World, bob, wrench, 9, 7));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AHandReachesThreeMetresFromTheEyeWhateverTheTiles()
    {
        AudioRoom r = Room(9201, out mob_living_carbon_human bob);
        obj_item_wrench two = r.In(() => Dm.@new<obj_item_wrench>(locate(7, 4, 1))), corner = r.In(() => Dm.@new<obj_item_wrench>(locate(6, 5, 1)));
        r.In(() => (corner.pixel_x, corner.pixel_y) = (12, 12));
        Assert.False(Reaches(r.World, bob, two, 9, 7));
        Assert.True(Reaches(r.World, bob, two, 9.9, 7)); // two tiles away, its side 2.85 m off
        Assert.True(Reaches(r.World, bob, corner, 9.5, 7.5));
        Assert.False(Reaches(r.World, bob, corner, 8.1, 6.1)); // on the next tile, 4.8 m off
        // a long weapon's two tiles are 5 metres
        obj_item_wrench far = r.In(() => Dm.@new<obj_item_wrench>(locate(8, 4, 1)));
        Assert.False(Reaches(r.World, bob, far, 9.9, 7));
        Assert.True(Reaches(r.World, bob, far, 9.9, 7, 2));
        Assert.False(Reaches(r.World, bob, far, 9, 7, 2));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void NothingIsReachedThroughGlassAndAMachineOrATableIsReachedOver()
    {
        AudioRoom r = Room(9202, out mob_living_carbon_human bob);
        obj_item_wrench wrench = r.In(() => Dm.@new<obj_item_wrench>(locate(7, 4, 1)));
        r.In(() => wrench.pixel_x = -12);
        foreach (Type over in new[] { typeof(obj_structure_table), typeof(obj_machinery_vending_cola), typeof(obj_structure_closet) })
        {
            var between = (obj)r.In(() => Dm.@new(over, locate(6, 4, 1)));
            r.Step(2);
            Assert.True(Reaches(r.World, bob, wrench, 9.8, 7), over.Name);
            r.In(() => qdel(between));
        }
        foreach (Type through in new[] { typeof(obj_structure_window_reinforced_fulltile), typeof(obj_structure_grille), typeof(obj_machinery_door_airlock_glass) })
        {
            var between = (obj)r.In(() => Dm.@new(through, locate(6, 4, 1)));
            r.Step(2);
            Assert.False(Reaches(r.World, bob, wrench, 9.8, 7), through.Name);
            Assert.False(Reaches(r.World, bob, wrench, 9.8, 7, 2), through.Name);
            Assert.True(Reaches(r.World, bob, between, 9.8, 7), through.Name); // itself it is
            r.In(() => qdel(between));
        }
        // a pane on the west edge of the thing's own tile: in the way from the west, not from the north
        obj_item_wrench near = r.In(() => Dm.@new<obj_item_wrench>(locate(6, 4, 1)));
        r.In(() => Waiting.NoSleep(Dm.@new<obj_structure_window_reinforced>(locate(6, 4, 1)).setDir(WEST)));
        r.Step(2);
        Assert.False(Reaches(r.World, bob, near, 9, 7));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(6, 5, 1))));
        r.Step(2);
        Assert.True(Reaches(r.World, bob, near, 11, 9));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnAlarmIsReachedThroughAnOpeningUpAndDownAndNotThroughAFloor()
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        Reach.SetHand(world, 3f);
        mob_living_carbon_human bob;
        obj_machinery_firealarm above, below, overFloor, underFloor;
        using (world.Enter())
        {
            LocomotionSeam.Install(world);
            Waiting.NoSleep(((turf)locate(2, 2, 2)).ChangeTurf(typeof(turf_open_openspace)));
            above = Dm.@new<obj_machinery_firealarm_directional_west>(locate(2, 2, 2));
            below = Dm.@new<obj_machinery_firealarm_directional_west>(locate(2, 2, 1));
            overFloor = Dm.@new<obj_machinery_firealarm_directional_west>(locate(2, 4, 2));
            underFloor = Dm.@new<obj_machinery_firealarm_directional_west>(locate(2, 4, 1));
            bob = Dm.@new<mob_living_carbon_human>(locate(2, 2, 1));
        }
        Body(world, bob);
        void Go(int x, int y, int z)
        {
            using (world.Enter())
                Waiting.NoSleep(bob.forceMove(locate(x, y, z)));
            world.Step(2);
        }
        Assert.True(Reaches(world, bob, above, 3.5, 3));
        Assert.True(Reaches(world, bob, below, 3.5, 3));
        Go(3, 2, 1);
        Assert.True(Reaches(world, bob, above, 4.3, 3)); // from beside the opening, under the floor
        Assert.False(Reaches(world, bob, above, 5, 3));
        Go(2, 4, 1);
        Assert.True(Reaches(world, bob, underFloor, 3, 7));
        Assert.False(Reaches(world, bob, overFloor, 3, 7)); // 2 m away, the floor in between
        Go(3, 2, 2);
        Assert.True(Reaches(world, bob, below, 4.1, 3)); // from the opening's edge down to the wall across it
        Assert.False(Reaches(world, bob, below, 5, 3));
        Go(2, 4, 2);
        Assert.True(Reaches(world, bob, overFloor, 3, 7));
        Assert.False(Reaches(world, bob, underFloor, 3, 7));
        Assert.True(log.Runtimes.Count == 0, string.Join("\n", log.Runtimes));
    }

    [Fact]
    public void AnOpenWindowWorksWhereAHandReachesShows2MetresFurtherAndCloses8MetresFurther()
    {
        AudioRoom r = Room(9203, out mob_living_carbon_human bob, 2f);
        obj_machinery_vending_cola machine = r.In(() => Dm.@new<obj_machinery_vending_cola>(locate(12, 4, 1)));
        r.Step(2);
        float From(int x) => r.In(() =>
        {
            Waiting.NoSleep(bob.forceMove(locate(x, 4, 1)));
            return Dm.num(bob.shared_living_ui_distance(machine, FALSE));
        });
        // its near side is about 1.4 m from the middle of its tile's neighbour
        Assert.Equal((UI_INTERACTIVE, UI_UPDATE, UI_DISABLED, UI_DISABLED, UI_CLOSE), (From(11), From(10), From(9), From(7), From(5)));
        Reach.SetHand(r.World, 4f);
        Assert.Equal((UI_INTERACTIVE, UI_UPDATE, UI_DISABLED), (From(10), From(9), From(7)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ALongActionGoesOnOverATilesEdgeAndEndsHalfAMetreFromWhereItBegan()
    {
        AudioRoom r = Room(9204, out mob_living_carbon_human bob);
        obj_structure_closet closet = r.In(() => Dm.@new<obj_structure_closet>(locate(6, 5, 1)));
        object done = null;
        async DmTask Act() => done = await do_after(bob, 40, target: closet);
        uint seq = 0;
        void Walk()
        {
            r.In(() => LocomotionSeam.SetFrame(bob, new MotionInput(++seq, 127, 0, 0, MotionInputFlags.None)));
            r.Step();
        }
        r.In(() => LocomotionSeam.SetOwnSpeed(bob, 0.25f));
        double East() => r.In(() => LocomotionSeam.TryGetState(r.World, bob.dm_id, out MotionState s, out _) ? s.X / 128.0 - 1 : 0);

        r.In(() => Put(r.World, bob, 9.98, 7));
        r.In(() => Waiting.Detach(Act()));
        for (int i = 0; i < 20 && bob.x < 6; i++)
            Walk();
        Assert.InRange(East(), 10, 10.4);
        r.In(() => LocomotionSeam.SetFrame(bob, new MotionInput(++seq, 0, 0, 0, MotionInputFlags.None)));
        r.Step(5);
        Assert.Null(done); // on another tile, a little way on
        r.Step(90);
        Assert.True(Dm.truthy(done));

        done = null;
        double from = East();
        r.In(() => Waiting.Detach(Act()));
        for (int i = 0; i < 40 && done == null; i++)
            Walk();
        Assert.Equal(6, bob.x); // on the same tile
        Assert.False(Dm.truthy(done));
        Assert.InRange(East() - from, 0.5, 1.2);
        r.AssertNoRuntimes();
    }
}
