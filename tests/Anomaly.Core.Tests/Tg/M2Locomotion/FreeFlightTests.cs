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
/// Bodies that fly, ghosts and eyes, on a station of three levels with a shaft through its middle (docs/ai/specs/real-3d.md, 5.7): they get from level to level by moving
/// there, each level tg's own move (its zMove), and a drift goes up and down as well as along.
/// </summary>
public partial class FreeFlightTests
{
    private const int C = MotionMath.SubunitsPerTile, Level = WalkTile.Full, Ceiling = Level - MotionStep.BodyHeight;

    // The shaft is one tile wide; with a hall the whole room is open up to the roof.
    private static T2Room Station(bool gravity, bool hall = false)
    {
        var r = new T2Room(4410, levels: 3);
        r.In(() =>
        {
            for (int z = 2; z <= 3; z++)
                Open(hall ? 2 : 8, hall ? 15 : 8, z);
            for (int z = 1; z <= 3; z++)
                foreach (turf_open t in Dm.each<turf_open>(block(locate(1, 1, z), locate(world.maxx, world.maxy, z))))
                    t.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture; // (no wind)
            if (!gravity)
                foreach (area place in Dm.each<area>(GLOB.areas))
                    place.default_gravity = 0f;
        });
        return r;
    }

    // Takes the floor of a square away.
    private static void Open(int from, int to, int z)
    {
        for (int x = from; x <= to; x++)
            for (int y = from; y <= to; y++)
            {
                Waiting.NoSleep(locate(x, y, z).ChangeTurf(typeof(turf_open_openspace)));
                ((turf_open)locate(x, y, z)).air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
            }
    }

    private static mob_living_carbon_human Bob(T2Room r, int x = 8, int y = 8, string trait = null, int z = 1)
    {
        mob_living_carbon_human bob = r.Join(x, y, "bob");
        r.In(() =>
        {
            ADD_TRAIT(bob, TRAIT_GODMODE, "test");
            if (z != 1)
                Waiting.NoSleep(bob.forceMove(locate(x, y, z)));
            if (trait != null)
                ADD_TRAIT(bob, trait, "test");
        });
        r.Step(5);
        return bob;
    }

    // How high the feet are over the floor of the lowest level.
    private static int High(in MotionState s) => (s.Z - 1) * Level + s.Height;

    private static string Place(in MotionState s) => $"({s.X / (float)C:F2}, {s.Y / (float)C:F2}, {s.Z}) high {s.Height}";

    // Holds a wish; after every tick the mob is where its body is, which went no farther than its speed.
    private static List<MotionState> Fly(T2Room r, mob_living who, sbyte x, sbyte y, sbyte up, int ticks, int fastest = 90)
    {
        var way = new List<MotionState> { r.State(who) };
        for (int i = 0; i < ticks; i++)
        {
            r.Go(who, x, y, 0, up: up);
            MotionState now = r.State(who), last = way[^1];
            r.AssertOnLoc(who, $"tick {i}");
            Assert.True(Math.Abs(High(in now) - High(in last)) <= fastest && Math.Abs(now.X - last.X) <= fastest && Math.Abs(now.Y - last.Y) <= fastest,
                $"tick {i}: from {Place(in last)} to {Place(in now)}");
            way.Add(now);
        }
        return way;
    }

    // As Fly, for what the player flies without being it: a ghost, the eye they look through, an exosuit.
    private static List<MotionState> FlyEye(T2Room r, mob player, atom_movable flown, sbyte x, sbyte y, sbyte up, int ticks)
    {
        var way = new List<MotionState>();
        for (int i = 0; i < ticks; i++)
        {
            r.Command(() => LocomotionSeam.SetFrame(player, new MotionInput((uint)World.Current.Tick, x, y, 0, MotionInputFlags.None, up)));
            r.Step();
            Assert.True(LocomotionSeam.TryGetState(r.World, flown.dm_id, out MotionState s, out _));
            Assert.Equal((s.TileX, s.TileY, s.Z), r.In(() => ((int)flown.x, (int)flown.y, (int)flown.z)));
            way.Add(s);
        }
        return way;
    }

    private static string Trace(IEnumerable<MotionState> way) => string.Join("\n", way.Select(s => Place(in s)));

