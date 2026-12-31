using System.Globalization;
using System.Text;
using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Straight up and down through the levels of open space, at any speed and frame rate: whoever flies is drawn where the capsule is, for the flier and for who looks on, and so is
/// what they leave behind and what they throw.
/// </summary>
public class VerticalFlightGameplayTests(ITestOutputHelper output)
{
    private const int Second = OpenSpaceGameplayTests.Second, Levels = 600;

    [Theory]
    [InlineData("jet", 1f, 3)]
    [InlineData("jet", 3f, 3)]
    [InlineData("jet", 3f, 1)]
    [InlineData("jet", 4f, 3)]
    [InlineData("steady jet", 1f, 6)]
    [InlineData("fly", 3f, 3)]
    [InlineData("noclip", 3f, 3)]
    public void Up_and_down_one_is_drawn_where_the_capsule_is(string by, float speed, int framesPerTick)
    {
        using RealHeadlessWorld w = OpenSpaceGameplayTests.Station(1, Levels, 0.5f, framesPerTick);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: 2), q = w.Join("Watcher", inputBufferTarget: 2);
        mob_living_carbon_human me = Suited(w, p, 20, 11, 100, by);
        Suited(w, q, 22, 11, 120, "nothing");
        if (speed != 1f)
            w.Host.EnqueueConsoleLine(string.Create(CultureInfo.InvariantCulture, $"speed Flier {speed}"));
        w.Run(Second);
        double worst = 0, highest = 0, behind = 0, before = double.NaN, step = 0, puffs = 0;
        int trail = 0, looked = 0;
        var rows = new StringBuilder();
        w.AfterFrame = () =>
        {
            double capsule = Capsule(p), drawn = Drawn(p, p.Client.OwnEntity), seen = Drawn(q, p.Client.OwnEntity);
            MotionState at = w.ServerState(p);
            double server = at.Z + at.Height / 256.0;
            rows.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{w.Ticks,5} {p.Keys,-7} capsule {capsule:0.000} drawn {drawn:0.000} server {server:0.000} seen by the other {seen:0.000}"));
            Assert.Equal(at.Z, In(w, () => (int)me.z));
            (worst, highest) = (Math.Max(worst, Math.Abs(capsule - drawn)), Math.Max(highest, capsule));
            if (!double.IsNaN(seen)) // (farther off than one sees they are not there)
                (looked, behind) = (looked + 1, Math.Max(behind, Math.Abs(seen - server)));
            if (!double.IsNaN(seen - before))
                step = Math.Max(step, Math.Abs(seen - before));
            before = seen;
            foreach (ReplicaEntity puff in p.Client.Replica.Entities)
                if (puff.TypePath.StartsWith("/obj/effect/particle_effect/ion_trails", StringComparison.Ordinal))
                    (trail, puffs) = (trail + 1, Math.Max(puffs, Math.Abs(Drawn(p, puff.Id) - puff.State.Z)));
        };
        foreach ((MoveKeys keys, int ticks) in new[] { (MoveKeys.Up, 7 * Second), (MoveKeys.None, Second), (MoveKeys.Down, 9 * Second), (MoveKeys.None, Second) })
        {
            p.Keys = keys;
            w.Run(ticks);
        }
        double fastest = p.Session.Prediction.Params.TilesPerTick;
        output.WriteLine($"SUMMARY {by} x{speed} {framesPerTick * 20} fps: top {fastest * 20:0.00} levels/s, up to level {highest:0}; drawn {worst:0.000} from the capsule; for the other {behind:0.000} behind the server, {step:0.000} in a frame ({looked} frames); "
            + $"{trail} puffs drawn, at most {puffs:0.000} from their own level; {p.Counters.Corrections} corrections, {p.Counters.Mismatches} mismatches, {p.Counters.Snaps} snaps");
        output.WriteLine(rows.ToString());
        Assert.True(highest > 100 + 5 * fastest * Second, $"flew up to level {highest} only");
        Assert.InRange(worst, 0, 0.01);
        Assert.InRange(looked, 100, int.MaxValue);
        Assert.InRange(behind, 0, 5 * fastest + 0.1); // (one sees the others a few ticks late)
        Assert.InRange(step, 0, 1.5 * fastest / framesPerTick + 0.05); // and going on evenly
        Assert.InRange(p.Counters.Corrections, 0, 1); // (the start's move to that place)
        if (by.EndsWith("jet", StringComparison.Ordinal))
        {
            Assert.True(trail > 0, "the jetpack left no trail");
            Assert.InRange(puffs, 0, 2 + fastest);
        }
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    [Theory]
    [InlineData("jet")]
    [InlineData("steady jet")]
    public void Thrust_and_drift_are_alike_level_up_and_down(string by)
    {
        double[] level = Way(by, MoveKeys.Forward, MoveKeys.Back), up = Way(by, MoveKeys.Up, MoveKeys.Down), down = Way(by, MoveKeys.Down, MoveKeys.Up);
        output.WriteLine($"SUMMARY {by}: {level.Max():0.00} tiles forward, {up.Max():0.00} levels up, {-down.Min():0.00} down; at the end {level[^1]:0.00}, {up[^1]:0.00}, {-down[^1]:0.00}");
        Assert.True(level.Max() > 4, $"{level.Max()} tiles only");
        for (int i = 0; i < level.Length; i++)
        {
            Assert.InRange(up[i], level[i] - 0.02, level[i] + 0.02);
            Assert.InRange(-down[i], level[i] - 0.02, level[i] + 0.02);
        }
    }

