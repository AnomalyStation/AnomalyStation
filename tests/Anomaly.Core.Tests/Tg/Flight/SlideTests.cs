using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tests.Tg.Boot;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tests.Tg.M3Maps.T2;
using Anomaly.Core.Tests.Tg.M4aHands.P2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Tg.Flight;

/// <summary>
/// DV416, DV2025: the wind and gravity pulls slide things (FlightSeam.Slides for an item, LocomotionSeam.Slides for what has a box of its own): at one speed without a stop between two
/// pushes, through tg's own Move at every tile, up to what stands in the way and never into it, round corners, over the edge of a hole, and on for ever where they are weightless.
/// </summary>
public class SlideTests
{
    // A strong wind's speed for a thing: tg's one tile a pass of SSair (10 ticks).
    private const double WindPace = 0.1;

    // Blows on tiles for one tick more: SSair's next pass finds the wind there.
    private static void Blow(World world, float dir, IEnumerable<(int X, int Y)> tiles, float kpa = 200f)
    {
        foreach ((int x, int y) in tiles)
        {
            var t = (turf_open)locate(x, y, 1);
            (t.pressure_difference, t.pressure_direction, t.airflow) = (kpa, dir, AirWind.Toward((int)dir, kpa));
            if (!Dm.@in(t, SSair.high_pressure_delta))
                Dm.append(ref SSair.high_pressure_delta, t);
        }
    }

    // Half a crate's and a locker's width from west to east, half a locker's from south to north (tiles).
    private const double Crate = 64 / 256.0, Locker = 58 / 256.0, LockerDeep = 39 / 256.0;

    // Where a client draws it: along its arc, else at its place.
    private static (double X, double Y, double Lift) Place(World world, atom_movable thing)
    {
        if (!thing.dm_flight.IsNone)
            return thing.dm_flight.At(world.Tick);
        MotionState at = LocomotionSeam.WhereIs(world, thing, (turf)thing.loc);
        return (MotionMath.ToTiles(at.X), MotionMath.ToTiles(at.Y), MotionMath.ToTiles(at.Height) * FlightArc.PixelsPerTile);
    }

    private static (double X, double Y) Drawn(World world, atom_movable thing)
    {
        (double x, double y, _) = Place(world, thing);
        return (x, y);
    }

    private static List<(double X, double Y)> Track(T2Room r, atom_movable thing, int ticks, Action<int> before)
    {
        var way = new List<(double X, double Y)>();
        for (int i = 0; i < ticks; i++)
        {
            r.In(() => before(i));
            r.Step();
            way.Add(r.In(() => Drawn(r.World, thing)));
        }
        return way;
    }

