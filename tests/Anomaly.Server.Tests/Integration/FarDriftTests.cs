using System.Diagnostics;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DEVIATION(DV2059): what drifts through open space with nobody near is looked at once in a while. It comes to the same places as under somebody's eyes, meets the same things, and
/// costs next to nothing meanwhile.
/// </summary>
public class FarDriftTests(ITestOutputHelper output)
{
    private const int Second = 20, Size = 24, Levels = 400, End = 1500;

    // What tg has of a thing may be this far behind (tiles): the way of a long nap.
    private const int Behind = 40;

    // Level 1 is the room one joins in; over it is open space, 3000 tiles wide.
    private static (RealHeadlessWorld W, RealHeadlessWorld.Player P, mob Me) Space()
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 5, TimeoutSteps = 4000 },
            new ServerConfig { Seed = 7, RoomWidth = Size, RoomHeight = Size, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f, DevCommands = true }, strict: false);
        In(w, () =>
        {
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1f, "room", Dm.list(Dm.kv(ZTRAIT_STATION, Dm.TRUE))));
            SSmapping.z_level_to_stack = Dm.list(Dm.list(1f));
            Dm.@new<area_space_nearstation>();
            OpenSpace.Add("Space", Levels, -End, -End, End, End);
            return 0;
        });
        RealHeadlessWorld.Player p = w.Join("Watcher");
        mob me = w.MobOf(p);
        In(w, () =>
        {
            foreach (string trait in new string[] { TRAIT_GODMODE, TRAIT_NOBREATH, TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE })
                ADD_TRAIT(me, trait, "test");
            return 0;
        });
        w.Run(5);
        return (w, p, me);
    }

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void In(RealHeadlessWorld w, Action f)
    {
        using (w.World.Enter())
            f();
    }

    // Where a thing is, to the subunit: as the flight or the loose things' seam has it.
    private static (int X, int Y, int Z, int Height) At(RealHeadlessWorld w, atom_movable thing) => In(w, () =>
    {
        if (ShapeIndex.Of(w.World).TryGetLoose(thing.dm_id, out MotionState state, out _))
            return (state.X, state.Y, state.Z, state.Height);
        (double x, double y, double lift) = thing.dm_flight.At(w.World.Tick);
        double height = lift / FlightArc.PixelsPerTile; // (a level is as high as a tile is wide)
        int over = (int)Math.Floor(height);
        return ((int)Math.Round(x * MotionMath.SubunitsPerTile), (int)Math.Round(y * MotionMath.SubunitsPerTile), thing.dm_flight.Z + over, (int)Math.Round((height - over) * MotionMath.SubunitsPerTile));
    });

    private static obj Push(RealHeadlessWorld w, bool crate, int x, int y, int z, float angle, float force = 5f)
    {
        obj thing = In(w, () => crate ? Dm.@new<obj_structure_closet_crate>(locate(x, y, z)) : (obj)Dm.@new<obj_item_wrench>(locate(x, y, z)));
        w.Run(2);
        In(w, () => Waiting.NoSleep(thing.newtonian_move(angle, drift_force: force)));
        return thing;
    }

    // A wrench out of the player's hand, thrown to the north-east and steeply up (or down): it goes on that way through the levels.
    private static obj Throw(RealHeadlessWorld w, RealHeadlessWorld.Player p, mob me, int x, int y, int z, double steep)
    {
        obj_item_wrench wrench = In(w, () =>
        {
            DevCommands.Fly((mob_living)me);
            Waiting.Detach(me.forceMove(locate(x, y, z)));
            var held = Dm.@new<obj_item_wrench>(me.loc);
            Waiting.NoSleep(((mob_living)me).put_in_active_hand(held));
            return held;
        });
        w.Run(2 * Second);
        (float ownX, float ownY, int level) = p.Session.Prediction.RenderPosition();
        double flat = Math.Cos(steep) / Math.Sqrt(2);
        ShotAim aim = PlaySession.AimOf(new PickRay((ownX - 0.5) * 2, (ownY - 0.5) * 2, WorldScale.DefaultEyeHeight, level, flat, flat, Math.Sin(steep), 20));
        Assert.True(p.Session.Throw(new ClickTarget(TargetKind.Turf, 0, x + 5, y + 5, z, 16, 16), aim));
        w.Run(Second);
        Assert.True(In(w, () => wrench.loc) is turf, "it left the hand");
        return wrench;
    }

    [Theory]
    [InlineData("wrench", 90f)]
    [InlineData("wrench", 200f)]
    [InlineData("crate", 90f)]
    [InlineData("crate", 317f)]
    [InlineData("thrown", 0.9f)]
    [InlineData("thrown", -0.6f)]
    public void With_nobody_near_a_thing_drifts_to_where_it_would_under_somebodys_eyes(string what, float angle)
    {
        List<(int X, int Y, int Z, int Height)> Path(bool watched)
        {
            (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob me) = Space();
            using (w)
            {
                obj thing = what == "thrown" ? Throw(w, p, me, 300, 300, 200, angle) : Push(w, what == "crate", 300, 300, 200, angle);
                if (what == "thrown" && !watched)
                    In(w, () => Waiting.Detach(me.forceMove(locate(5, 5, 1))));
                void Look() => In(w, () => Waiting.Detach(me.forceMove(locate(thing.x + 20, thing.y, thing.z)))); // (from beside its way)
                for (int i = 0; i < 12; i++)
                {
                    if (watched)
                        Look();
                    w.Run(Second);
                    // what tg has of it is not far behind: at most the way of a nap
                    (int x, int y, int z, _) = At(w, thing);
                    (float, float, float) on = In(w, () => (thing.x, thing.y, thing.z));
                    const float tile = MotionMath.SubunitsPerTile;
                    Assert.True(Math.Abs(x / tile - on.Item1) < Behind && Math.Abs(y / tile - on.Item2) < Behind && Math.Abs(z - on.Item3) < Behind, $"tg has it at {on}, and it is at {x / tile}, {y / tile}, {z}");
                }
                // somebody comes to look: from now on it is where it would be if they had been there all along
                Look();
                w.Run(2);
                var path = new List<(int, int, int, int)>();
                for (int i = 0; i < 5; i++)
                {
                    w.Run(3);
                    path.Add(At(w, thing));
                }
                Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
                return path;
            }
        }
        List<(int, int, int, int)> alone = Path(false), seen = Path(true);
        output.WriteLine($"{string.Join(" ", alone)}; watched {string.Join(" ", seen)}");
        // (what is not a straight line of whole steps is rounded each time it is told: a subunit is 8 mm)
        foreach (((int X, int Y, int Z, int Height) a, (int X, int Y, int Z, int Height) b) in alone.Zip(seen))
            Assert.True(Math.Abs(a.X - b.X) <= 2 && Math.Abs(a.Y - b.Y) <= 2 && a.Z == b.Z && Math.Abs(a.Height - b.Height) <= 2, $"{a} alone, {b} watched");
        Assert.True(what != "thrown" || Math.Abs(alone[0].Item3 - 200) > 5, "it hardly rose");
        Assert.True(Math.Abs(alone[0].Item1 - 300 * MotionMath.SubunitsPerTile) + Math.Abs(alone[0].Item2 - 300 * MotionMath.SubunitsPerTile) > 20 * MotionMath.SubunitsPerTile, "it hardly moved");
    }

    [Fact]
    public void A_thing_far_from_everybody_bounces_off_what_is_built_there()
    {
        (RealHeadlessWorld w, _, _) = Space();
        using (w)
        {
            In(w, () => Waiting.Detach(locate(330, 300, 200).ChangeTurf(typeof(turf_closed_wall))));
            foreach (bool crate in new[] { false, true })
            {
                obj thing = Push(w, crate, 300, 300, 200, 90f);
                float farthest = 0;
                for (int i = 0; i < 40; i++)
                {
                    w.Run(Second / 2);
                    farthest = Math.Max(farthest, In(w, () => thing.x));
                }
                (float x, float y, float z) = In(w, () => (thing.x, thing.y, thing.z));
                Assert.InRange(farthest, 320, 329);
                Assert.True(x < 320 && (y, z) == (300f, 200f), $"it is at {x}, {y}, {z}");
            }
            Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
        }
    }

    // tg lets a throw without weight fly on for 1280 tiles: one that nobody sees sleeps on its way too, and still is a throw when it hits
    [Fact]
    public void A_throw_far_from_everybody_sleeps_and_hits_what_is_built_there()
    {
        (RealHeadlessWorld w, _, _) = Space();
        using (w)
        {
            In(w, () => Waiting.Detach(locate(600, 300, 200).ChangeTurf(typeof(turf_closed_wall))));
            obj thing = In(w, () => Dm.@new<obj_item_wrench>(locate(300, 300, 200)));
            w.Run(2);
            In(w, () => Waiting.NoSleep(thing.throw_at(locate(320, 300, 200), 20, 2)));
            long Looks() => In(w, () => UpdateBudget.Of(w.World).Done(UpdateBudget.Work.Thrown));
            w.Run(Second);
            long before = Looks();
            const int seconds = 10;
            w.Run(seconds * Second);
            Assert.InRange(Looks() - before, 1, seconds * Second / 10);
            (float x, bool flies, float went) = In(w, () => (thing.x, thing.throwing != null, thing.throwing?.dist_travelled ?? 0));
            Assert.True(flies && x > 320, $"it is at {x}, thrown: {flies}");
            Assert.InRange(went, x - 301, x - 299);
            for (int i = 0; i < 60 && In(w, () => thing.throwing != null); i++)
                w.Run(Second);
            Assert.True(In(w, () => thing.throwing == null), "the wall ended it");
            Assert.InRange(In(w, () => thing.x), 590, 599);
            Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
        }
    }

    [Fact]
    public void A_push_in_its_sleep_wakes_it()
    {
        (RealHeadlessWorld w, _, _) = Space();
        using (w)
        {
            foreach (bool crate in new[] { false, true })
            {
                obj thing = Push(w, crate, 300, 300, 200, 90f);
                w.Run(10 * Second + 7);
                float x = In(w, () => thing.x);
                Assert.True(x > 302f, $"it drifts: {x}");
                In(w, () => Waiting.NoSleep(thing.newtonian_move(0f, drift_force: 20f)));
                w.Run(10 * Second);
                Assert.True(In(w, () => thing.y) > 305f, "it goes the new way");

                // and a move of tg's own
                In(w, () => Waiting.Detach(thing.forceMove(locate(-700, -700, 100))));
                w.Run(2 * Second);
                (float X, float Y, float Z) at = In(w, () => (thing.x, thing.y, thing.z));
                Assert.True(Math.Abs(at.X + 700) < 12 && Math.Abs(at.Y + 700) < 12 && at.Z == 100, $"it is where it was put: {at}");
            }
            Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
        }
    }

    [Fact]
    public void Who_comes_near_sees_it_where_it_is()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob me) = Space();
        using (w)
        {
            obj wrench = Push(w, false, 300, 300, 200, 90f), crate = Push(w, true, 300, 310, 200, 90f);
            w.Run(10 * Second + 7);
            In(w, () => Waiting.Detach(me.forceMove(locate(wrench.x + 10, 305, 200))));
            w.Run(3); // (who appears wakes what sleeps there)
            foreach (obj thing in new[] { wrench, crate })
            {
                Assert.True(p.Client.Replica.TryGet(thing.dm_id, out var seen), "it is not there for who came");
                Assert.Equal(In(w, () => ((int)thing.x, (int)thing.y, (int)thing.z)), (seen.State.X, seen.State.Y, seen.State.Z));
            }
            Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
        }
    }

    [Fact]
    public void A_thousand_things_adrift_cost_next_to_nothing()
    {
        (RealHeadlessWorld w, _, _) = Space();
        using (w)
        {
            double Mean(int ticks)
            {
                long begun = Stopwatch.GetTimestamp();
                w.World.Step(ticks);
                return Stopwatch.GetElapsedTime(begun).TotalMilliseconds / ticks;
            }
            Mean(5 * Second);
            double before = Mean(10 * Second);
            int turfs = In(w, () => MapView.OpenTurfs(w.World).Count());
            In(w, () =>
            {
                for (int i = 0; i < 1000; i++)
                {
                    turf at = locate(-900 + 40 * (i % 40), -900 + 60 * (i / 40), 130 + i % 7 * 20);
                    obj thing = i % 5 == 0 ? Dm.@new<obj_structure_closet_crate>(at) : Dm.@new<obj_item_wrench>(at);
                    Waiting.NoSleep(thing.newtonian_move(i * 37 % 360, drift_force: 5f));
                }
            });
            Mean(80 * Second); // (they are all under way, and what was round them at the start is gone)
            double after = Enumerable.Range(0, 5).Min(_ => Mean(10 * Second)); // (the machine has other things to do as well)
            int tiles = In(w, () => MapView.OpenTurfs(w.World).Count()) - turfs;
            output.WriteLine($"a tick: {before:F3} ms before, {after:F3} ms with them; {tiles} tiles for them");
            Assert.InRange(tiles, 1000, 1100); // the tile each is on, and hardly any that it left
            Assert.True(after - before < 1, $"{before:F3} ms before, {after:F3} ms with them"); // (a build for debugging)
            Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
        }
    }
}
