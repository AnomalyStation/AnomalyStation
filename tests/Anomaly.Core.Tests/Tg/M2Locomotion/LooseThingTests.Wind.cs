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

// DV2025: the wind and pulls carry a loose thing by its own box, and the clients are told of it by arcs that they draw it along.
public partial class LooseThingTests
{
    // Blows on tiles for one tick more: SSair's next pass finds the wind there.
    private static void Blow(T2Room r, float dir, IEnumerable<(int X, int Y)> tiles, float kpa = 200f, int z = 1, byte upright = 0)
        => r.In(() =>
        {
            foreach ((int x, int y) in tiles)
            {
                if (locate(x, y, z) is not turf_open t)
                    continue;
                (t.pressure_difference, t.pressure_direction, t.airflow_vertical, t.airflow) = (kpa, dir, upright, AirWind.Toward(upright != 0 ? upright : (int)dir, kpa));
                if (!Dm.@in(t, SSair.high_pressure_delta))
                    Dm.append(ref SSair.high_pressure_delta, t);
            }
        });

    private static IEnumerable<(int X, int Y)> RowOf(int y, int from = 2, int to = 15) => Enumerable.Range(from, to - from + 1).Select(x => (x, y));

    // What a client is told of a thing and what is true, tick by tick: it draws it along its arc, else at its place.
    private sealed class Seen(T2Room r, obj thing)
    {
        internal readonly List<MotionState> Way = [];
        internal readonly List<(double X, double Y, double Up)> Drawn = [];
        internal int Arcs;
        private FlightArc _last;

        internal MotionState Last => Way[^1];

        internal void Note()
        {
            MotionState at = Where(r, thing);
            FlightArc arc = r.In(() => thing.dm_flight);
            if (arc != _last)
                Arcs++;
            _last = arc;
            (double x, double y, double up) = arc.IsNone ? (at.X / (double)C, at.Y / (double)C, at.Height / 8.0) : arc.At(r.World.Tick);
            Way.Add(at);
            Drawn.Add((x, y, up));
            Assert.True(Math.Abs(x * C - at.X) <= 5 && Math.Abs(y * C - at.Y) <= 5 && Math.Abs(up * 8 - at.Height) <= 5, $"it is drawn at ({x:F3}, {y:F3}) {up:F1} up, but it is at {At(in at)}\n{this}");
            (int tx, int ty, int tz) = r.In(() => ((int)thing.x, (int)thing.y, (int)thing.z));
            Assert.True(tz == at.Z && Math.Abs(tx - at.TileX) <= 1 && Math.Abs(ty - at.TileY) <= 1, $"tg has it on ({tx}, {ty}, {tz}), it is at {At(in at)}\n{this}");
        }

        public override string ToString() => string.Join("\n", Way.Select((s, i) => $"{i}: {At(in s)}, drawn at ({Drawn[i].X:F3}, {Drawn[i].Y:F3}) {Drawn[i].Up:F1} up"));
    }

    // Lets the world run and looks at the things after every tick.
    private static void Watch(T2Room r, int ticks, Action<int> before, params Seen[] seen)
    {
        for (int i = 0; i < ticks; i++)
        {
            before(i);
            r.Step();
            foreach (Seen one in seen)
                one.Note();
        }
    }

    // Puts a thing off the middle of its tile, as if somebody had left it there.
    private static void Shove(T2Room r, mob_living who, obj thing, float dir, int ticks)
    {
        Pull(r, who, thing);
        Go(r, who, dir, ticks, thing);
        r.Command(() => Waiting.NoSleep(who.stop_pulling()));
        r.Step(30);
    }