    private static double Pace((double X, double Y) a, (double X, double Y) b) => Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));

    // From its first step to its last no tick stands still, and its speed changes by no more than `jerk` within a tick.
    private static List<double> AssertSmooth(List<(double X, double Y)> way, double jerk = WindPace / 3)
    {
        List<double> paces = way.Zip(way.Skip(1), Pace).ToList();
        int first = paces.FindIndex(p => p > 1e-6), last = paces.FindLastIndex(p => p > 1e-6);
        Assert.True(first >= 0, "it did not move");
        string all = string.Join(" ", way.Select(p => $"{p.X:0.00},{p.Y:0.00}"));
        for (int i = first; i <= last; i++)
        {
            Assert.True(paces[i] > 1e-6, $"it stands still at step {i}: {all}");
            double before = i == 0 ? 0 : paces[i - 1];
            Assert.True(Math.Abs(paces[i] - before) <= jerk, $"its speed jumps from {before:0.000} to {paces[i]:0.000} at step {i}: {all}");
        }
        return paces.GetRange(first, last - first + 1);
    }

    private static readonly (int, int)[] Row = Enumerable.Range(2, 14).Select(x => (x, 8)).ToArray();

    [Fact]
    public void The_wind_carries_an_item_at_one_speed_up_to_the_wall()
    {
        var r = new T2Room(4500);
        obj_item it = HandsTests.Item(r, 3, 8, "paper");
        List<(double X, double Y)> way = Track(r, it, 170, _ => Blow(r.World, EAST, Row));
        List<double> paces = way.Zip(way.Skip(1), Pace).Where(p => p > 1e-6).ToList();
        Assert.InRange(paces.Skip(12).Take(90).Min(), WindPace * 0.99, WindPace * 1.01); // it takes the speed on in half a second and keeps it
        Assert.InRange(paces.Max(), 0, WindPace * 1.01);
        Assert.Equal(15.5 - FlightSeam.WallMargin, way[^1].X, 3); // its side at the wall's face
        Assert.Equal((15, 8), r.In(() => ((int)it.x, (int)it.y)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_wind_carries_a_locker_at_one_speed_and_its_side_comes_to_the_wall()
    {
        var r = new T2Room(4501);
        var locker = r.In(() => Dm.@new<obj_structure_closet>(locate(3, 8, 1)));
        List<(double X, double Y)> way = Track(r, locker, 170, _ => Blow(r.World, EAST, Row));
        const double end = 15.5 - Locker;
        List<double> paces = AssertSmooth(way.TakeWhile(p => p.X < end - 1e-6).ToList());
        Assert.InRange(paces.Skip(8).Take(100).Min(), WindPace * 0.99, WindPace * 1.01);
        Assert.Equal((end, 8.0), way[^1]);
        Assert.True(way.All(p => p.X <= end + 1e-6), "never into the wall");
        r.In(() => Assert.True(locker.dm_flight.IsNone)); // it stands there, and nothing more is told of it
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void It_comes_to_rest_smoothly_on_its_own_tile_when_the_wind_dies_down(bool big)
    {
        for (int blows = 12; blows < 40; blows += 3) // the wind ends at every point of its way over a tile
        {
            var r = new T2Room(4502);
            atom_movable thing = big ? r.In(() => (atom_movable)Dm.@new<obj_structure_closet_crate>(locate(3, 8, 1))) : HandsTests.Item(r, 3, 8, "paper");
            List<(double X, double Y)> way = Track(r, thing, 150, i =>
            {
                if (i < blows)
                    Blow(r.World, EAST, Row);
            });
            AssertSmooth(way, big ? WindPace / 4 : WindPace / 8); // (it takes a third or half of a second at the least to start, and longer to stop)
            (double restX, double restY) = way[^1];
            Assert.Equal(way[^20], way[^1]);
            (int x, int y) = r.In(() => ((int)thing.x, (int)thing.y));
            Assert.True(Math.Abs(restX - x) <= 0.5 && restY == y, $"it lies at {restX:0.00} on tile {x}");
            r.In(() => Assert.False(FlightSeam.Of(r.World).IsFlying(thing))); // at rest it costs nothing
            r.AssertNoRuntimes();
        }
    }

    [Fact]
    public void Crates_in_a_row_go_together_and_stop_one_behind_the_other()
    {
        var r = new T2Room(4503);
        // the one behind first in the seam's order: it has to wait for the one before it
        var crates = r.In(() => new[] { 4, 5, 6 }.Select(x => Dm.@new<obj_structure_closet_crate>(locate(x, 8, 1))).ToArray());
        var ways = new List<(double X, double Y)>[3];
        for (int i = 0; i < 3; i++)
            ways[i] = new List<(double X, double Y)>();
        for (int t = 0; t < 190; t++)
        {
            r.In(() => Blow(r.World, EAST, Row));
            r.Step();
            for (int i = 0; i < 3; i++)
                ways[i].Add(r.In(() => Drawn(r.World, crates[i])));
        }
        for (int t = 0; t < 190; t++)
        {
            Assert.True(ways[1][t].X - ways[0][t].X > 0.48 && ways[2][t].X - ways[1][t].X > 0.48, $"they are drawn in one another at tick {t}: {ways[0][t].X:0.00} {ways[1][t].X:0.00} {ways[2][t].X:0.00}");
            if (t is > 25 and < 85) // on the way: no pause for any of them
                Assert.All(ways, way => Assert.True(way[t].X - way[t - 1].X > WindPace / 3, $"it all but stops at tick {t}: {way[t - 1].X:0.00} {way[t].X:0.00}"));
        }
        Assert.Equal(new[] { 15.5 - 5 * Crate, 15.5 - 3 * Crate, 15.5 - Crate }, ways.Select(way => way[^1].X)); // side by side
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_big_thing_turns_a_corner_without_a_stop_and_without_cutting_through_the_wall()
    {
        var r = new T2Room(4504);
        // east along y = 5 up to x = 9, then north; walls inside the corner
        r.In(() =>
        {
            for (int x = 3; x <= 8; x++)
                Waiting.NoSleep(locate(x, 6, 1).ChangeTurf(typeof(turf_closed_wall)));
        });
        var locker = r.In(() => Dm.@new<obj_structure_closet>(locate(4, 5, 1)));
        List<(double X, double Y)> way = Track(r, locker, 170, _ =>
        {
            Blow(r.World, EAST, Enumerable.Range(3, 6).Select(x => (x, 5)));
            Blow(r.World, NORTH, Enumerable.Range(5, 9).Select(y => (9, y)));
        });
        AssertSmooth(way);
        Assert.Contains(way, p => p.Y > 12);
        Assert.All(way, p => Assert.False(p.X < 8.5 + Locker - 0.02 && p.Y > 5.5 - LockerDeep + 0.02, $"it is in the wall at {p.X:0.00},{p.Y:0.00}"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void An_item_sets_off_from_where_it_is_drawn_on_its_tile()
    {
        var r = new T2Room(4511);
        obj_item it = HandsTests.Item(r, 3, 8, "paper");
        r.In(() => (it.pixel_x, it.pixel_y) = (-8, 4));
        List<(double X, double Y)> way = Track(r, it, 40, _ => Blow(r.World, EAST, Row));
        (double x, double y) = way.First(p => p.X > 2.7501);
        Assert.InRange(x, 2.75, 2.76);
        Assert.Equal(8.125, y, 3);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void It_falls_on_from_where_it_slides_when_the_floor_under_it_goes(bool space)
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        TgTestWorld.RunLevel(world, RUNLEVEL_GAME);
        LocomotionSeam.Install(world);
        atom_movable thing;
        turf center;
        using (world.Enter())
        {
            thing = Dm.@new<obj_item_wrench>(locate(2, 3, 2));
            center = locate(2, 4, 2);
        }
        (double X, double Y, double Up) last = (2, 3, FlightArc.PixelsPerTile);
        double farthest = 0, gone = double.NaN;
        var way = new List<string>();
        for (int t = 0; t < 120; t++)
        {
            using (world.Enter())
            {
                if (t < 14 && t % 10 == 0)
                    LocomotionSeam.Pull(thing, center);
                if (t == 14)
                {
                    Assert.True(last.Y > 3.1, $"it slides: {last.Y:0.00}");
                    gone = last.Y;
                    var on = (turf)thing.loc;
                    Decompression.Of(world).Set(AirFeel.Default with { Seconds = 0 }); // (the pull alone moves it)
                    if (space)
                        Waiting.NoSleep(locate(on.x, on.y, 1).ChangeTurf(typeof(turf_open_space)));
                    Waiting.NoSleep(on.ChangeTurf(typeof(turf_open_openspace)));
                }
            }
            world.Step();
            using (world.Enter())
            {
                (double x, double y, double lift) = Place(world, thing);
                double up = lift + (Dm.num(thing.z) - 1) * FlightArc.PixelsPerTile;
                way.Add($"{t}: ({x:0.000}, {y:0.000}) up {up:0.000}");
                Assert.True(Math.Abs(x - last.X) < 0.11 && Math.Abs(y - last.Y) < 0.11 && up - last.Up is > -6 and < 0.01, "a jump\n" + string.Join("\n", way)); // (9.8 m/s2 over two metres: 5 tile pixels a tick at the end)
                farthest = Math.Max(farthest, y);
                last = (x, y, up);
            }
        }
        using (world.Enter())
        {
            Assert.Equal((1f, 0.0), (thing.z, Math.Round(last.Up, 3)));
            Assert.True(farthest > gone + 0.2, $"its speed took it on while it fell: from {gone:0.00} to {farthest:0.00}");
        }
        Assert.Empty(log.Runtimes);
    }

    [Theory]
    [InlineData("item")]
    [InlineData("locker")]
    [InlineData("girder")]
    public void What_the_wind_blows_into_hyperspace_flies_back_in_an_arc_time_and_again(string what)
    {
        var r = new T2Room(4541);
        r.In(() => Decompression.Of(r.World).Set(AirFeel.Default with { Seconds = 0 })); // (the test's wind alone blows)
        r.In(() => Waiting.NoSleep(((turf)locate(4, 8, 1)).ChangeTurf(typeof(turf_open_space_transit_west)))); // it throws things east
        atom_movable thing = what == "item" ? HandsTests.Item(r, 7, 8, "paper")
            : r.In(() => what == "locker" ? (atom_movable)Dm.@new<obj_structure_closet>(locate(7, 8, 1)) : Dm.@new<obj_structure_girder>(locate(7, 8, 1)));
        r.In(() => thing.anchored = FALSE);
        int back = 0;
        bool flew = false;
        List<(double X, double Y)> way = Track(r, thing, 300, _ =>
        {
            Blow(r.World, WEST, Row);
            back += thing.throwing != null && !flew ? 1 : 0;
            flew = thing.throwing != null;
        });
        string all = string.Join(" ", way.Select(p => $"{p.X:0.00},{p.Y:0.00}"));
        Assert.True(way.Skip(60).All(p => p.X is > 4.3 and < 7 && Math.Abs(p.Y - 8) < 0.1), all); // never out there, nor far in
        Assert.True(way.Zip(way.Skip(1), Pace).Max() < 0.25, all);
        Assert.InRange(back, 7, 12); // (each time it flies for nine ticks, and the wind takes twenty to bring it to the edge again)
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData("item")]
    [InlineData("locker")]
    [InlineData("girder")]
    public void A_pull_carries_a_thing_without_a_pause_between_its_steps(string what)
    {
        var r = new T2Room(4505);
        atom_movable thing = what == "item" ? HandsTests.Item(r, 3, 4, "paper")
            : r.In(() => what == "locker" ? (atom_movable)Dm.@new<obj_structure_closet>(locate(3, 4, 1)) : Dm.@new<obj_structure_girder>(locate(3, 4, 1)));
        turf center = r.In(() => locate(12, 8, 1));
        List<(double X, double Y)> way = Track(r, thing, 330, i =>
        {
            if (i % 30 == 0) // the singularity's own time
                Assert.True(LocomotionSeam.Pull(thing, center));
        });
        List<double> paces = AssertSmooth(way);
        Assert.InRange(paces.Skip(12).Take(200).Min(), 0.03, 0.06); // a tile a step, a corner of one too
        Assert.Equal((12.0, 8.0), (Math.Round(way[^1].X, 1), Math.Round(way[^1].Y, 1)));
        Assert.Equal((12, 8), r.In(() => ((int)thing.x, (int)thing.y)));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData("item")]
    [InlineData("locker")]
    [InlineData("person")]
    public void A_black_hole_draws_in_what_is_near_it_without_a_pause_or_a_jerk(string what)
    {
        var r = new T2Room(4531);
        mob_living_carbon_human bob = what == "person" ? r.Dummy(4, 6) : null;
        atom_movable thing = bob != null ? bob : what == "item" ? HandsTests.Item(r, 4, 6, "paper") : r.In(() => Dm.@new<obj_structure_closet>(locate(4, 6, 1)));
        r.In(() =>
        {
            var hole = (obj_singularity)Dm.@new(typeof(obj_singularity), locate(11, 8, 1), 600f); // a stage three pulls within 8 tiles, once a second, and eats within 2
            ((datum_component_singularity)hole.GetComponent(typeof(datum_component_singularity))).roaming = FALSE;
        });
        var way = new List<(double X, double Y)>();
        while (way.Count < 400 && !r.In(() => QDELETED(thing)))
        {
            way.Add(r.In(() => bob == null ? Drawn(r.World, thing) : (MotionMath.ToTiles(r.State(bob).X), MotionMath.ToTiles(r.State(bob).Y))));
            r.Step();
        }
        Assert.True(way.Count < 400, "it was not eaten");
        List<double> paces = AssertSmooth(way);
        Assert.InRange(paces.Skip(12).SkipLast(1).Min(), 0.045, 0.055); // a tile a bite, though the thing comes from tile to tile and each has its own tick in a bite
        Assert.InRange(paces.Max(), 0, 0.055);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void What_somebody_takes_hold_of_or_picks_up_is_theirs_at_once()
    {
        var r = new T2Room(4506);
        mob_living_carbon_human bob = r.Join(8, 9, "Bob", name: "bob");
        r.In(() => bob.pressure_resistance = 1000);
        var crate = r.In(() => Dm.@new<obj_structure_closet_crate>(locate(4, 8, 1)));
        for (int i = 0; r.In(() => crate.x) < 8 && i < 100; i++)
        {
            r.In(() => Blow(r.World, EAST, Row));
            r.Step();
        }
        r.Command(() => Waiting.NoSleep(bob.start_pulling(crate)));
        r.Step(2);
        r.In(() =>
        {
            Assert.Same(bob, crate.pulledby);
            Assert.False(FlightSeam.Of(r.World).IsFlying(crate));
            Assert.True(crate.dm_flight.IsNone);
        });
        r.AssertNoRuntimes();
    }

    // A room without gravity and air.
    private static T2Room Space(ulong seed)
    {
        var r = new T2Room(seed);
        r.In(() =>
        {
            for (int x = 2; x <= 15; x++)
                for (int y = 2; y <= 15; y++)
                {
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_space)));
                    ((turf_open)locate(x, y, 1)).air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
                }
        });
        return r;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_weightless_thing_that_gets_a_push_floats_off_in_one_motion(bool big)
    {
        T2Room r = Space(4510);
        atom_movable thing = big ? r.In(() => (atom_movable)Dm.@new<obj_structure_closet_crate>(locate(4, 8, 1))) : HandsTests.Item(r, 4, 8, "paper");
        List<(double X, double Y)> way = Track(r, thing, 80, i =>
        {
            if (i == 2)
                Assert.True(Dm.truthy(Waiting.NoSleep(thing.newtonian_move(dir2angle(EAST)))));
        });
        AssertSmooth(way);
        List<double> late = way.Skip(20).Zip(way.Skip(21), Pace).ToList(); // tg's drift: a tile in 5 ds
        Assert.InRange(late.Min(), WindPace * 0.99, WindPace * 1.01);
        Assert.InRange(late.Max(), WindPace * 0.99, WindPace * 1.01);
        Assert.Equal(8, way[^1].Y, 3);
        Assert.Equal((int)Math.Round(way[^1].X), r.In(() => (int)thing.x), 1.0);
        r.In(() => Assert.Null(thing.drift_handler));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Each_push_adds_to_the_speed_of_a_weightless_thing(bool big)
    {
        T2Room r = Space(4512);
        atom_movable thing = big ? r.In(() => (atom_movable)Dm.@new<obj_structure_closet_crate>(locate(5, 5, 1))) : HandsTests.Item(r, 5, 5, "paper");
        // so many pushes of a tenth of a newton, and the speed after them in tenths of what a newton gives
        void Push(float dir, int times, double east, double north)
        {
            for (int i = 0; i < times; i++)
                r.In(() => Assert.True(Dm.truthy(Waiting.NoSleep(thing.newtonian_move(dir2angle(dir), drift_force: 0.1f)))));
            List<(double X, double Y)> way = Track(r, thing, 40, _ => { });
            Assert.Equal((east * WindPace / 10, north * WindPace / 10), ((way[^1].X - way[^21].X) / 20, (way[^1].Y - way[^21].Y) / 20), (a, b) => Math.Abs(a.Item1 - b.Item1) + Math.Abs(a.Item2 - b.Item2) < WindPace / 25); // (a crate goes in halves of a subunit a tick)
        }
        Push(EAST, 1, 1, 0);
        Push(EAST, 3, 4, 0);
        Push(NORTH, 3, 4, 3);
        Push(WEST, 6, -2, 3);
        Push(SOUTH, 3, -2, 0);
        Push(EAST, 2, 0, 0);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Steps_that_something_else_makes_send_a_weightless_thing_off_no_faster_than_one_does(bool big)
    {
        T2Room r = Space(4513);
        atom_movable thing = big ? r.In(() => (atom_movable)Dm.@new<obj_structure_closet_crate>(locate(3, 8, 1))) : HandsTests.Item(r, 3, 8, "paper");
        List<(double X, double Y)> way = Track(r, thing, 60, i =>
        {
            if (i < 12 && i % 4 == 0)
                Waiting.NoSleep(step(thing, EAST));
        });
        List<double> late = way.Skip(35).Zip(way.Skip(36), Pace).ToList();
        Assert.InRange(late.Min(), WindPace * 0.99, WindPace * 1.01);
        Assert.InRange(late.Max(), WindPace * 0.99, WindPace * 1.01);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_weightless_item_floats_back_evenly_from_what_it_hits()
    {
        T2Room r = Space(4511);
        obj_item it = HandsTests.Item(r, 7, 8, "paper");
        r.In(() => Waiting.NoSleep(Dm.@new<obj_structure_closet>(locate(14, 8, 1)).set_anchored(TRUE)));
        List<(double X, double Y)> way = Track(r, it, 60, i =>
        {
            if (i == 0)
                Waiting.Detach(it.throw_at(locate(15, 8, 1), 10, 3));
        });
        int hit = way.FindIndex(p => p.X > 13.2);
        Assert.InRange(hit, 5, 20);
        List<double> back = way.Skip(hit).Zip(way.Skip(hit + 1), (a, b) => a.X - b.X).ToList();
        Assert.True(back.All(p => p > -0.3 && p < WindPace * 1.01), "it goes back a tile at once: " + string.Join(" ", way.Select(p => $"{p.X:0.00}")));
        Assert.InRange(back[^1], WindPace * 0.99, WindPace * 1.01);
        Assert.True(way[^1].X < 12, $"it floats away from the locker: {way[^1].X:0.00}");
        r.AssertNoRuntimes();
    }

    // DV2066: it flies back with a share of its speed, and keeps what it has along the wall; what comes slowly stays there.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_weightless_thing_bounces_off_a_wall_that_it_hits_at_speed(bool big)
    {
        T2Room r = Space(4514);
        r.In(() =>
        {
            for (int y = 2; y <= 15; y++)
                Waiting.NoSleep(locate(12, y, 1).ChangeTurf(typeof(turf_closed_wall)));
        });
        atom_movable thing = big ? r.In(() => (atom_movable)Dm.@new<obj_structure_closet_crate>(locate(5, 4, 1))) : HandsTests.Item(r, 5, 4, "paper");
        List<(double X, double Y)> way = Track(r, thing, 90, i =>
        {
            if (i != 2)
                return;
            Waiting.NoSleep(thing.newtonian_move(dir2angle(EAST), drift_force: 3));
            Waiting.NoSleep(thing.newtonian_move(dir2angle(NORTH), drift_force: 0.6f));
        });
        string all = string.Join(" ", way.Select(p => $"{p.X:0.00},{p.Y:0.00}"));
        int hit = way.FindIndex(p => p.X == way.Max(q => q.X));
        Assert.InRange(way[hit].X, 10.9, 11.5);
        double comes = way[hit - 5].X - way[hit - 6].X, leaves = way[hit + 9].X - way[hit + 8].X;
        Assert.True(Math.Abs(leaves + comes * MotionStep.BounceShare) < 0.005, $"it came at {comes:0.000} and left at {leaves:0.000}: {all}");
        Assert.Equal(way[hit - 5].Y - way[hit - 6].Y, way[hit + 9].Y - way[hit + 8].Y, 3);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Two_weightless_crates_that_meet_at_speed_share_it()
    {
        T2Room r = Space(4515);
        (obj_structure_closet_crate one, obj_structure_closet_crate two) = r.In(() => (Dm.@new<obj_structure_closet_crate>(locate(4, 8, 1)), Dm.@new<obj_structure_closet_crate>(locate(8, 8, 1))));
        List<(double X, double Y)> other = new();
        List<(double X, double Y)> way = Track(r, one, 50, i =>
        {
            if (i == 2)
                Waiting.NoSleep(one.newtonian_move(dir2angle(EAST), drift_force: 3));
            other.Add(Drawn(r.World, two));
        });
        string all = string.Join(" ", way.Zip(other, (a, b) => $"{a.X:0.00}/{b.X:0.00}"));
        double comes = way.Zip(way.Skip(1), (a, b) => b.X - a.X).Max(), after = way[^1].X - way[^2].X, struck = other[^1].X - other[^2].X;
        Assert.True(struck > after && after > 0 && Math.Abs(struck - comes * 0.7) < 0.01 && Math.Abs(after - comes * 0.3) < 0.01, all);
        Assert.All(way.Zip(other), p => Assert.True(p.Second.X - p.First.X > 2 * Crate - 0.1, all));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_weightless_thing_goes_on_at_its_speed_when_the_wind_is_over(bool big)
    {
        T2Room r = Space(4507);
        atom_movable thing = big ? r.In(() => (atom_movable)Dm.@new<obj_structure_closet_crate>(locate(3, 8, 1))) : HandsTests.Item(r, 3, 8, "paper");
        List<(double X, double Y)> way = Track(r, thing, 90, i =>
        {
            if (i < 30)
                Blow(r.World, EAST, Row);
        });
        AssertSmooth(way);
        List<double> late = way.Skip(50).Zip(way.Skip(51), Pace).ToList();
        Assert.InRange(late.Min(), WindPace * 0.99, WindPace * 1.01);
        Assert.InRange(late.Max(), WindPace * 0.99, WindPace * 1.01);
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_wind_takes_a_thing_over_the_edge_of_a_hole_and_it_falls_from_there(bool big)
    {
        World world = T2Maps.Boot("multiz", out TgTestWorld.Log log);
        LocomotionSeam.Install(world);
        TgTestWorld.RunLevel(world, RUNLEVEL_GAME);
        atom_movable thing;
        using (world.Enter())
            thing = big ? Dm.@new<obj_structure_closet_crate>(locate(2, 3, 2)) : Dm.@new<obj_item_wrench>(locate(2, 3, 2));
        var way = new List<(double X, double Height)>();
        for (int i = 0; i < 90; i++)
        {
            using (world.Enter())
                if (i % 10 == 0 && i < 40)
                    thing.experience_pressure_difference(200f, EAST);
            world.Step();
            using (world.Enter())
            {
                (double x, _, double lift) = Place(world, thing);
                way.Add((x, lift + (Dm.num(thing.z) - 1) * FlightArc.PixelsPerTile));
            }
        }
        string all = string.Join(" ", way.Select(p => $"{p.X:0.00}:{p.Height:0}"));
        Assert.Equal(0, way[^1].Height, 3);
        Assert.All(way, p => Assert.True(p.Height > 31.9 || p.X >= 2.5 - 1e-3, "it falls through the floor before the edge: " + all));
        for (int i = 1; i < way.Count; i++)
        {
            Assert.True(Math.Abs(way[i].Height - way[i - 1].Height) < 8, "its height jumps: " + all);
            Assert.True(Math.Abs(way[i].X - way[i - 1].X) < 0.15, "it jumps: " + all);
        }
        using (world.Enter())
            Assert.Empty(log.Runtimes);
    }

    [Fact]
    public void The_same_wind_gives_the_same_world()
    {
        ulong Run()
        {
            var r = new T2Room(4508);
            r.In(() =>
            {
                for (int x = 3; x < 9; x++)
                {
                    Dm.@new<obj_structure_closet_crate>(locate(x, 8, 1));
                    Dm.@new<obj_item_wrench>(locate(x, 8, 1));
                }
            });
            for (int i = 0; i < 60; i++)
            {
                r.In(() => Blow(r.World, EAST, Row));
                r.Step();
            }
            return r.World.ComputeStateHash();
        }
        Assert.Equal(Run(), Run());
    }
}
