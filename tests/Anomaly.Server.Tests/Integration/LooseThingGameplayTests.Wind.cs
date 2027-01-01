using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

// What the wind slides (DV2025): a client is told an arc, draws the thing along it, and its prediction collides with it where it is in each frame.
public partial class LooseThingGameplayTests
{
    // Keeps a wind along the rows y0 to y1 of the scene until SSair's next pass.
    private static void Blow(RealHeadlessWorld w, float dir, int y0, int y1)
    {
        using (w.World.Enter())
            for (int x = 6; x <= 14; x++)
                for (int y = y0; y <= y1; y++)
                    if (locate(x, y, 1) is turf_open t)
                    {
                        (t.pressure_difference, t.pressure_direction, t.airflow) = (200f, dir, AirWind.Toward((int)dir, 200f));
                        if (!Dm.@in(t, SSair.high_pressure_delta))
                            Dm.append(ref SSair.high_pressure_delta, t);
                    }
    }

    // How a client drew a thing, frame by frame, in metres.
    private sealed class Drawn
    {
        public readonly List<(float X, float Y, float Up)> Way = [];

        public Drawn(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom_movable thing)
            => w.AfterFrame += () =>
            {
                if (p.Session.Replica.TryGet(thing.dm_id, out ReplicaEntity e) && p.Session.Poses.TryGetPose(e, out RenderPose pose))
                    Way.Add((pose.X * 2, pose.Y * 2, (pose.Z - 1) * TileSpace.LevelHeight + pose.Rise));
            };

        // The steps along east, in metres a second.
        public List<float> East => [.. Way.Zip(Way.Skip(1), (a, b) => (b.X - a.X) * 60)];

        public string Numbers => string.Join(" ", East.Select(v => FormattableString.Invariant($"{v:F1}")));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void What_the_wind_slides_is_drawn_evenly_up_to_the_wall_and_costs_a_few_messages(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 9, 18); // (too far off for the prediction to have it)
        using (w)
        {
            using (w.World.Enter())
            {
                me.pressure_resistance = 1000;
                Waiting.NoSleep(locate(14, 9, 1).ChangeTurf(typeof(turf_closed_wall)));
            }
            var crate = Make<obj_structure_closet_crate>(w, 7, 9);
            w.Run(2 * latency + 20);
            var drawn = new Drawn(w, p, crate);
            Assert.True(p.Session.Replica.TryGet(crate.dm_id, out ReplicaEntity e));
            int arcs = 0;
            FlightArc last = e.State.Flight;
            for (int t = 0; t < 130; t++)
            {
                Blow(w, EAST, 9, 9);
                w.Run(1);
                arcs += e.State.Flight != last ? 1 : 0;
                last = e.State.Flight;
            }
            MotionState at = LooseThing.At(w, crate);
            output.WriteLine($"{latency * 50} ms: it lies at {at.X / 256f:F3}, {arcs} arcs; m/s: {drawn.Numbers}");
            Assert.Equal(14 * 256 - 128 - 64, at.X, 2.0); // its box is against the wall
            Assert.True(arcs is >= 2 and <= 5, $"{arcs} arcs");
            // it takes on the wind's speed (4 m/s) without a pause or a jump, and keeps it up to the wall
            Assert.True(drawn.East.Max() < 4.2, "faster than the wind");
            List<float> way = [.. drawn.East.SkipWhile(v => v < 0.05).TakeWhile(v => v > 0.05)];
            Assert.True(way.Zip(way.Skip(1).SkipLast(1), (a, b) => b - a).All(v => v is > -0.1f and < 0.4f), "it goes unevenly");
            Assert.DoesNotContain(drawn.East.SkipWhile(v => v < 0.05).SkipWhile(v => v > 0.05), v => Math.Abs(v) > 0.05);
            Assert.True(drawn.Way.Max(at => at.X) <= at.X / 128f + 0.03, "it is drawn in the wall");
            Assert.Equal(at.X / 128f, drawn.Way[^1].X, 2);
            Assert.Equal((at.X, at.Y), (e.State.PosX, e.State.PosY));
            Assert.Empty(BoxCollisionGameplayTests.Different(w, p.Session.Replica));
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }

