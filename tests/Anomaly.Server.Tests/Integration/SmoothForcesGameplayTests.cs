using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV357, DV416 over the real server and client: what the wind blows and a black hole draws is drawn in one motion. A player, an item, a locker and a girder set off evenly, go on without a
/// pause or a jump and come to rest evenly, and the player's own client foresees all of it.
/// </summary>
public class SmoothForcesGameplayTests(ITestOutputHelper output)
{
    private const double MostJolt = 0.012; // tiles a frame, from one frame to the next

    // An open floor in the test's room, which has walls of its own. A hole cannot eat this one, so no wind blows into space through it.
    private static void Floor(RealHeadlessWorld w) => In(w, () =>
    {
        for (int x = 5; x <= 25; x++)
            for (int y = 7; y <= 17; y++)
                Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_indestructible), flags: CHANGETURF_NO_AREA_CHANGE));
        Decompression.Of(w.World).Set(AirFeel.Default with { Seconds = 0 }); // (no rush out through what a hole eats: the test's own forces alone)
        return 0;
    });

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // Where the player's client draws some things, frame by frame.
    private sealed class Film
    {
        public readonly Dictionary<long, List<(double X, double Y)>> Ways = new();

        public Film(RealHeadlessWorld w, RealHeadlessWorld.Player p, params atom_movable[] things)
        {
            foreach (atom_movable thing in things)
                Ways[thing.dm_id] = new();
            w.AfterFrame = () =>
            {
                foreach ((long id, List<(double X, double Y)> way) in Ways)
                    if (p.Client.Replica.TryGet(id, out ReplicaEntity e) && p.Session.Poses.TryGetPose(e, out RenderPose pose))
                        way.Add((pose.X, pose.Y));
            };
        }
    }

    // The way from its first to its last move is one motion: it never all but stops on the way, unless it `turns` round, and its speed never changes at a blow.
    private void AssertSmooth(string what, List<(double X, double Y)> way, double tiles, bool turns = false)
    {
        List<double> paces = way.Zip(way.Skip(1), (a, b) => Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y))).ToList();
        int first = paces.FindIndex(p => p > 1e-4), last = paces.FindLastIndex(p => p > 1e-4);
        List<double> going = paces.GetRange(first, last - first + 1), jolts = paces.Zip(paces.Skip(1), (a, b) => Math.Abs(b - a)).ToList();
        double length = paces.Sum(), top = paces.Max(), jolt = jolts.Max(), usual = going.Order().ElementAt(going.Count / 2);
        int from = paces.FindIndex(p => p > usual / 2), to = paces.FindLastIndex(p => p > usual / 2);
        double slowest = paces.GetRange(from, to - from + 1).Min();
        output.WriteLine($"{what}: {length:0.0} tiles in {(last - first + 1) / 60.0:0.0} s, {slowest * 60:0.00} to {top * 60:0.00} tiles a second, jolt {jolt:0.0000}");
        output.WriteLine("  tiles a second, tick by tick: " + string.Join(" ", paces.GetRange(first, last - first + 1).Chunk(3).Select(c => $"{c.Average() * 60:0.0}")));
        Assert.True(length > tiles, $"{what} went {length:0.0} tiles");
        Assert.True(turns || slowest > usual / 3, $"{what} all but stopped on the way: {slowest * 60:0.00} where it mostly goes {usual * 60:0.00} tiles a second");
        Assert.True(jolt < MostJolt, $"{what} jerked: its pace changed by {jolt:0.000} tiles from one frame to the next");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void The_wind_carries_them_in_one_motion(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 7, 12);
        using (w)
        {
            Floor(w);
            (obj_item_wrench wrench, obj_structure_closet locker) = In(w, () => (Dm.@new<obj_item_wrench>(locate(7, 10, 1)), Dm.@new<obj_structure_closet>(locate(7, 14, 1))));
            w.Run(2 * latency + 20);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            var film = new Film(w, p, me, wrench, locker);
            for (int tick = 0; tick < 140; tick++)
            {
                if (tick < 60)
                    In(w, () =>
                    {
                        for (int x = 5; x <= 25; x++)
                            for (int y = 9; y <= 15; y++)
                            {
                                var on = (turf_open)locate(x, y, 1);
                                (on.pressure_difference, on.pressure_direction, on.airflow) = (y == 12 ? 50 : 200, EAST, AirWind.Toward((int)EAST, y == 12 ? 50 : 200));
                                if (!Dm.@in(on, SSair.high_pressure_delta))
                                    Dm.append(ref SSair.high_pressure_delta, on);
                            }
                        return 0;
                    });
                w.Run(1);
            }
            AssertSmooth("the player", film.Ways[me.dm_id], 3);
            AssertSmooth("the wrench", film.Ways[wrench.dm_id], 4);
            AssertSmooth("the locker", film.Ways[locker.dm_id], 4);
            BoxCollisionGameplayTests.SameOnBothSides(w, p, before);
        }
    }

    // A breach sweeps the player off their feet and out into space: their own client foresees all of it, the fall too.
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void The_rush_out_of_a_breach_is_foreseen(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 11, 9);
        using (w)
        {
            obj_item_wrench wrench = In(w, () =>
            {
                REMOVE_TRAIT(me, TRAIT_GODMODE, "test"); // (nothing knocks down who has it)
                for (int x = 5; x <= 23; x++)
                    for (int y = 2; y <= 23; y++)
                        if (x is < 6 or > 14 || y is < 6 or > 18)
                            Waiting.NoSleep(locate(x, y, 1).ChangeTurf(x <= 15 && y is >= 5 and <= 19 ? typeof(turf_closed_wall) : typeof(turf_open_space), flags: CHANGETURF_NO_AREA_CHANGE));
                return Dm.@new<obj_item_wrench>(locate(10, 15, 1));
            });
            w.Run(2 * latency + 40);
            var before = (p.Counters.Corrections, p.Counters.Snaps);
            In(w, () => Waiting.NoSleep(locate(15, 12, 1).ChangeTurf(typeof(turf_open_floor_plating_airless), flags: CHANGETURF_NO_AREA_CHANGE)));
            bool fell = false;
            for (int tick = 0; tick < 200 && me.x < 19; tick++)
            {
                w.Run(1);
                fell |= In(w, () => me.body_position == LYING_DOWN);
            }
            output.WriteLine($"the player is at {me.x}, {me.y}, the wrench at {wrench.x}, {wrench.y}; {p.Counters.Corrections - before.Corrections} corrections, {p.Counters.Snaps - before.Snaps} snaps");
            Assert.True(me.x >= 19, $"they got to {me.x}, {me.y}");
            Assert.True(fell);
            Assert.True(wrench.x > 15 || QDELETED(wrench), $"the wrench got to {wrench.x}, {wrench.y}");
            Assert.Equal(before, (p.Counters.Corrections, p.Counters.Snaps)); // (the fall is the server's: a difference of less than a centimetre)
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }

    [Fact]
    public void A_black_hole_drifts_in_one_motion()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(2, 6, 17);
        using (w)
        {
            Floor(w);
            obj_singularity hole = In(w, () => Dm.@new<obj_singularity>(locate(16, 12, 1), 300f));
            w.Run(8);
            var film = new Film(w, p, hole);
            double behind = 0;
            for (int tick = 0; tick < 160; tick++)
            {
                w.Run(1);
                if (film.Ways[hole.dm_id] is { Count: > 0 } way)
                    behind = Math.Max(behind, Math.Max(Math.Abs(way[^1].X - hole.x), Math.Abs(way[^1].Y - hole.y)));
            }
            output.WriteLine($"at most {behind:0.00} tiles from the server's tile");
            AssertSmooth("the hole", film.Ways[hole.dm_id], 4, turns: true);
            Assert.True(behind < 1.3);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void A_black_hole_draws_them_in_one_motion(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 7, 12);
        using (w)
        {
            Floor(w);
            (obj_item_wrench wrench, obj_structure_girder girder, obj_singularity hole) = In(w, () =>
            {
                var beam = Dm.@new<obj_structure_girder>(locate(7, 14, 1));
                Waiting.NoSleep(beam.set_anchored(FALSE));
                var made = Dm.@new<obj_singularity>(locate(13, 12, 1), 300f);
                ((datum_component_singularity)made.singularity_component.resolve()).roaming = FALSE;
                return (Dm.@new<obj_item_wrench>(locate(7, 10, 1)), beam, made);
            });
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            var film = new Film(w, p, me, wrench, girder);
            w.Run(180); // (before the player reaches the hole)
            output.WriteLine($"the hole's size {In(w, () => hole.current_size)}, the player at {me.x}, {me.y}, the wrench at {wrench.x}, {wrench.y}, the girder at {girder.x}, {girder.y}");
            AssertSmooth("the player", film.Ways[me.dm_id], 2);
            AssertSmooth("the wrench", film.Ways[wrench.dm_id], 4);
            AssertSmooth("the girder", film.Ways[girder.dm_id], 3);
            Assert.Equal(before, (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps)); // (it still goes: the client is ahead of the server)
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }
}