    // How far from its start (tiles, levels) a body is at each tick: a second and a half with the one key, one without any, three with the other one.
    private static double[] Way(string by, MoveKeys there, MoveKeys back)
    {
        using RealHeadlessWorld w = OpenSpaceGameplayTests.Station(1, Levels, 0.5f);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: 2);
        Suited(w, p, 20, 11, 100, by);
        w.Run(Second);
        MotionState start = w.ServerState(p);
        var way = new List<double>();
        foreach ((MoveKeys keys, int ticks) in new[] { (there, 3 * Second / 2), (MoveKeys.None, Second), (back, 3 * Second) })
        {
            p.Keys = keys;
            w.Run(ticks, _ =>
            {
                MotionState now = w.ServerState(p);
                way.Add(there == MoveKeys.Forward ? (now.Y - start.Y) / 256.0 : now.Z - start.Z + (now.Height - start.Height) / 256.0);
            });
        }
        Assert.InRange(p.Counters.Corrections, 0, 1); // (the start's move to that place)
        return [.. way];
    }

    [Fact]
    public void Past_the_last_level_the_picture_goes_on_from_the_first_with_the_capsule()
    {
        using RealHeadlessWorld w = OpenSpaceGameplayTests.Station(1);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: 2), q = w.Join("Watcher", inputBufferTarget: 2);
        Suited(w, p, 20, 11, 10, "fly");
        Suited(w, q, 22, 11, 8, "nothing");
        w.Run(Second);
        const int levels = OpenSpaceGameplayTests.Highest - OpenSpaceGameplayTests.Lowest - 1; // (from the last level one comes to the second one, not to the first, which leads back)
        double top = p.Session.Prediction.Params.TilesPerTick, worst = 0, behind = 0, before = double.NaN;
        int wraps = 0;
        w.AfterFrame = () =>
        {
            double capsule = Capsule(p), seen = Drawn(q, p.Client.OwnEntity);
            MotionState at = w.ServerState(p);
            wraps += Math.Abs(capsule - before) > levels / 2.0 ? 1 : 0;
            before = capsule;
            worst = Math.Max(worst, Math.Abs(capsule - Drawn(p, p.Client.OwnEntity)));
            behind = Math.Max(behind, Math.Abs(Math.IEEERemainder(seen - at.Z - at.Height / 256.0, levels)));
        };
        foreach (MoveKeys keys in new[] { MoveKeys.Up, MoveKeys.Down })
        {
            p.Keys = keys;
            w.Run(5 * Second);
        }
        output.WriteLine($"SUMMARY {top * 20:0.00} levels/s, {wraps} times over the ends: drawn {worst:0.000} from the capsule, for the other {behind:0.000} behind the server");
        Assert.InRange(wraps, 2, 12);
        Assert.InRange(worst, 0, 0.01);
        Assert.InRange(behind, 0, 5 * top + 0.1);
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void What_one_throws_straight_up_or_down_is_drawn_on_its_way(int way)
    {
        using RealHeadlessWorld w = OpenSpaceGameplayTests.Station(1, Levels, 0.5f);
        RealHeadlessWorld.Player p = w.Join("Flier", inputBufferTarget: 2);
        mob_living_carbon_human me = Suited(w, p, 20, 11, 100, "nothing");
        var wrench = In(w, () => Dm.@new<obj_item_wrench>(me.loc));
        In(w, () => Waiting.NoSleep(me.put_in_active_hand(wrench)));
        w.Run(2 * Second);
        (float x, float y, int z) = p.Session.Prediction.RenderPosition();
        double east = (x - 0.5) * 2, north = (y - 0.5) * 2;
        ShotAim aim = PlaySession.AimOf(new PickRay(east, north, WorldScale.DefaultEyeHeight, z, 0.02, 0, way, 10));
        Assert.True(p.Session.Throw(new ClickTarget(TargetKind.Turf, 0, 20, 11, z + way, 16, 16), aim));
        var rows = new StringBuilder();
        double last = double.NaN, lastServer = 100, behind = 0, fastest = 0;
        int still = 0, stood = 0, looked = 0;
        w.AfterFrame = () =>
        {
            FlightArc arc = wrench.dm_flight;
            double server = arc.IsNone ? In(w, () => (double)wrench.z) : arc.Z + arc.At(w.World.Tick).Lift / FlightArc.PixelsPerTile * TileSpace.TileSize / TileSpace.LevelHeight, drawn = Drawn(p, wrench.dm_id);
            rows.AppendLine(string.Create(CultureInfo.InvariantCulture, $"{w.Ticks,5} server {server:0.000} drawn {drawn:0.000} {arc}"));
            fastest = Math.Max(fastest, Math.Abs(arc.VelocityAt(w.World.Tick).VLift) / FlightArc.PixelsPerTile * TileSpace.TileSize / TileSpace.LevelHeight);
            if (double.IsNaN(drawn)) // (out of sight by now)
                return;
            behind = Math.Max(behind, Math.Abs(server - drawn));
            still = drawn == last && Math.Abs(server - drawn) > 0.01 ? still + 1 : 0;
            (stood, last, lastServer, looked) = (Math.Max(stood, still), drawn, server, looked + 1);
        };
        w.Run(4 * Second);
        output.WriteLine($"SUMMARY thrown {(way > 0 ? "up" : "down")} at {fastest * 20:0.00} levels/s to level {lastServer:0.0}: drawn at most {behind:0.000} behind the server, for {stood} of {looked} frames without moving");
        output.WriteLine(rows.ToString());
        Assert.InRange((lastServer - 100) * way, 10, 100);
        Assert.InRange(looked, 60, int.MaxValue);
        Assert.InRange(behind, 0, 6 * fastest + 0.1);
        Assert.InRange(stood, 0, 15);
        Assert.True(w.World.RuntimeErrorCount == 0, w.Err.ToString());
    }

    private static double Capsule(RealHeadlessWorld.Player p)
    {
        (_, _, int z) = p.Session.Prediction.RenderPosition(out float height);
        return z + height / TileSpace.LevelHeight;
    }

    // How high (levels) a player's client draws something; not a number while it does not have it.
    private static double Drawn(RealHeadlessWorld.Player p, long id)
        => p.Client.Replica.TryGet(id, out ReplicaEntity it) && p.Session.Poses.TryGetPose(it, out RenderPose at) ? at.Z + at.Rise / TileSpace.LevelHeight : double.NaN;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    // A player in a space suit with a jetpack, whom space does no harm.
    internal static mob_living_carbon_human Suited(RealHeadlessWorld w, RealHeadlessWorld.Player p, int x, int y, int z, string by)
    {
        var me = (mob_living_carbon_human)w.MobOf(p);
        using (w.World.Enter())
        {
            foreach (string trait in new string[] { TRAIT_GODMODE, TRAIT_NOBREATH, TRAIT_RESISTCOLD, TRAIT_RESISTLOWPRESSURE })
                ADD_TRAIT(me, trait, "test");
            DevCommands.Outfit(me, "/datum/outfit/space");
            Waiting.Detach(me.forceMove(locate(x, y, z)));
            var jet = Assert.IsAssignableFrom<obj_item_tank_jetpack>(me.back);
            if (by.EndsWith("jet", StringComparison.Ordinal))
                Waiting.NoSleep(jet.cycle(me));
            if (by == "steady jet")
                Waiting.NoSleep(jet.ui_action_click(me, Dm.each<datum_action_item_action_jetpack_stabilization>(jet.actions).First()));
            Assert.Equal(by == "steady jet", Dm.truthy(jet.stabilize));
            if (by == "fly")
                DevCommands.Fly(me);
            if (by == "noclip")
                DevCommands.NoClip(me);
        }
        return me;
    }
}