    [Theory]
    [InlineData("chair")]
    [InlineData("crate")]
    [InlineData("wall")]
    public void TheWindCarriesACrateOnItsLineAndItStopsByItsBox(string at)
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 4, 8);
        var crate = Make<obj_structure_closet_crate>(r, 4, 7);
        Shove(r, bob, crate, NORTH, 5);
        MotionState was = Where(r, crate);
        Assert.True(was.Y % C is not 0 && !MotionStep.IsUnderWay(in was), At(in was));
        obj stop = at switch
        {
            "chair" => Make<obj_structure_chair>(r, 12, was.TileY),
            "crate" => Make<obj_structure_closet_crate>(r, 12, was.TileY),
            _ => null,
        };
        r.In(() => bob.pressure_resistance = 1000);
        var seen = new Seen(r, crate);
        Watch(r, 160, _ => Blow(r, EAST, RowOf(was.TileY, 2, 11)), seen);
        string way = seen.ToString();

        Assert.All(seen.Way, s => Assert.True(s.Y == was.Y, way)); // never to the middle of a tile first
        int face = stop switch
        {
            null => 15 * C + 128,
            obj_structure_chair => r.In(() => ShapeIndex.Of(r.World).Find(stop)).Walk.Min(b => b.X0) + 128,
            _ => Box(r, stop).West,
        };
        // (over tiles without wind it slides on, slower and slower)
        Assert.True(Math.Abs(face - Box(r, crate).East) <= (stop == null ? 4 * C : 1), $"it stands with its side at {Box(r, crate).East}, what is before it begins at {face}\n{way}");
        Assert.True(r.In(() => crate.dm_flight.IsNone), way);
        Assert.True(seen.Arcs <= 8, $"{seen.Arcs} arcs\n{way}");
        int[] paces = [.. seen.Way.Zip(seen.Way.Skip(1), (a, b) => b.X - a.X)];
        Assert.InRange(paces.Skip(18).Take(40).Min(), 25, 26); // a tenth of a tile a tick
        Assert.InRange(paces.Max(), 25, 27);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void PressedAgainstAWallItCostsTheClientsNothing()
    {
        T2Room r = Room();
        var crate = Make<obj_structure_closet_crate>(r, 13, 5);
        var seen = new Seen(r, crate);
        Watch(r, 60, _ => Blow(r, EAST, RowOf(5)), seen);
        (MotionState stood, int arcs) = (seen.Last, seen.Arcs);
        Assert.Equal(15 * C + 128, Box(r, crate).East);
        Watch(r, 100, _ => Blow(r, EAST, RowOf(5)), seen);
        Assert.Equal((stood.X, stood.Y, arcs), (seen.Last.X, seen.Last.Y, seen.Arcs));
        // it goes on as soon as nothing holds it: the wind turns
        Watch(r, 30, _ => Blow(r, NORTH, [(15, 5), (15, 6), (15, 7), (15, 8)]), seen);
        Assert.True(seen.Last.Y > 6 * C, seen.ToString());
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AFasterOneBehindGoesAtTheSpeedOfTheOneBeforeIt()
    {
        T2Room r = Room();
        var before = Make<obj_structure_closet_crate>(r, 6, 5);
        var behind = Make<obj_structure_closet_crate>(r, 3, 5);
        var chair = Make<obj_structure_chair_office>(r, 9, 5);
        r.In(() => before.pressure_resistance = 100); // half as fast
        (Seen first, Seen second) = (new Seen(r, before), new Seen(r, behind));
        Watch(r, 120, _ => Blow(r, EAST, RowOf(5), 100f), first, second);
        string way = $"the first:\n{first}\nthe second:\n{second}";
        int gap(int i) => first.Way[i].X - second.Way[i].X;
        int met = Enumerable.Range(0, 120).First(i => gap(i) <= 128 + 1);
        Assert.InRange(met, 10, 80);
        for (int i = met + 8; i < 110; i++)
        {
            Assert.True(gap(i) is >= 128 and <= 128 + 24, $"tick {i}: {gap(i)} apart\n{way}"); // side by side
            int pace = second.Way[i].X - second.Way[i - 1].X;
            Assert.True(pace > 0, $"tick {i}: it goes and waits by turns\n{way}");
        }
        Assert.True(first.Arcs <= 12 && second.Arcs <= 12, $"{first.Arcs} and {second.Arcs} arcs\n{way}");
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ACrateInTheWindTakesALooseChairAlong()
    {
        T2Room r = Room();
        var crate = Make<obj_structure_closet_crate>(r, 4, 5);
        var chair = Make<obj_structure_chair_office>(r, 7, 5);
        r.In(() => chair.pressure_resistance = 100000); // the wind alone does not move it
        (Seen its, Seen chairs) = (new Seen(r, crate), new Seen(r, chair));
        Watch(r, 100, _ => Blow(r, EAST, RowOf(5)), its, chairs);
        string way = $"the crate:\n{its}\nthe chair:\n{chairs}";
        Assert.True(chairs.Last.X > 11 * C, way);
        Assert.True(Box(r, chair).West >= Box(r, crate).East - 1, way);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void APullTakesItAlongAWallAndThroughAGap()
    {
        T2Room r = Room();
        // a wall with a gap at x 9; the centre is behind it, farther east than the gap
        Walls(r, [.. RowOf(9).Where(t => t.X != 9)]);
        var locker = Make<obj_structure_closet>(r, 4, 5);
        turf center = r.In(() => locate(9, 13, 1));
        var seen = new Seen(r, locker);
        Watch(r, 640, i =>
        {
            if (i % 30 == 0)
                r.In(() => Assert.True(LocomotionSeam.Pull(locker, center)));
        }, seen);
        string way = seen.ToString();
        Assert.All(seen.Way, s => Assert.False(Math.Abs(s.Y - 9 * C) < 128 + 39 - 1 && Math.Abs(s.X - 9 * C) > 128 - 58 + 1, $"it is in the wall at {At(in s)}\n{way}"));
        Assert.True(Math.Abs(seen.Last.X - 9 * C) <= 16 && Math.Abs(seen.Last.Y - 13 * C) <= 16, way);
        Assert.True(r.In(() => locker.dm_flight.IsNone), way);
        r.AssertNoRuntimes();
    }

    // A pull that takes hold of it as it brakes, at just the speed that it has come down to, carries it on: it is not told to stand still at a time that has passed.
    [Fact]
    public void APullThatFindsItBrakingAtItsOwnSpeedTakesItOn()
    {
        T2Room r = Room();
        turf center = r.In(() => locate(14, 5, 1));
        foreach (int braking in new[] { 4, 10, 16, 22 })
            for (int every = 6; every <= 16; every++)
            {
                var locker = Make<obj_structure_closet>(r, 3, 5);
                int since = 0;
                for (int i = 0; i < 90; i++)
                {
                    since += r.In(() => locker.dm_flight is { VX: > 0, ToX: 0 }) || since > 0 ? 1 : 0;
                    if (i == 0 || since >= braking && since < braking + 25)
                        r.In(() => LocomotionSeam.Pull(locker, center, i == 0 ? 5 : every));
                    r.Step(1);
                    FlightArc arc = r.In(() => locker.dm_flight);
                    Assert.True(arc.RampTicks >= 0, $"{braking} ticks after it began to brake pulled at a tile in {every} ticks: {arc}");
                }
                r.In(() => qdel(locker));
            }
        r.AssertNoRuntimes();
    }

    [Fact]
    public void BlownOverAnEdgeItFallsOnItsWayAndSlidesOnBelow()
    {
        T2Room r = Room(levels: 2);
        r.In(() =>
        {
            for (int x = 7; x <= 14; x++)
                Waiting.NoSleep(locate(x, 5, 2).ChangeTurf(typeof(turf_open_openspace), flags: CHANGETURF_NO_AREA_CHANGE));
        });
        var crate = Make<obj_structure_closet_crate>(r, 4, 5, 2);
        var seen = new Seen(r, crate);
        Watch(r, 120, _ => Blow(r, EAST, RowOf(5, 2, 6), z: 2), seen);
        string way = seen.ToString();
        Assert.Equal((1, 0), (seen.Last.Z, seen.Last.Height));
        int down = seen.Way.FindIndex(s => s.Z == 1 && s.Height == 0);
        Assert.True(seen.Last.X > seen.Way[down].X + 100, $"it slides on where it lands\n{way}"); // friction needs about 1.7 m from this speed
        int high(int i) => (seen.Way[i].Z - 1) * C + seen.Way[i].Height;
        for (int i = 1; i < seen.Way.Count; i++)
        {
            Assert.True(high(i) <= high(i - 1) && high(i - 1) - high(i) <= 48, $"tick {i}: it does not fall evenly\n{way}");
            Assert.True(seen.Way[i].X - seen.Way[i - 1].X is >= 0 and <= 42, $"tick {i}: a jump\n{way}");
        }
        r.In(() => Assert.True(crate.dm_flight.IsNone));
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhenTheFloorUnderItGoesItFallsOnItsWay(bool space)
    {
        T2Room r = Room(levels: 2);
        if (space)
            r.In(() =>
            {
                for (int x = 6; x <= 14; x++)
                    Waiting.NoSleep(locate(x, 5, 1).ChangeTurf(typeof(turf_open_space)));
            });
        var crate = Make<obj_structure_closet_crate>(r, 4, 5, 2);
        var seen = new Seen(r, crate);
        Watch(r, 120, i =>
        {
            if (i == 40)
                r.In(() =>
                {
                    for (int x = 6; x <= 14; x++)
                        Waiting.NoSleep(locate(x, 5, 2).ChangeTurf(typeof(turf_open_openspace), flags: CHANGETURF_NO_AREA_CHANGE));
                });
            if (i < 40)
                Blow(r, EAST, RowOf(5), z: 2);
        }, seen);
        string way = seen.ToString();
        int high(int i) => (seen.Way[i].Z - 1) * C + seen.Way[i].Height;
        Assert.Equal(1, seen.Last.Z);
        for (int i = 1; i < seen.Way.Count; i++)
        {
            Assert.True(high(i) <= high(i - 1) && high(i - 1) - high(i) <= 48, $"tick {i}: it does not fall evenly\n{way}");
            Assert.True(seen.Way[i].X - seen.Way[i - 1].X is >= 0 and <= 28, $"tick {i}: a jump\n{way}");
        }
        Assert.True(seen.Last.X > seen.Way[40].X + C, way); // its speed took it on
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhoTakesHoldOfItHasItAloneAndThenTheWindHasItAgain()
    {
        T2Room r = Room();
        mob_living_carbon_human bob = Bob(r, 8, 6);
        r.In(() => bob.pressure_resistance = 1000);
        var crate = Make<obj_structure_closet_crate>(r, 5, 5);
        var seen = new Seen(r, crate);
        for (int i = 0; i < 60 && Where(r, crate).X < 7 * C + 60; i++)
            Watch(r, 1, _ => Blow(r, EAST, RowOf(5)), seen);
        r.In(() => Waiting.NoSleep(bob.start_pulling(crate)));
        // it hangs on his rope: what blows takes it nowhere
        Watch(r, 60, i => Blow(r, EAST, RowOf(5)), seen);
        MotionState held = seen.Last;
        string way = seen.ToString();
        Assert.True(Apart(in held, r.State(bob)) <= 320, way);
        Assert.Equal(held.X, seen.Way[^20].X);
        Assert.True(r.In(() => crate.dm_flight.IsNone && ReferenceEquals(crate, bob.pulling)), way);
        r.Command(() => Waiting.NoSleep(bob.stop_pulling()));
        Watch(r, 60, i => Blow(r, EAST, RowOf(5)), seen);
        Assert.True(seen.Last.X > held.X + 3 * C, seen.ToString());
        r.AssertNoRuntimes();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WhatIsUnderAnOpeningGoesUpThroughIt(bool wind)
    {
        T2Room r = Room(levels: 2);
        r.In(() =>
        {
            for (int x = 7; x <= 9; x++)
                for (int y = 4; y <= 6; y++)
                    Waiting.NoSleep(locate(x, y, 2).ChangeTurf(typeof(turf_open_openspace), flags: CHANGETURF_NO_AREA_CHANGE));
        });
        var crate = Make<obj_structure_closet_crate>(r, 8, 5);
        turf center = r.In(() => locate(8, 5, 2));
        var seen = new Seen(r, crate);
        Watch(r, 60, i =>
        {
            if (wind)
                Blow(r, 0, [(8, 5)], z: 1, upright: MotionDir.Up);
            else if (i % 30 == 0)
                r.In(() => LocomotionSeam.Pull(crate, center));
        }, seen);
        string way = seen.ToString();
        int high(in MotionState s) => (s.Z - 1) * C + s.Height;
        Assert.True(seen.Way.Max(s => high(in s)) > C - 60, way);
        for (int i = 1; i < seen.Way.Count; i++)
            Assert.True(Math.Abs(high(seen.Way[i]) - high(seen.Way[i - 1])) <= 48, $"tick {i}: a jump\n{way}");
        // and it falls when nothing holds it any more
        Watch(r, 90, _ => { }, seen);
        Assert.Equal((1, 0), (seen.Last.Z, seen.Last.Height));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void WhatOnePushesOffWhereItWeighsNothingFliesOn()
    {
        T2Room r = Room();
        r.In(() =>
        {
            for (int x = 7; x <= 15; x++)
                ((turf)locate(x, 5, 1)).force_no_gravity = TRUE;
        });
        mob_living_carbon_human bob = Bob(r, 3, 5);
        var crate = Make<obj_structure_closet_crate>(r, 5, 5);
        var way = Go(r, bob, EAST, 25, crate);
        int pace = way[^1].What.X - way[^2].What.X;
        string trace = Trace(way);
        Assert.True(way[^1].What.TileX >= 7 && pace > 38, trace);
        r.Go(bob, 0, 0, T2Room.Yaw(EAST));
        var seen = new Seen(r, crate);
        Watch(r, 60, _ => { }, seen);
        int[] paces = [.. seen.Way.Zip(seen.Way.Skip(1), (a, b) => b.X - a.X)];
        Assert.All(paces.Take(20), one => Assert.InRange(one, pace - 2, pace + 2));
        Assert.Equal(15 * C + 128, seen.Way.Max(at => at.X) + Box(r, crate).East - seen.Way[^1].X); // it came right up to the wall
        Assert.True(paces[^1] < 0, "and bounced off it: " + seen);
        Assert.True(seen.Arcs <= 6, seen.ToString());
        r.AssertNoRuntimes();
    }

    [Fact]
    public void ThrownItGoesOnFromWhereItComesDown()
    {
        T2Room r = Room();
        var crate = Make<obj_structure_closet_crate>(r, 3, 5);
        var seen = new Seen(r, crate);
        var drawn = new List<double>();
        r.In(() => Waiting.Detach(crate.throw_at(locate(8, 5, 1), 6, 1)));
        for (int i = 0; i < 80; i++)
        {
            r.Step();
            drawn.Add(r.In(() => crate.dm_flight.IsNone ? LocomotionSeam.WhereIs(r.World, crate, (turf)crate.loc).X / (double)C : crate.dm_flight.At(r.World.Tick).X));
        }
        string way = string.Join(" ", drawn.Select(x => $"{x:F2}"));
        for (int i = 1; i < drawn.Count; i++)
            Assert.True(drawn[i] >= drawn[i - 1] - 0.02 && drawn[i] - drawn[i - 1] < 0.3, $"tick {i}: a jump\n{way}");
        Assert.True(r.In(() => crate.dm_flight.IsNone && crate.throwing == null) && drawn[^1] > 6, way);
        Assert.Equal(drawn[^1], drawn[^20]);
        r.AssertNoRuntimes();
    }

    // Rooms full of walls, chairs, crates and lockers, winds that change and pulls: nothing gets into a wall or another thing, what the clients draw is where it is.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    public void InAStormNothingGetsIntoAnythingElse(int seed)
    {
        var dice = new Random(seed);
        T2Room r = Room();
        var free = Enumerable.Range(0, 14 * 14).Select(i => (X: 2 + i % 14, Y: 2 + i / 14)).OrderBy(_ => dice.Next()).ToList();
        Walls(r, [.. free.Take(16)]);
        var things = new List<obj>();
        r.In(() =>
        {
            foreach ((int x, int y) in free.Skip(16).Take(8))
                Dm.@new<obj_structure_chair>(locate(x, y, 1));
            foreach ((int x, int y) in free.Skip(24).Take(18))
                things.Add(dice.Next(4) switch
                {
                    0 => Dm.@new<obj_structure_closet>(locate(x, y, 1)),
                    1 => Dm.@new<obj_structure_chair_office>(locate(x, y, 1)),
                    _ => Dm.@new<obj_structure_closet_crate>(locate(x, y, 1)),
                });
        });
        turf center = r.In(() => (turf)locate(8, 8, 1));
        Seen[] seen = [.. things.Select(t => new Seen(r, t))];
        float dir = EAST;
        var stamp = new Dictionary<obj, (int, int, int, int)>();
        string last(int one) => things[one].name + ":\n" + string.Join("\n", seen[one].ToString().Split('\n').TakeLast(8));
        for (int i = 0; i < 600; i++)
        {
            if (i % 50 == 0)
                dir = (float)(1 << dice.Next(4));
            bool pulls = i / 150 % 2 == 1;
            Watch(r, 1, _ =>
            {
                if (!pulls)
                    Blow(r, dir, Enumerable.Range(2, 14).SelectMany(y => RowOf(y)), 60 + 30 * (i / 50 % 6));
                else if (i % 30 == 0)
                    r.In(() => things.ForEach(t => LocomotionSeam.Pull(t, center)));
            }, seen);
            foreach (obj t in things)
                stamp[t] = Box(r, t);
            for (int a = 0; a < things.Count; a++)
            {
                (int west, int south, int east, int north) = stamp[things[a]];
                foreach ((int x, int y) in free.Take(16))
                    if (west < x * C + 125 && east > x * C - 125 && south < y * C + 125 && north > y * C - 125) // (round a corner it goes in a small bow)
                        Assert.Fail($"tick {i}: {things[a].name} is in the wall ({x}, {y}): {last(a)}");
                for (int b = 0; b < a; b++)
                {
                    (int w, int s, int e, int n) = stamp[things[b]];
                    if (west < e - 3 && east > w + 3 && south < n - 3 && north > s + 3)
                        Assert.Fail($"tick {i}: in each other\n{last(a)}\n{last(b)}");
                }
            }
        }
        int arcs = seen.Sum(s => s.Arcs);
        Assert.True(arcs < things.Count * 30 * 3, $"{arcs} arcs for {things.Count} things in 30 seconds"); // (each is some 60 bytes)
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheSameStormGivesTheSameWorld()
    {
        ulong Run()
        {
            T2Room r = Room();
            for (int x = 3; x < 9; x++)
            {
                Make<obj_structure_closet_crate>(r, x, 5);
                Make<obj_structure_chair_office>(r, x, 6);
            }
            for (int i = 0; i < 80; i++)
            {
                Blow(r, i < 50 ? EAST : NORTH, RowOf(5).Concat(RowOf(6)));
                r.Step();
            }
            return r.World.ComputeStateHash();
        }
        Assert.Equal(Run(), Run());
    }
}
