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
using static Anomaly.Server.Tests.Integration.BoxCollisionGameplayTests;

namespace Anomaly.Server.Tests.Integration;

/// <summary>Standing on things and pushing them against each other, through the real server with a client that predicts.</summary>
public class StandingGameplayTests(ITestOutputHelper output)
{
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void One_runs_over_a_bed_and_up_the_small_steps_without_a_jerk(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(latency, 7, 12);
        using (w)
        {
            RealHeadlessWorld.Player bob = w.Join("Bob");
            using (w.World.Enter())
            {
                Waiting.NoSleep(w.MobOf(bob).forceMove(locate(7, 8, 1)));
                Dm.@new<obj_structure_bed>(locate(9, 12, 1));
                Waiting.NoSleep(Dm.@new<obj_structure_steps>(locate(11, 12, 1)).setDir(EAST));
                Dm.@new<obj_structure_platform>(locate(12, 12, 1));
                Dm.@new<obj_structure_platform>(locate(13, 12, 1));
                Dm.@new<obj_structure_platform>(locate(14, 12, 1));
            }
            w.Run(2 * latency + 20);
            var own = new HeightGameplayTests.Watch(p, me.dm_id, "she");
            var other = new HeightGameplayTests.Watch(bob, me.dm_id, "Bob");
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            p.Yaw = -Math.PI / 2; // east
            p.Keys = MoveKeys.Forward;
            int bed = 0;
            for (int i = 0; i < 90; i++)
            {
                if (w.ServerState(p).X / 256.0 > 12.7)
                    p.Keys = MoveKeys.None;
                w.Run(1);
                MotionState at = w.ServerState(p);
                bed = at.TileX == 9 ? Math.Max(bed, at.Height) : bed;
                own.Look();
                other.Look();
            }
            output.WriteLine($"on the bed {bed}, then {w.ServerState(p).Height} at {w.ServerState(p).X / 256.0:0.00}; at most {own.Most:0.00} m a tick, for Bob {other.Most:0.00}");
            Assert.Equal(72, bed);
            Assert.Equal(96, w.ServerState(p).Height);
            Assert.InRange(own.Most, 0.01, 0.2);
            Assert.InRange(other.Most, 0.01, 0.2);
            SameOnBothSides(w, p, before);
        }
    }

    // How far the crate's side is from the chair's western one, in subunits; below 0 it stands in it.
    private static int Gap(RealHeadlessWorld w, atom_movable crate, atom_movable chair)
    {
        using World.Scope _ = w.World.Enter();
        ShapeIndex shapes = ShapeIndex.Of(w.World);
        Assert.True(shapes.TryGetLoose(crate.dm_id, out MotionState at, out MotionParams body));
        return shapes.Find(chair).Walk.Min(b => b.X0) + 128 - (at.X + body.Cargo.Box.East); // (the shapes' frame begins at the first tile's western edge)
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void A_crate_is_pushed_up_to_a_chair_and_no_farther(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = Scene(latency, 7, 12);
        using (w)
        {
            (obj_structure_closet_crate crate, obj_structure_chair chair) = (null, null);
            using (w.World.Enter())
            {
                crate = Dm.@new<obj_structure_closet_crate>(locate(9, 12, 1));
                chair = Dm.@new<obj_structure_chair>(locate(12, 12, 1));
            }
            w.Run(2 * latency + 20);
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            p.Yaw = -Math.PI / 2; // east
            p.Keys = MoveKeys.Forward;
            w.Run(80);
            int gap = Gap(w, crate, chair);
            float off = (LooseThing.At(w, crate).X - w.ServerState(p).X) / 256f;
            output.WriteLine($"crate at {LooseThing.At(w, crate).X / 256.0:0.00}, {gap} from the chair, she at {w.ServerState(p).X / 256.0:0.00}");
            Assert.InRange(gap, 0, 10);
            Assert.Equal(LooseThing.Contact(p, crate.dm_id, 1, 0), off, 1); // she stands against it
            Assert.Equal(12f, chair.x);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 10);
            SameOnBothSides(w, p, before);

            // nor is it pulled there: she walks through the chair and leaves it behind
            using (w.World.Enter())
            {
                Waiting.NoSleep(crate.forceMove(locate(10, 12, 1)));
                Waiting.NoSleep(me.forceMove(locate(11, 12, 1)));
                Waiting.NoSleep(me.start_pulling(crate));
                Assert.Same(crate, me.pulling);
            }
            w.Run(2 * latency + 20);
            before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            p.Keys = MoveKeys.Forward;
            w.Run(60);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 10);
            gap = Gap(w, crate, chair);
            output.WriteLine($"crate at {LooseThing.At(w, crate).X / 256.0:0.00}, {gap} from the chair, she at {w.ServerState(p).X / 256.0:0.00}");
            Assert.InRange(gap, 0, 10);
            Assert.True(me.x >= 13);
            Assert.Null(me.pulling);
            SameOnBothSides(w, p, before);
        }
    }
}