    // He walks against it, behind it, across before it, or stands in its way.
    [Theory]
    [InlineData("against", 0)]
    [InlineData("against", 2)]
    [InlineData("against", 4)]
    [InlineData("behind", 0)]
    [InlineData("behind", 2)]
    [InlineData("behind", 4)]
    [InlineData("across", 0)]
    [InlineData("across", 2)]
    [InlineData("across", 4)]
    [InlineData("stands", 0)]
    [InlineData("stands", 2)]
    [InlineData("stands", 4)]
    public void Who_meets_what_the_wind_slides_foresees_it(string how, int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, how == "behind" ? 6 : 12, how == "across" ? 7 : 9);
        using (w)
        {
            using (w.World.Enter())
                me.pressure_resistance = 1000;
            var crate = Make<obj_structure_closet_crate>(w, how == "behind" ? 8 : 7, 9);
            w.Run(2 * latency + 20);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            var drawn = new Drawn(w, p, crate);
            var own = new List<(float X, float Y)>();
            float highest = 0f;
            w.AfterFrame += () =>
            {
                (float ox, float oy, _) = p.Session.Prediction.RenderPosition(out float height);
                own.Add((ox * 2, oy * 2));
                highest = Math.Max(highest, height);
            };
            var worst = new List<string>();
            p.Session.Prediction.Mispredicted += (was, now, tiles) => worst.Add($"tick {w.World.Tick}: {was.X / 256f:F3}, {was.Y / 256f:F3} is {now.X / 256f:F3}, {now.Y / 256f:F3}, off {tiles * 2:F2} m");
            for (int t = 0; t < 110; t++)
            {
                Blow(w, EAST, 9, 9);
                (p.Keys, p.Yaw) = how switch
                {
                    "against" when t is >= 15 and < 70 => (MoveKeys.Forward, Math.PI / 2),
                    "behind" when t is >= 15 and < 70 => (MoveKeys.Forward, -Math.PI / 2),
                    "across" when t is >= 30 and < 70 => (MoveKeys.Forward, 0),
                    _ => (MoveKeys.None, p.Yaw),
                };
                w.Run(1);
            }
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 40);
            MotionState at = LooseThing.At(w, crate), stands = w.ServerState(p);
            double steps = own.Zip(own.Skip(1), (a, b) => Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)) * 60).Max();
            output.WriteLine($"{how}, {latency * 50} ms: the crate at {at.X / 256f:F2}, {at.Y / 256f:F2}, he at {stands.X / 256f:F2}, {stands.Y / 256f:F2}; {p.Counters.Corrections - before.Corrections} corrections, "
                + $"{p.Counters.Mismatches - before.Mismatches} mismatches; the crate is drawn from {drawn.East.Min():F1} to {drawn.East.Max():F1} m/s, he at up to {steps:F1}, {highest:F2} m high\n{string.Join("\n", worst)}\n{drawn.Numbers}");
            Assert.Equal((stands.X, stands.Y), (p.Session.Prediction.Predicted.X, p.Session.Prediction.Predicted.Y));
            Assert.Equal((before.Corrections, before.Mismatches, before.Snaps), (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps));
            Assert.True(highest < 0.01, "the crate went under him");
            // the wind goes at 4 m/s and he at 6.7: it is drawn at his speed when he pushes it, and catches up from the server's word to the present without a jump before that; when the wind
            // ends, which he hears of late, it comes back a little
            Assert.InRange(drawn.East.Max(), 3.9, Math.Max(how == "behind" ? 7 : 0, 4.7 + 0.9 * latency));
            Assert.InRange(drawn.East.Min(), how switch { "against" => -7, "across" => -1.5, _ => -0.2 }, 0.0);
            if (how is "stands" or "behind")
                Assert.True(drawn.Way.Max(it => it.X) <= at.X / 128f + 0.03, "it is drawn beyond where it stops");
            Assert.Equal((at.X / 128f, at.Y / 128f), (drawn.Way[^1].X, drawn.Way[^1].Y), (a, b) => Math.Abs(a.Item1 - b.Item1) < 0.02 && Math.Abs(a.Item2 - b.Item2) < 0.02);
            Assert.Equal(0, w.World.RuntimeErrorCount);
            Assert.Empty(BoxCollisionGameplayTests.Different(w, p.Session.Replica));
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void Who_sits_on_what_the_wind_slides_goes_along_evenly(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 7, 9);
        using (w)
        {
            RealHeadlessWorld.Player o = w.Join("Watcher");
            var chair = Make<obj_structure_chair_office>(w, 7, 9);
            using (w.World.Enter())
            {
                Waiting.NoSleep(w.MobOf(o).forceMove(locate(9, 15, 1)));
                w.MobOf(o).pressure_resistance = 1000;
                Assert.True(truthy(Waiting.NoSleep(chair.buckle_mob(me, TRUE))));
            }
            w.Run(2 * latency + 20);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            Drawn his = new(w, p, chair), theirs = new(w, o, chair), him = new(w, o, me);
            var own = new List<float>();
            float apart = 0f;
            w.AfterFrame += () =>
            {
                own.Add(p.Session.Replica.TryGet(p.Client.OwnEntity, out ReplicaEntity body) && p.Session.Poses.TryGetPose(body, out RenderPose eye) ? eye.X * 2 : 0);
                apart = Math.Max(apart, his.Way.Count == 0 ? 0 : Math.Abs(his.Way[^1].X - own[^1]));
            };
            for (int t = 0; t < 100; t++)
            {
                Blow(w, EAST, 9, 9);
                w.Run(1);
            }
            List<float> ownSpeeds = [.. own.Zip(own.Skip(1), (a, b) => (b - a) * 60)];
            MotionState at = LooseThing.At(w, chair);
            output.WriteLine($"{latency * 50} ms: it is at {at.X / 256f:F2}, he at {w.ServerState(p).X / 256f:F2}; {p.Counters.Corrections - before.Corrections} corrections, {p.Counters.Mismatches - before.Mismatches} mismatches, "
                + $"{p.Counters.Carried} carried; the chair is drawn up to {apart:F2} m beside him; his own view goes at {ownSpeeds.Min():F1} to {ownSpeeds.Max():F1} m/s, he sees the chair at {his.East.Min():F1} to {his.East.Max():F1}, the watcher the chair at {theirs.East.Min():F1} to {theirs.East.Max():F1} and him at {him.East.Min():F1} to {him.East.Max():F1}\n"
                + $"own: {string.Join(" ", ownSpeeds.Select(v => FormattableString.Invariant($"{v:F1}")))}\nchair: {his.Numbers}");
            Assert.True(at.X > 10 * 256, "the wind did not take it");
            Assert.Equal((before.Corrections, before.Mismatches, before.Snaps), (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps));
            Assert.True(apart < 0.01, "he is not drawn on it");
            Assert.InRange(ownSpeeds.Min(), -0.05, 0.05);
            Assert.InRange(ownSpeeds.Max(), 3.9, 4.2);
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }
}
