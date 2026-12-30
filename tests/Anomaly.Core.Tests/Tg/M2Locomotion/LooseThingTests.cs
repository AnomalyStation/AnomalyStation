using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tests.Tg.Wave4.Integration;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.M2Locomotion;

/// <summary>
/// What nobody bolted down goes along with the step of a body (docs/ai/specs/real-3d-things.md): on a rope behind the one who drags it, before the one who walks against it, each
/// by its own box, and tg's Move follows over the borders of the tiles.
/// </summary>
public partial class LooseThingTests
{
    private const int C = MotionMath.SubunitsPerTile;

    // At the server's speed: a man runs 6.7 m/s, 43 subunits a tick.
    private static T2Room Room(int levels = 1)
    {
        var r = new T2Room(4411, levels);
        r.In(() =>
        {
            LocomotionSeam.SetSpeedScale(r.World, 0.5f);
            for (int z = 1; z <= levels; z++)
                foreach (turf_open t in Dm.each<turf_open>(block(locate(1, 1, z), locate(world.maxx, world.maxy, z))))
                    t.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture; // (no wind)
        });
        return r;
    }

    private static mob_living_carbon_human Bob(T2Room r, int x, int y, string name = "bob")
    {
        mob_living_carbon_human bob = r.Join(x, y, name);
        r.In(() => ADD_TRAIT(bob, TRAIT_GODMODE, "test")); // (there is no air)
        r.Step(2);
        return bob;
    }

    private static T Make<T>(T2Room r, int x, int y, int z = 1) where T : atom_movable => r.In(() => Dm.@new<T>(locate(x, y, z)));