    [Fact]
    public void WingsTakeOneUpAndDownThroughAShaft()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, trait: TRAIT_MOVE_FLYING);
        List<MotionState> up = Fly(r, bob, 0, 0, 127, 20);
        Assert.True(High(up[^1]) == 2 * Level + Ceiling, Trace(up)); // under the ceiling of the highest level
        Assert.Equal((8, 8, 3), r.LocOf(bob));
        for (int i = 1; i < 6; i++)
            Assert.True(High(up[i]) > High(up[i - 1]));

        // it stays there without a wish, and flies on over the floor beside the shaft
        r.Go(bob, 0, 0, 0, 10);
        Assert.Equal(2 * Level + Ceiling, High(r.State(bob)));
        Fly(r, bob, 127, 0, 0, 6);
        Fly(r, bob, 0, 0, -127, 10);
        Assert.Equal(3, r.LocOf(bob).Z);
        Assert.Equal(0, r.State(bob).Height); // on that floor
        Fly(r, bob, -127, 0, 0, 5);

        List<MotionState> down = Fly(r, bob, -60, 0, -100, 30);
        Assert.Equal(0, High(down[^1]));
        Assert.Equal(1, r.LocOf(bob).Z);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OneWhoGoesThroughWallsGoesThroughFloorsToo()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, 4, 4);
        r.In(() => bob.incorporeal_move = INCORPOREAL_MOVE_BASIC);
        List<MotionState> up = Fly(r, bob, 40, 40, 100, 20);
        Assert.Equal(3, up[^1].Z);
        Assert.True(up[^1].TileX > 4 && up[^1].TileX != 8);
        List<MotionState> down = Fly(r, bob, 0, 0, -127, 20);
        Assert.Equal(0, High(down[^1]));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void OneWithoutWeightPushesOffAWallToWhereItLooked()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 2, 8);
        Assert.Equal(MotionDriver.ZeroG, r.State(bob).Driver);
        Fly(r, bob, 90, 0, 60, 4);
        List<MotionState> way = Fly(r, bob, 0, 0, 0, 200);
        MotionState from = way[1];
        foreach (MotionState p in way.Skip(6).TakeWhile(p => High(in p) < 2 * Level + Ceiling))
            Assert.InRange((High(in p) - High(in from)) / (double)(p.X - from.X), 0.6, 0.73); // 60 to 90
        Assert.Contains(way, p => p.Z == 2);
        Assert.True(High(way[^1]) == 2 * Level + Ceiling, Trace(way)); // along the ceiling
        Assert.Equal((15, 8, 3), r.LocOf(bob)); // to the wall on the other side, which holds it
        Assert.Equal(way[^2].X, way[^1].X);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AlongAWallItGetsUpHandOverHandAndStaysWhereItLetsGo()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 2, 8);
        while (High(r.State(bob)) < Level)
            Fly(r, bob, 0, 0, 127, 1);
        Assert.Equal(2, r.LocOf(bob).Z);
        Fly(r, bob, 0, 0, 0, 5);
        List<MotionState> still = Fly(r, bob, 0, 0, 0, 10);
        Assert.Equal(High(still[0]), High(still[^1]));
        Fly(r, bob, 0, 0, -127, 20);
        Assert.Equal(0, High(r.State(bob)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void FarFromTheWallsOneOnlyKicksOneselfOffTheFloor()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r);
        Assert.True(r.Params(bob).SteersByHandhold);
        List<MotionState> way = Fly(r, bob, 80, 0, 80, 5);
        Assert.True(way[^1].X > way[0].X && High(way[^1]) > High(way[0]) + MotionStep.DriftTouch, $"{way[0]} {way[^1]}");
        way = Fly(r, bob, -127, 0, 0, 5); // in the air there is nothing to turn round with
        Assert.True(way[^1].X > way[0].X && High(way[^1]) > High(way[0]), $"{way[0]} {way[^1]}");
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(0, -90, 0, 1)] // at the floor under the feet: straight up
    [InlineData(90, -45, -1, 1)]
    [InlineData(180, 0, 0, 0)]
    public void WhatOneThrowsPushesOneTheOtherWay(double yaw, double pitch, int east, int up)
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r);
        MotionState from = r.State(bob);
        r.In(() =>
        {
            var wrench = Dm.@new<obj_item_wrench>(bob.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.put_in_active_hand(wrench))));
            FlightSeam.NoteAim(bob, params2list(ClientSeam.AimParam(8 * 32, 8 * 32, 21, yaw, pitch)) as DmList);
            Waiting.NoSleep(bob.throw_item(locate(pitch < -80 ? 8 : 8 + (int)Math.Round(Math.Sin(yaw * Math.PI / 180)), pitch < -80 ? 8 : 8 + (int)Math.Round(Math.Cos(yaw * Math.PI / 180)), 1)));
        });
        List<MotionState> way = Fly(r, bob, 0, 0, 0, 20);
        MotionState to = way[^1];
        double flat = Math.Sqrt((double)(to.X - from.X) * (to.X - from.X) + (double)(to.Y - from.Y) * (to.Y - from.Y)), high = High(to) - High(from);
        Assert.True(flat + Math.Abs(high) > C / 2, Trace(way));
        Assert.Equal(east, Math.Sign(to.X - from.X));
        Assert.Equal(up, Math.Sign(high));
        Assert.InRange(Math.Atan2(high, flat) * 180 / Math.PI, -pitch - 2, -pitch + 2);
        r.AssertNoRuntimes();
    }

    // Pulled as a singularity pulls: a step a second, as long as `on` says so.
    private static List<MotionState> Pulled(T2Room r, mob_living who, atom centre, int ticks, Func<int, bool> on = null, sbyte east = 0)
    {
        var way = new List<MotionState>();
        for (int i = 0; i < ticks; i++)
        {
            if (i % 20 == 0 && on?.Invoke(i) != false)
                r.In(() => Assert.True(LocomotionSeam.Pull(who, centre)));
            way.Add(Fly(r, who, east, 0, 0, 1)[^1]);
        }
        return way;
    }

    [Fact]
    public void APullDrawsOneWithoutWeightStraightToItsCentre()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 4, 5, z: 3);
        MotionState from = r.State(bob);
        List<MotionState> way = Pulled(r, bob, r.In(() => locate(12, 11, 1)), 130);
        (double x, double y, double h) goal = (12 * C - from.X, 11 * C - from.Y, -High(in from));
        double far = Math.Sqrt(goal.x * goal.x + goal.y * goal.y + goal.h * goal.h);
        foreach (MotionState p in way)
        {
            // its distance from the straight line between where it was and the centre
            (double x, double y, double h) on = (p.X - from.X, p.Y - from.Y, High(in p) - High(in from));
            double along = (on.x * goal.x + on.y * goal.y + on.h * goal.h) / far;
            double off = Math.Sqrt(Math.Max(0, on.x * on.x + on.y * on.y + on.h * on.h - along * along));
            Assert.True(off < 12 || along > far - C, $"{off:F0} subunits off the line at {Place(in p)}\n{Trace(way)}");
        }
        Assert.Contains(way, p => p.Z == 2);
        Assert.Equal((12, 11, 1), r.LocOf(bob));
        Assert.InRange(High(way[^1]), 0, C / 8);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AFloorInBetweenHoldsOneUntilItIsGone()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, 4, 4, z: 3);
        atom centre = r.In(() => locate(5, 4, 1));
        List<MotionState> held = Pulled(r, bob, centre, 80);
        Assert.All(held, p => Assert.Equal(2 * Level, High(in p)));
        Assert.Equal((5, 4, 3), r.LocOf(bob)); // over it
        Pulled(r, bob, centre, 20, east: -127);
        Assert.True(r.LocOf(bob).X < 5); // on its feet it still walks away
        r.In(() =>
        {
            Open(2, 7, 2);
            Open(2, 7, 3);
        });
        List<MotionState> falls = Pulled(r, bob, centre, 120);
        Assert.Equal((5, 4, 1), r.LocOf(bob));
        Assert.Equal(0, High(falls[^1]));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACentreOverheadLiftsOneThroughTheShaftAndDropsItAtTheEnd()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r);
        List<MotionState> up = Pulled(r, bob, r.In(() => locate(8, 8, 3)), 120);
        Assert.True((8, 8, 3) == r.LocOf(bob), Trace(up));
        Assert.All(up.Zip(up.Skip(1)), p => Assert.True(High(p.Second) >= High(p.First), Trace(up)));
        Assert.InRange(High(up[^1]), 2 * Level, 2 * Level + Ceiling);
        Fly(r, bob, 0, 0, 0, 80);
        Assert.Equal(0, High(r.State(bob)));
        Assert.Equal(1, r.LocOf(bob).Z);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(4, 4)] // under a ceiling
    [InlineData(8, 8)] // under the shaft, the centre far to the side of it
    public void WhatHasWeightStaysOnItsFeetElsewhere(int x, int y)
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, x, y);
        List<MotionState> way = Pulled(r, bob, r.In(() => locate(x == 4 ? 4 : 13, y, 3)), 40);
        Assert.All(way, p => Assert.Equal(0, High(in p)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AWindUpThroughAnOpeningTakesOneAlong()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r);
        var box = r.In(() => Dm.@new<obj_structure_closet_crate>(locate(9, 8, 1)));
        void Blow() => r.In(() =>
        {
            foreach ((int x, int z) in new[] { (8, 1), (8, 2), (9, 1) })
            {
                var t = (turf_open)locate(x, 8, z);
                (t.pressure_difference, t.pressure_direction, t.airflow_vertical, t.airflow) = (90f, 0, (int)UP, AirWind.Toward((int)UP, 90f));
                if (!Dm.@in(t, SSair.high_pressure_delta))
                    Dm.append(ref SSair.high_pressure_delta, t);
            }
        });
        var way = new List<MotionState>();
        for (int i = 0; i < 60; i++)
        {
            Blow();
            way.Add(Fly(r, bob, 0, 0, 0, 1)[^1]);
        }
        Assert.True(way.Any(p => p.Z == 3), Trace(way));
        Assert.Equal(1f, r.In(() => box.z)); // (a thing stays on its floor)
        Assert.Equal(9f, r.In(() => box.x));
        Fly(r, bob, 0, 0, 0, 80);
        Assert.Equal(0, High(r.State(bob)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AirThatRushesUpThroughAHoleTakesOneAlong()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r);
        r.In(() =>
        {
            foreach (turf_open t in Dm.each<turf_open>(block(locate(2, 2, 1), locate(15, 15, 1))))
            {
                t.air = SSair.parse_gas_string(OPENTURF_DEFAULT_ATMOS) as datum_gas_mixture;
                t.air_update_turf(TRUE, FALSE);
            }
        });
        List<MotionState> way = Fly(r, bob, 0, 0, 0, 200);
        Assert.True(way.Any(p => p.Z >= 2), Trace(way.Where((_, i) => i % 5 == 0)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatOnePullsComesAlong()
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r, 2, 8);
        var crate = r.In(() =>
        {
            var c = Dm.@new<obj_structure_closet_crate>(locate(2, 7, 1));
            Waiting.NoSleep(bob.start_pulling(c));
            Assert.Same(c, bob.pulling);
            return c;
        });
        Fly(r, bob, 0, 0, 127, 30);
        r.In(() =>
        {
            Assert.Equal(3f, bob.z);
            Assert.Same(crate, bob.pulling);
            // it hangs under him on its rope: 1.15 m from middle to middle
            MotionState him = r.State(bob), it = LocomotionSeam.WhereIs(r.World, crate, (turf)crate.loc);
            float apart = MathF.Sqrt(MathF.Pow(him.X - it.X, 2) + MathF.Pow(him.Y - it.Y, 2) + MathF.Pow((him.Z - it.Z) * 256 + him.Height - it.Height, 2)) / 128f;
            Assert.True(apart is > 1.1f and < 1.2f, $"he is at level {him.Z}, {him.Height} up, the crate at {it.Z}, {it.Height} up: {apart:F2} m apart");
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ALatticeInTheShaftHoldsOneBack()
    {
        T2Room r = Station(gravity: true);
        r.In(() => Dm.@new<obj_structure_lattice>(locate(8, 8, 2)));
        mob_living_carbon_human bob = Bob(r, trait: TRAIT_MOVE_FLYING);
        Assert.Equal(Ceiling, High(Fly(r, bob, 0, 0, 127, 10)[^1]));
        r.In(() => qdel(Dm.locate<obj_structure_lattice>(locate(8, 8, 2))));
        Assert.Equal(3, Fly(r, bob, 0, 0, 127, 15)[^1].Z);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ALatticeIsFoundOnTheNineTilesRoundAPlaceAndNoFarther()
    {
        T2Room r = Station(gravity: true);
        r.In(() =>
        {
            for (int dx = -2; dx <= 2; dx++)
                for (int dy = -2; dy <= 2; dy++)
                {
                    var lattice = Dm.@new<obj_structure_lattice>(locate(8 + dx, 8 + dy, 2));
                    Assert.Equal(Math.Max(Math.Abs(dx), Math.Abs(dy)) <= 1, Distances.HasAround<obj_structure_lattice>(locate(8, 8, 2)));
                    Assert.False(Distances.HasAround<obj_structure_lattice>(locate(8, 8, 1)));
                    qdel(lattice);
                }
            Assert.False(Distances.HasAround<obj_structure_lattice>(locate(1, 1, 1))); // (at the edge of the map)
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatTgForbidsHoldsTheBodyAtTheEdgeOfItsLevel()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, trait: TRAIT_MOVE_FLYING);
        r.In(() => Toy.On(bob, COMSIG_CAN_Z_MOVE, "level", 3, COMPONENT_CANT_Z_MOVE));
        List<MotionState> up = Fly(r, bob, 0, 0, 127, 10);
        Assert.Equal(Level - 1, High(up[^1]));
        Assert.Equal((8, 8, 1), r.LocOf(bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AGhostFliesWhereverItsPlayerLooks()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, 4, 3);
        mob_dead_observer ghost = r.In(() =>
        {
            Dm.@new<obj_structure_stairs_north>(locate(4, 5, 1));
            var left = (mob_dead_observer)bob.ghostize();
            LocomotionSeam.RegisterGhost(left);
            return left;
        });
        // on a level: through a flight of stairs, and on under the floor it leads to
        List<MotionState> way = FlyEye(r, ghost, ghost, 0, 127, 0, 20);
        Assert.All(way, s => Assert.Equal((1, 0), (s.Z, s.Height)));
        Assert.True(way[^1].TileY > 7, Trace(way));
        // up through the floors as far as the roof, and aslant down through them
        way = FlyEye(r, ghost, ghost, 0, 0, 127, 15);
        Assert.Equal(3 * Level - 1, High(way[^1]));
        way = FlyEye(r, ghost, ghost, 60, 0, -60, 30);
        Assert.Equal(0, High(way[^1]));
        Assert.True(way[^1].TileX > 6, Trace(way));
        // one that tg holds on its level goes on along it
        r.In(() => Toy.On(ghost, COMSIG_CAN_Z_MOVE, "level", 3, COMPONENT_CANT_Z_MOVE));
        way = FlyEye(r, ghost, ghost, -60, 0, 60, 15);
        Assert.Equal(Level - 1, High(way[^1]));
        Assert.True(way[0].X - way[^1].X > 2 * C, Trace(way));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACameraConsolesEyeFliesThroughTheFloorsAsFastAsTgsSprint()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, 4, 4);
        mob_eye_camera_remote eye = r.In(() =>
        {
            var console = Dm.@new<obj_machinery_computer_camera_advanced>(locate(4, 5, 1));
            var its = Dm.@new<mob_eye_camera_remote>(locate(3, 8, 1), console);
            its.use_visibility = FALSE;
            Waiting.NoSleep(its.assign_user(bob));
            return its;
        });
        List<MotionState> way = FlyEye(r, bob, eye, 60, 0, 90, 20);
        Assert.Equal(3 * Level - 1, High(way[^1]));
        way = FlyEye(r, bob, eye, 0, 0, -127, 12);
        Assert.Equal(0, High(way[^1]));
        way = FlyEye(r, bob, eye, 127, 0, 0, 7);
        Assert.Equal((int)(2 * 0.35f * C), way[^1].X - way[^2].X); // (its sprint has reached tg's second step a move)
        Assert.Equal((4, 4, 1), r.LocOf(bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AJauntGoesFromLevelToLevel()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, 4, 4);
        obj_effect_dummy_phased_mob jaunt = r.In(() => Dm.@new<obj_effect_dummy_phased_mob>(locate(4, 4, 1), bob));
        r.Go(bob, 0, 0, 0, 15, up: 127);
        Assert.Equal(3f, r.In(() => jaunt.z));
        Assert.True(r.Params(bob).Floats); // (its player's keys go up and down too)
        r.Go(bob, 0, 0, 0, 15, up: -127);
        Assert.Equal(1f, r.In(() => jaunt.z));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnExosuitClimbsOnItsThrusters()
    {
        T2Room r = Station(gravity: false);
        mob_living_carbon_human bob = Bob(r);
        var mech = r.In(() =>
        {
            var suit = Dm.@new<obj_vehicle_sealed_mecha_ripley_mk2>(locate(8, 8, 1));
            Waiting.NoSleep(suit.mob_enter(bob));
            return suit;
        });
        List<MotionState> Drive(sbyte up, int ticks) => FlyEye(r, bob, mech, 0, 0, up, ticks);
        List<MotionState> way = Drive(127, 40);
        Assert.Equal(0, High(way[^1])); // (nothing to push off from)
        float before = r.In(() =>
        {
            Waiting.NoSleep(Dm.@new<obj_item_mecha_parts_mecha_equipment_thrusters_ion>(mech).attach(mech));
            return mech.cell.charge;
        });
        way = Drive(127, 200);
        Assert.Equal(3, way[^1].Z);
        Assert.All(way.Zip(way.Skip(1)), p => Assert.True(High(p.Second) >= High(p.First), Trace(way)));
        Assert.True(before > r.In(() => mech.cell.charge));
        way = Drive(-127, 200);
        Assert.Equal(0, High(way[^1]));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ASpeedbikeTakesItsRiderUpTheShaft()
    {
        T2Room r = Station(gravity: false);
        mob_living_carbon_human bob = Bob(r);
        var bike = r.In(() =>
        {
            var made = Dm.@new<obj_vehicle_ridden_speedbike>(locate(8, 8, 1));
            Assert.True(Dm.truthy(Waiting.NoSleep(made.buckle_mob(bob, TRUE))));
            return made;
        });
        List<MotionState> way = Fly(r, bob, 0, 0, 127, 40, fastest: 260);
        Assert.Equal((8, 8, 3), r.LocOf(bob));
        Assert.Equal(3f, r.In(() => bike.z));
        Assert.Same(bike, r.In(() => bob.buckled));
        Assert.True(High(way[^1]) > 2 * Level, Trace(way));
        way = Fly(r, bob, 0, 0, -127, 40, fastest: 260);
        Assert.Equal((8, 8, 1), r.LocOf(bob));
        Assert.Equal(1f, r.In(() => bike.z));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhoLosesItsWingsFalls()
    {
        T2Room r = Station(gravity: true);
        mob_living_carbon_human bob = Bob(r, trait: TRAIT_MOVE_FLYING);
        Fly(r, bob, 0, 0, 127, 15);
        r.In(() => REMOVE_TRAIT(bob, TRAIT_MOVE_FLYING, "test"));
        var way = new List<MotionState>();
        for (int i = 0; i < 40; i++)
        {
            r.Go(bob, 0, 0, 0);
            r.AssertOnLoc(bob, $"tick {i}");
            way.Add(r.State(bob));
        }
        Assert.Equal(0, High(way[^1]));
        Assert.All(way.Zip(way.Skip(1)), p => Assert.True(High(p.Second) <= High(p.First)));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AJetpackClimbsAndDescendsAtOneThrustALevel(bool stabilizers)
    {
        T2Room r = Station(gravity: false, hall: true);
        mob_living_carbon_human bob = Bob(r);
        var jet = r.In(() =>
        {
            var j = Dm.@new<obj_item_tank_jetpack_carbondioxide>(bob.loc);
            Assert.True(Dm.truthy(Waiting.NoSleep(bob.equip_to_slot_or_del(j, ITEM_SLOT_BACK))));
            Assert.True(Dm.truthy(Waiting.NoSleep(j.turn_on(bob))));
            if (stabilizers)
                Waiting.NoSleep(j.configure_jetpack(TRUE, bob));
            return j;
        });
        r.Step(5);
        float Moles() => r.In(() => Dm.num(jet.air_contents.total_moles()));
        float full = Moles();
        Fly(r, bob, 0, 0, 127, 25, 130);
        Assert.Equal((8, 8, 3), r.LocOf(bob));
        Assert.Equal(full - 2 * 0.01f, Moles(), 4);

        Fly(r, bob, 0, 0, 127, 60, 130); // (it came back from the ceiling: until it rests under that)
        Fly(r, bob, 0, 0, -127, 3, 130);
        List<MotionState> still = Fly(r, bob, 0, 0, 0, 15, 130);
        if (stabilizers)
            Assert.Equal(High(still[3]), High(still[^1])); // (it brakes for as long as it thrust)
        else
            Assert.True(High(still[^1]) < High(still[1]));
        r.AssertNoRuntimes();
    }
}
