using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Protocol;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Server.Tests.Integration.BoxCollisionGameplayTests;
using static Anomaly.Server.Tests.Integration.DragGestureGameplayTests;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// How high bodies are, through the real server (docs/ai/specs/real-3d-bodies.md, part B): what the one who climbs predicts, and what another player sees. The stairs and the falls between
/// levels are in <see cref="MultiZGameplayTests"/> and <see cref="FallImpactGameplayTests"/>.
/// </summary>
public class HeightGameplayTests(ITestOutputHelper output)
{
    /// <summary>How high a player sees a body, in metres over the floor of level 0; checks on every look that it did not jump since the last.</summary>
    internal sealed class Watch(RealHeadlessWorld.Player who, long body, string name)
    {
        private double _last = double.NaN;

        /// <summary>How much it went up or down between two looks at the most.</summary>
        public double Most { get; private set; }

        public double Look()
        {
            RenderPose pose = default;
            Assert.True(who.Client.Replica.TryGet(body, out ReplicaEntity e) && who.Session.Poses.TryGetPose(e, out pose) && pose.OnFeet, name + " sees no body");
            double high = pose.Z * TileSpace.LevelHeight + pose.Rise;
            Most = double.IsNaN(_last) ? 0 : Math.Max(Most, Math.Abs(high - _last));
            return _last = high;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void One_climbs_a_crate_steps_up_to_the_table_beside_it_and_runs_off_the_edge(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(latency, 7, 12);
        using (w)
        {
            RealHeadlessWorld.Player bob = w.Join("Bob");
            obj_structure_closet_crate crate;
            using (w.World.Enter())
            {
                Waiting.NoSleep(w.MobOf(bob).forceMove(locate(7, 8, 1)));
                Dm.@new<obj_structure_table>(locate(9, 12, 1));
                crate = Dm.@new<obj_structure_closet_crate>(locate(8, 12, 1));
            }
            w.Run(2 * latency + 20);
            var own = new Watch(p, me.dm_id, "she");
            var other = new Watch(bob, me.dm_id, "Bob");
            double floor = own.Look();
            Assert.Equal(floor, other.Look(), 3);

            // onto the crate: she is lifted to its lid in 0.2 s; her own view catches up with the server's move in half of that
            p.Yaw = -Math.PI / 2; // east
            Assert.True(p.Session.Drop(new DragRelease(Entity(me.dm_id), Entity(crate.dm_id), ClickButton.Left, ClickModifiers.None, 255)));
            for (int i = 0; i < 80; i++)
            {
                w.Run(1);
                own.Look();
                other.Look();
            }
            int lid = w.ServerState(p).Height;
            Assert.InRange(lid, 70, 90); // 0.63 m
            Assert.Equal(floor + lid / 128.0, own.Look(), 3);
            Assert.Equal(floor + lid / 128.0, other.Look(), 3);
            using (w.World.Enter())
                Assert.Equal((0f, 0f), (me.pixel_y, me.pixel_z)); // (tg draws who is elevated higher than he stands; this body stands there)
            output.WriteLine($"onto the crate: at most {own.Most:F2} m a tick, for Bob {other.Most:F2}");
            Assert.InRange(own.Most, 0.01, 0.5);
            Assert.InRange(other.Most, 0.01, 0.2);

            // up to the table, no more than a step higher, and off its far edge: down by gravity in 0.43 s, wherever her speed takes her
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            p.Keys = MoveKeys.Forward;
            int top = 0, air = 0;
            double highest = 0;
            own = new Watch(p, me.dm_id, "she");
            other = new Watch(bob, me.dm_id, "Bob");
            for (int i = 0; i < 60; i++)
            {
                w.Run(1);
                MotionState s = w.ServerState(p);
                top = Math.Max(top, s.Height);
                air += s.VelH != 0 ? 1 : 0;
                if (air > 0)
                    p.Keys = MoveKeys.None;
                highest = Math.Max(highest, own.Look());
                other.Look();
            }
            output.WriteLine($"table {top}, {air} ticks in the air, landed at {w.ServerState(p).X / 256.0:F2}; at most {own.Most:F2} m a tick, for Bob {other.Most:F2}");
            Assert.InRange(top, lid + 1, lid + MotionStep.StepUp);
            Assert.Equal(floor + top / 128.0, highest, 2);
            Assert.InRange(air, 7, 9);
            Assert.InRange(w.ServerState(p).X / 256.0, 10.5, 11.5); // 1.3 tiles past the edge
            Assert.Equal(0, w.ServerState(p).Height);
            Assert.Equal(floor, own.Look(), 3);
            Assert.Equal(floor, other.Look(), 3);
            Assert.InRange(own.Most, 0.01, 0.25);
            Assert.InRange(other.Most, 0.01, 0.25);
            SameOnBothSides(w, p, before);
        }
    }
}