    private static void Walls(T2Room r, params (int X, int Y)[] tiles)
        => r.In(() =>
        {
            foreach ((int x, int y) in tiles)
                Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_closed_wall)));
        });

    private static void Pull(T2Room r, mob_living who, atom_movable what)
    {
        r.In(() =>
        {
            Waiting.NoSleep(who.start_pulling(what));
            Assert.Same(what, who.pulling);
        });
        r.Step();
    }

    private static MotionState Where(T2Room r, atom_movable thing) => r.In(() => LocomotionSeam.WhereIs(r.World, thing, (turf)thing.loc));

    private static MotionState StateOf(T2Room r, atom_movable what) => what is mob_living mob ? r.State(mob) : Where(r, what);

    private static string At(in MotionState s) => $"({s.X / (float)C:F2}, {s.Y / (float)C:F2}, {s.Z}) high {s.Height}";

    private static double Apart(in MotionState a, in MotionState b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));

    // The box of a loose thing where it is, in subunits.
    private static (int West, int South, int East, int North) Box(T2Room r, obj thing)
    {
        MotionState at = Where(r, thing);
        WalkBox box = r.In(() => ShapeIndex.Of(r.World).Loose.TryGet(thing.dm_id, out _, out MotionParams p) ? p.Cargo.Box : throw new InvalidOperationException($"{thing.name} is not loose"));
        return (at.X + box.West, at.Y + box.South, at.X + box.East, at.Y + box.North);
    }

    // Walks a tick at a time and keeps where the walker and the things are after each, with tg's tile of each under its middle or beside it (it leans where
    // tg does not let it onto the next one: who pushes a crate is a tile behind it for tg).
    private static List<(MotionState Who, MotionState What)> Go(T2Room r, mob_living who, float dir, int ticks, atom_movable what)
    {
        (sbyte east, sbyte north) = dir switch { NORTH => ((sbyte)0, (sbyte)127), SOUTH => ((sbyte)0, (sbyte)-127), EAST => ((sbyte)127, (sbyte)0), _ => ((sbyte)-127, (sbyte)0) };
        var way = new List<(MotionState, MotionState)> { (r.State(who), StateOf(r, what)) };
        for (int i = 0; i < ticks; i++)
        {
            r.Go(who, east, north, T2Room.Yaw(dir));
            way.Add((r.State(who), StateOf(r, what)));
            foreach ((atom_movable one, MotionState at) in new (atom_movable, MotionState)[] { (who, way[^1].Item1), (what, way[^1].Item2) })
            {
                (int x, int y, int z) = r.In(() => ((int)one.x, (int)one.y, (int)one.z));
                Assert.True(z == at.Z && Math.Abs(x - at.TileX) <= 1 && Math.Abs(y - at.TileY) <= 1, $"tick {i}: tg has {one.name} on ({x}, {y}, {z}), it is at {At(in at)}\n{Trace(way)}");
            }
        }
        return way;
    }

    private static string Trace(IEnumerable<(MotionState Who, MotionState What)> way) => string.Join("\n", way.Select((s, i) => $"{i}: who {At(s.Who)}, what {At(s.What)}, apart {Apart(s.Who, s.What) / 128:F2} m"));

    [Fact]
    public void ACrateFollowsOnItsRopeAndRoundACorner()
    {
        T2Room r = Room();
        Walls(r, [.. Enumerable.Range(2, 7).Select(x => (x, 6)), .. Enumerable.Range(2, 9).Select(x => (x, 4)), .. Enumerable.Range(4, 8).Select(y => (10, y)), .. Enumerable.Range(6, 6).Select(y => (8, y))]);
        mob_living_carbon_human bob = Bob(r, 5, 5);
        var crate = Make<obj_structure_closet_crate>(r, 4, 5);
        Pull(r, bob, crate);
        var way = Go(r, bob, EAST, 32, crate);
        way.AddRange(Go(r, bob, NORTH, 34, crate).Skip(1));
        string trace = Trace(way);

        MotionState end = way[^1].What;
        Assert.True(end.TileX == 9 && end.TileY >= 9, trace);
        r.In(() => Assert.Same(crate, bob.pulling));
        for (int i = 1; i < way.Count; i++)
        {
            double went = Apart(way[i].What, way[i - 1].What), walked = Apart(way[i].Who, way[i - 1].Who);
            Assert.True(went <= walked * 1.25 + 4, $"tick {i}: {went:F0} subunits at once while Bob went {walked:F0}\n{trace}"); // (no jump)
            Assert.True(Apart(way[i].Who, way[i].What) < 2.25 * 128, $"tick {i}: the rope got long\n{trace}"); // (it slides into the corridor, a hand's breadth wider than itself, before it follows)
        }
        // tg has it on the tile under its middle, or beside it, and its box is in no wall
        (int west, int south, int east, int north) = Box(r, crate);
        Assert.True(west >= 9 * C - 128 - 1 && east <= 9 * C + 128 + 1, trace);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACrateStopsAtABoltedChairAndPushesALooseOneAlong()
    {
        T2Room r = Room();
        Walls(r, [.. Enumerable.Range(2, 12).Select(x => (x, 6)), .. Enumerable.Range(2, 12).Select(x => (x, 4))]);
        mob_living_carbon_human bob = Bob(r, 6, 5);
        var crate = Make<obj_structure_closet_crate>(r, 5, 5);
        var chair = Make<obj_structure_chair>(r, 9, 5);
        Pull(r, bob, crate);
        // Bob walks through the chair, the crate stops at it: not a tile before
        var way = Go(r, bob, EAST, 60, crate);
        string trace = Trace(way);
        (_, _, int east, _) = Box(r, crate);
        var solid = r.In(() => ShapeIndex.Of(r.World).Find(chair));
        int west = solid.Walk.Min(b => b.X0) + 128; // (the shapes' frame begins at the first tile's western edge)
        Assert.True(r.State(bob).X > 9 * C + 128, trace);
        Assert.True(Math.Abs(west - east) <= 10, $"the crate's eastern side is at {east}, the chair's western at {west}\n{trace}");
        r.In(() => Assert.Null(bob.pulling)); // the rope gave way

        // a chair that nobody bolted down goes along before it
        r.In(() => Waiting.NoSleep(chair.set_anchored(FALSE)));
        MotionState chairWas = Where(r, chair), crateWas = Where(r, crate);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(4, 5, 1))));
        r.Step(3);
        way = Go(r, bob, EAST, 60, crate);
        trace = Trace(way);
        Assert.True(Where(r, crate).X > crateWas.X + C, $"pushed from {At(in crateWas)}\n{trace}");
        Assert.True(Where(r, chair).X > chairWas.X + C, $"the chair went from {At(in chairWas)} to {At(Where(r, chair))}\n{trace}");
        r.AssertNoRuntimes();
    }

    // Bob walks by close to a wall that something hangs on, with a locker behind him. Nothing on a wall stops him.
    [Theory]
    [InlineData(typeof(obj_machinery_power_apc_auto_name_directional_north), 0.28)]
    [InlineData(typeof(obj_structure_extinguisher_cabinet_directional_north), 0.3)]
    [InlineData(typeof(obj_machinery_light_switch_directional_north), 0)] // (as thin as a hand)
    [InlineData(typeof(obj_machinery_camera_directional_north), 0)] // (only its arm is that low)
    [InlineData(typeof(obj_machinery_light_directional_north), 0.17)] // (its lower edge is 1.7 m up, the locker 1.8 m high)
    public void ALockerGoesRoundWhatStandsOutFromAWall(Type device, double depth)
    {
        T2Room r = Room();
        Walls(r, [.. Enumerable.Range(2, 13).Select(x => (x, 9))]);
        var hung = r.In(() => (atom_movable)Dm.@new(device, locate(9, 8, 1)));
        if (hung is obj_structure_extinguisher_cabinet cabinet)
            r.In(() =>
            {
                cabinet.opened = FALSE; // (a new one stands open)
                cabinet.update_appearance();
            });
        mob_living_carbon_human bob = Bob(r, 5, 8);
        var locker = Make<obj_structure_closet>(r, 4, 8);
        r.Go(bob, 0, 127, T2Room.Yaw(NORTH), 20); // up to the wall
        Pull(r, bob, locker);
        var way = Go(r, bob, EAST, 110, locker);
        string trace = Trace(way);

        // how near its back comes to the wall where the two are side by side
        double nearest = way.Where(s => Math.Abs(s.What.X - 9 * C) < 0.3 * C).Min(s => (8.5 * C - s.What.Y) / 128 - 0.305);
        Assert.True(way[^1].What.TileX >= 12, $"past {hung.name}\n{trace}");
        Assert.True(nearest >= depth - 0.02 && nearest < depth + 0.15, $"{nearest:F2} m from the wall beside {hung.name}\n{trace}");
        Assert.All(way, s => Assert.Equal(way[0].Who.Y, s.Who.Y));
        r.In(() => Assert.Same(locker, bob.pulling));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AThingInTheWayIsPushedByTheOneWhoWalksAgainstIt(bool heavy)
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 4, 5);
        obj thing = heavy ? Make<obj_structure_closet>(r, 6, 5) : Make<obj_structure_closet_crate>(r, 6, 5);
        r.In(() =>
        {
            thing.anchored = FALSE;
            Toy.On(thing, COMSIG_ATOM_BUMPED, "bumped", 1);
        });
        var way = Go(r, bob, EAST, 40, thing);
        string trace = Trace(way);
        // it goes evenly, a locker at the speed at which one would drag it
        int[] went = [.. way.Skip(20).Zip(way.Skip(21), (a, b) => b.What.X - a.What.X)];
        Assert.All(went, one => Assert.True(heavy ? one is > 15 and < 30 : one is > 38 and < 48, $"{one} subunits in a tick\n{trace}"));
        Assert.True(way[^1].What.Y == 5 * C, trace);
        r.In(() => Assert.InRange(r.Trace.Count(t => t.StartsWith("bumped")), 1, 14)); // tg's Bump at tg's pace, not at each tick
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void WhatOneTakesAgainstAMachineBumpsIntoIt(bool drags, bool somebody)
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, drags ? 6 : 4, drags ? 8 : 5);
        atom_movable taken = somebody ? Bob(r, 6, 5, "ann") : Make<obj_structure_closet_crate>(r, 6, 5);
        var machine = Make<obj_structure_closet>(r, drags ? 6 : 8, drags ? 6 : 5);
        int bumps = 0;
        r.In(() =>
        {
            machine.anchored = TRUE;
            Toy.On(machine, COMSIG_ATOM_BUMPED, "machine", 0, act: a => bumps += ReferenceEquals(a[1], taken) ? 1 : 0);
        });
        if (drags) // he stands right behind the machine, and what he pulls is before it
        {
            Go(r, bob, SOUTH, 30, taken);
            r.In(() => Waiting.NoSleep(bob.set_pulling(taken)));
        }
        var way = Go(r, bob, drags ? NORTH : EAST, drags ? 12 : 40, taken);
        Assert.True(bumps is > 0 and < 10, $"{bumps} bumps\n{Trace(way)}");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ADeliveryChuteTakesTheCrateThatOnePushesIntoIt()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 4, 5);
        var crate = Make<obj_structure_closet_crate>(r, 6, 5);
        r.In(() => Waiting.NoSleep(Dm.@new<obj_machinery_disposal_delivery_chute>(locate(9, 5, 1)).setDir(WEST)));
        for (int i = 0; i < 60 && r.In(() => crate.loc is turf); i++)
            r.Go(bob, 127, 0, T2Room.Yaw(EAST));
        r.In(() => Assert.False(crate.loc is turf, $"the crate is on ({crate.x}, {crate.y})"));
        r.Step(4);
        r.In(() => Assert.False(LocomotionSeam.HasPlace(r.World, crate)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatIsAgainstAWallOrAnotherCrateStaysAndSoDoesTheOneWhoPushes()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 10, 5);
        var first = Make<obj_structure_closet_crate>(r, 12, 5);
        var second = Make<obj_structure_closet_crate>(r, 14, 5);
        var way = Go(r, bob, EAST, 60, first);
        string trace = Trace(way);
        (int west, _, int east, _) = Box(r, first);
        Assert.InRange(Box(r, second).West - east, 0, 10); // crates push no crates: side against side
        Assert.True(way[^1].Who.X <= west - 44 && way[^1].Who.X >= west - 60, trace);
        Assert.Equal((14, 5), r.In(() => ((int)second.x, (int)second.y)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void SomebodyOnTheRopeFollowsThroughAChairAndRoundAWall()
    {
        T2Room r = Room();
        Walls(r, (7, 5), (7, 4), (7, 3));
        mob_living_carbon_human bob = Bob(r, 5, 6), ann = r.Dummy(4, 6, name: "ann");
        r.In(() =>
        {
            ADD_TRAIT(ann, TRAIT_GODMODE, "test");
            Waiting.NoSleep(ann.set_resting(TRUE, TRUE, TRUE));
        });
        Make<obj_structure_chair>(r, 6, 6);
        r.Step(4);
        Pull(r, bob, ann);
        var way = Go(r, bob, EAST, 60, ann);
        way.AddRange(Go(r, bob, SOUTH, 50, ann).Skip(1));
        string trace = Trace(way);
        r.In(() => Assert.True(ReferenceEquals(ann, bob.pulling), trace));
        Assert.True(Apart(way[^1].Who, way[^1].What) < 1.4 * 128, trace);
        Assert.True(way[^1].What.TileY <= 4, trace);
        Assert.True(way.All(s => !(s.What.TileX == 7 && s.What.TileY <= 5)), trace);
        r.AssertOnLoc(ann);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ABedTakesItsPatientAlong(bool player)
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 6, 6), ann = player ? Bob(r, 5, 6, "ann") : r.Dummy(5, 6, name: "ann");
        var bed = Make<obj_structure_bed>(r, 5, 6);
        r.In(() =>
        {
            ADD_TRAIT(ann, TRAIT_GODMODE, "test");
            bed.anchored = FALSE;
            Assert.True(Dm.truthy(Waiting.NoSleep(bed.buckle_mob(ann, TRUE))));
        });
        r.Step(5);
        Pull(r, bob, ann); // (tg: one drags the patient by the patient, and the bed goes along)
        var way = Go(r, bob, EAST, 40, bed);
        string trace = Trace(way);
        r.In(() => Assert.True(ReferenceEquals(ann, bob.pulling) && ReferenceEquals(bed, ann.buckled) && ReferenceEquals(bed.loc, ann.loc), trace));
        MotionState lies = r.State(ann), on = Where(r, bed);
        Assert.True((lies.X, lies.Y) == (on.X, on.Y), $"ann lies at {At(in lies)}, the bed is at {At(in on)}\n{trace}");
        Assert.True(lies.Height is > 40 and < 90, $"ann lies {At(in lies)}\n{trace}");
        Assert.True(on.X > 9 * C, trace);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheHoldIsLostWhereTheRopeWouldGetTooLong()
    {
        T2Room r = Room();
        Walls(r, (7, 4), (7, 6));
        mob_living_carbon_human bob = Bob(r, 6, 5);
        var crate = Make<obj_structure_closet_crate>(r, 5, 5);
        var stop = Make<obj_structure_closet_crate>(r, 9, 8);
        Pull(r, bob, crate);
        r.In(() => crate.density = TRUE);
        // the crate is bolted down in the moment (tg's code sets the variable alone in places): it stays, and Bob goes on without it
        r.In(() => crate.anchored = TRUE);
        var way = Go(r, bob, EAST, 40, crate);
        r.In(() => Assert.True(bob.pulling == null, Trace(way)));
        Assert.Equal((5 * C, 5 * C), (Where(r, crate).X, Where(r, crate).Y));
        GC.KeepAlive(stop);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatStandsInTheMiddleOfItsTileHasNoPlaceOfItsOwn()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 5, 5);
        var crates = new List<obj>();
        for (int x = 8; x <= 14; x++)
            for (int y = 8; y <= 14; y++)
                crates.Add(Make<obj_structure_closet_crate>(r, x, y));
        r.Step(5);
        Assert.All(crates, crate => Assert.False(r.In(() => LocomotionSeam.HasPlace(r.World, crate))));

        var one = Make<obj_structure_closet_crate>(r, 4, 5);
        Pull(r, bob, one);
        Go(r, bob, SOUTH, 14, one);
        Assert.True(r.In(() => LocomotionSeam.HasPlace(r.World, one)));
        // bolted down it stands in the middle of its tile again
        r.In(() => Waiting.NoSleep(one.set_anchored(TRUE)));
        r.Step(2);
        Assert.False(r.In(() => LocomotionSeam.HasPlace(r.World, one)));
        (int x0, int y0) = r.In(() => ((int)one.x, (int)one.y));
        Assert.Equal((x0 * C, y0 * C), (Where(r, one).X, Where(r, one).Y));
        ShapeIndex.Solid solid = r.In(() => ShapeIndex.Of(r.World).Find(one));
        Assert.Null(solid.Loose);
        Assert.InRange((solid.Walk.Min(b => b.X0) + solid.Walk.Max(b => b.X1)) / 2 + 128, x0 * C - 8, x0 * C + 8);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACrateDraggedOverAHoleFallsAndLands()
    {
        T2Room r = Room(levels: 2);
        r.In(() =>
        {
            for (int x = 8; x <= 9; x++)
                for (int y = 4; y <= 5; y++)
                {
                    Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_openspace)));
                    ((turf_open)locate(x, y, 2)).air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
                }
        });
        mob_living_carbon_human bob = Bob(r, 5, 5);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(7, 6, 2))));
        r.Step(3);
        // he walks along the northern edge of the hole and pushes the crate over it
        var crate = Make<obj_structure_closet_crate>(r, 8, 7, 2);
        r.In(() => Toy.On(crate, COMSIG_ATOM_ON_Z_IMPACT, "z_impact", 2));
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(8, 8, 2))));
        r.Step(3);
        var way = Go(r, bob, SOUTH, 14, crate);
        for (int i = 0; i < 40 && r.In(() => (int)crate.z) == 2; i++)
            way.AddRange(Go(r, bob, SOUTH, 1, crate).Skip(1));
        r.Step(20);
        MotionState end = Where(r, crate);
        string trace = $"{Trace(way)}\nend {At(in end)}";
        Assert.True((end.Z, end.Height, end.VelH) == (1, 0, 0), trace);
        Assert.Equal(1, r.In(() => (int)crate.z));
        Assert.True(end.TileX == 8 && end.TileY is >= 2 and <= 5, trace); // (it keeps the way it had over the edge: 2 m down take it 4 m on)
        r.In(() => Assert.Contains(r.Trace, t => t.StartsWith("z_impact")));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OneWhoFliesLiftsWhatHePullsAndItFallsWhenHeLetsGo()
    {
        T2Room r = Room(levels: 3);
        r.In(() =>
        {
            for (int z = 2; z <= 3; z++)
                for (int x = 6; x <= 10; x++)
                    for (int y = 6; y <= 10; y++)
                    {
                        Waiting.NoSleep(locate(x, y, z).ChangeTurf(typeof(turf_open_openspace)));
                        ((turf_open)locate(x, y, z)).air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
                    }
        });
        mob_living_carbon_human bob = Bob(r, 8, 8);
        var crate = Make<obj_structure_closet_crate>(r, 7, 8);
        r.In(() => ADD_TRAIT(bob, TRAIT_MOVE_FLYING, "test"));
        Pull(r, bob, crate);
        var trace = new List<string>();
        int highest = 0;
        for (int i = 0; i < 24; i++)
        {
            r.Go(bob, 0, 0, 0, up: 127);
            MotionState s = r.State(bob), c = Where(r, crate);
            trace.Add($"{i}: bob {At(in s)}, crate {At(in c)}");
            highest = Math.Max(highest, (c.Z - 1) * 256 + c.Height);
        }
        r.In(() => Assert.True(ReferenceEquals(crate, bob.pulling), string.Join("\n", trace)));
        Assert.True(highest > 256, string.Join("\n", trace)); // (a level up)
        Assert.Equal(2, r.In(() => (int)crate.z));
        r.In(() => Waiting.NoSleep(bob.stop_pulling()));
        for (int i = 0; i < 40; i++)
        {
            r.Go(bob, 0, 0, 0);
            MotionState c = Where(r, crate);
            trace.Add($"let go {i}: crate {At(in c)}");
        }
        MotionState end = Where(r, crate);
        Assert.True((end.Z, end.Height, end.VelH) == (1, 0, 0), string.Join("\n", trace));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(0.5f)]
    [InlineData(1f)]
    public void ACrateBesideTheFootOfTheStairsIsTakenUpThemToo(float speed)
    {
        T2Room r = Room(levels: 2);
        r.In(() =>
        {
            LocomotionSeam.SetSpeedScale(r.World, speed);
            foreach ((int x, int y) in ((int, int)[])[(6, 6), (7, 6), (8, 6), (9, 6), (10, 6), (6, 7), (10, 7), (6, 8), (10, 8), (6, 9), (10, 9), (6, 10), (7, 10), (8, 10), (9, 10), (10, 10)])
                for (int z = 1; z <= 2; z++)
                    Waiting.NoSleep(locate(x, y, z).ChangeTurf(typeof(turf_closed_wall)));
            Waiting.NoSleep(locate(8, 8, 2).ChangeTurf(typeof(turf_open_openspace)));
            ((turf_open)locate(8, 8, 2)).air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
            Dm.@new<obj_structure_stairs_north>(locate(8, 8, 1));
        });
        mob_living_carbon_human bob = Bob(r, 8, 7);
        var crate = Make<obj_structure_closet_crate>(r, 7, 7);
        Pull(r, bob, crate);
        var way = Go(r, bob, NORTH, speed == 1f ? 12 : 22, crate); // it goes round the corner of the closed side of the stairs
        way.AddRange(Go(r, bob, EAST, 40, crate)); // and after them who turned off at the top
        string trace = Trace(way);
        r.In(() => Assert.True(ReferenceEquals(crate, bob.pulling), trace));
        Assert.True(way[^1].Who.Z == 2 && way[^1].What.Z == 2, trace);
        Assert.Equal(2, r.In(() => (int)crate.z));
        r.AssertNoRuntimes();
    }

    // Three flights side by side up to the north from (7..9, 8), open above.
    private static T2Room Stairs()
    {
        T2Room r = Room(levels: 2);
        r.In(() =>
        {
            for (int x = 7; x <= 9; x++)
            {
                Waiting.NoSleep(locate(x, 8, 2).ChangeTurf(typeof(turf_open_openspace)));
                ((turf_open)locate(x, 8, 2)).air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
                Dm.@new<obj_structure_stairs_north>(locate(x, 8, 1));
            }
        });
        return r;
    }

    [Fact]
    public void ACrateLetGoOnTheStairsSlidesDownThem()
    {
        T2Room r = Stairs();
        mob_living_carbon_human bob = Bob(r, 8, 5);
        var crate = Make<obj_structure_closet_crate>(r, 8, 4);
        Pull(r, bob, crate);
        var way = Go(r, bob, NORTH, 21, crate);
        for (int i = 0; i < 20; i++) // it hangs on the rope as long as he holds that
        {
            r.Go(bob, 0, 0, T2Room.Yaw(NORTH));
            way.Add((r.State(bob), StateOf(r, crate)));
        }
        Assert.True(way[^1].What.Z == 1 && way[^1].What.TileY == 8 && way[^1].What.Equals(way[^10].What), Trace(way));
        r.In(() => Waiting.NoSleep(bob.stop_pulling()));
        for (int i = 0; i < 80; i++)
        {
            r.Step();
            way.Add((r.State(bob), StateOf(r, crate)));
            Assert.True(way[^1].What.Y <= way[^2].What.Y && way[^2].What.Y - way[^1].What.Y <= 14 && way[^1].What.Height <= way[^2].What.Height, Trace(way)); // evenly, never up again
        }
        MotionState end = way[^1].What;
        Assert.True(end.Height == 0 && end.TileY == 7 && end.Equals(way[^10].What), Trace(way)); // on the floor before their foot, and there it stays
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData("dropped")]
    [InlineData("thrown")]
    public void AnItemThatComesToLieOnTheStairsSlidesDownThem(string how)
    {
        T2Room r = Stairs();
        mob_living_carbon_human bob = Bob(r, 8, 5);
        var wrench = Make<obj_item_wrench>(r, 8, 5);
        r.In(() =>
        {
            if (how == "dropped")
                Waiting.NoSleep(wrench.forceMove(locate(8, 8, 1)));
            else
                Waiting.Detach(wrench.throw_at(locate(8, 10, 1), 7, 2, bob));
        });
        var way = new List<(double Y, double Tile)>();
        for (int i = 0; i < 140; i++)
        {
            r.Step();
            way.Add(r.In(() => (FlightSeam.LiesAt(r.World, wrench) is var at && FlightSeam.Of(r.World).TryPlace(wrench, out _, out double y) ? y : at.Y, (double)wrench.y)));
        }
        string trace = string.Join(" ", way.Select(p => $"{p.Y:0.00}/{p.Tile}"));
        Assert.True(way.Any(p => p.Tile == 8), trace);
        Assert.True(way[^1].Tile is 7 or 6 && way[^1] == way[^20], trace);
        Assert.Equal(1, r.In(() => (int)wrench.z));
        r.AssertNoRuntimes();
    }

    // Where an item is drawn: its place (tiles) and its height over the lowest floor (tile pixels). What flies has that over its level's floor, what lies or slides on stairs over them.
    private static (double Y, double High, double Stairs) DrawnAt(T2Room r, obj_item item) => r.In(() =>
    {
        FlightArc arc = item.dm_flight;
        (double x, double y, double lift) = arc.IsNone ? FlightSeam.LiesAt(r.World, item) : arc.At(r.World.Tick);
        int z = arc.IsNone ? (int)item.z : arc.Z;
        double stairs = ShotGeometry.TryFlight(locate((int)Math.Round(x), (int)Math.Round(y), z), x * FlightArc.PixelsPerTile, y * FlightArc.PixelsPerTile, out double height, out _) ? height : 0;
        double floor = (z - 1) * FlightArc.PixelsPerTile;
        return (y, floor + lift + (arc.Gravity == 0 ? stairs : 0), floor + stairs);
    });

    [Theory]
    [InlineData("up them", 8, 4, 1, 8, 8, 1)]
    [InlineData("up them and over their top", 8, 5, 1, 8, 12, 1)]
    [InlineData("down onto them", 8, 11, 2, 8, 8, 2)]
    [InlineData("across them", 5, 8, 1, 12, 8, 1)]
    public void AThrowOverTheStairsFliesEvenlyAndEndsOnTheFloor(string how, int x, int y, int z, int toX, int toY, int toZ)
    {
        T2Room r = Stairs();
        mob_living_carbon_human bob = Bob(r, x, y);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(x, y, z))));
        r.Step(5);
        var wrench = Make<obj_item_wrench>(r, x, y, z);
        r.In(() => Waiting.Detach(wrench.throw_at(locate(toX, toY, toZ), 9, 2, bob)));
        var way = new List<(double Y, double High, double Stairs)>();
        for (int i = 0; i < 160; i++)
        {
            r.Step();
            way.Add(DrawnAt(r, wrench));
        }
        string trace = how + ": " + string.Join(" ", way.Select(p => $"{p.Y:0.00}/{p.High:0.0}/{p.Stairs:0.0}"));
        for (int i = 1; i < way.Count; i++)
        {
            Assert.True(Math.Abs(way[i].High - way[i - 1].High) < 8, $"it jumps at tick {i}: {trace}"); // (falling from a level above it goes 7 pixels a tick at the end)
            Assert.True(way[i].High > way[i].Stairs - 1, $"it is in the stairs at tick {i}: {trace}");
        }
        Assert.True(way[^1] == way[^20] && way[^1].High < 0.01 && way[^1].Stairs == 0, trace);
        Assert.True(how == "across them" ? r.In(() => (int)wrench.x) > 9 : way[^1].Y < 7.5, trace);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData("thrown at their back", 8, 11, 8, 8)]
    [InlineData("blown at their side", 5, 8, 8, 8)]
    public void TheClosedSidesOfTheStairsStopAnItem(string how, int x, int y, int toX, int toY)
    {
        T2Room r = Stairs();
        mob_living_carbon_human bob = Bob(r, 2, 2);
        var wrench = Make<obj_item_wrench>(r, x, y);
        for (int i = 0; i < 80; i++)
        {
            if (how.StartsWith("blown"))
                Blow(r, EAST, RowOf(8, 2, 9));
            else if (i == 0)
                r.In(() => Waiting.Detach(wrench.throw_at(locate(toX, toY, 1), 9, 2, bob)));
            r.Step();
            r.In(() => Assert.False(ShapeIndex.Of(r.World).WalkAt((int)wrench.x, (int)wrench.y, 1).Boxes.Rise != 0, $"{how}: it is in the stairs at tick {i}"));
        }
        (int atX, int atY) = r.In(() => ((int)wrench.x, (int)wrench.y));
        Assert.Equal(how.StartsWith("blown") ? (6, 8) : (8, 9), (atX, atY));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACrateIsDraggedUpTheStairs()
    {
        T2Room r = Stairs();
        mob_living_carbon_human bob = Bob(r, 8, 5);
        var crate = Make<obj_structure_closet_crate>(r, 8, 4);
        Pull(r, bob, crate);
        var way = Go(r, bob, NORTH, 50, crate);
        string trace = Trace(way);
        r.In(() => Assert.True(ReferenceEquals(crate, bob.pulling), trace));
        Assert.True(way[^1].Who.Z == 2 && way[^1].What.Z == 2, trace);
        Assert.Equal(2, r.In(() => (int)crate.z));
        r.AssertNoRuntimes();
    }
}
