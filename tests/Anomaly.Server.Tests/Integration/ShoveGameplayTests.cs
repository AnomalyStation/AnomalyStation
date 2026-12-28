using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Server.Tests.Integration.BoxCollisionGameplayTests;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV2013 through the real server and headless clients: Alice shoves Bob, whose body slides off by its own step, in the open, against a wall, over an open locker and over the edge of a level;
/// his client predicts it, and neither of them sees him jump.
/// </summary>
public class ShoveGameplayTests(ITestOutputHelper output)
{
    /// <summary>What Alice does and what the two see for some ticks: how far Bob went, how far his picture moved in one tick at the most in his own view and in hers.</summary>
    private (double Went, double OwnStep, double SeenStep) Shove(RealHeadlessWorld w, RealHeadlessWorld.Player alice, RealHeadlessWorld.Player bob, mob_living bobMob, int ticks)
    {
        (double X, double Y) Seen(RealHeadlessWorld.Player who)
        {
            RenderPose pose = default;
            Assert.True(who.Client.Replica.TryGet(bobMob.dm_id, out ReplicaEntity e) && who.Session.Poses.TryGetPose(e, out pose), who.Name + " sees no Bob");
            return (pose.X, pose.Y);
        }
        double Between((double X, double Y) a, (double X, double Y) b) => 2 * Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        MotionState from = w.ServerState(bob);
        (double, double) own = Seen(bob), seen = Seen(alice);
        double ownStep = 0, seenStep = 0;
        Assert.True(alice.Session.Click(bobMob.dm_id, ClickButton.Right, ClickModifiers.None));
        for (int i = 0; i < ticks; i++)
        {
            w.Run(1);
            (double, double) ownNow = Seen(bob), seenNow = Seen(alice);
            ownStep = Math.Max(ownStep, Between(own, ownNow));
            seenStep = Math.Max(seenStep, Between(seen, seenNow));
            (own, seen) = (ownNow, seenNow);
        }
        MotionState to = w.ServerState(bob);
        double went = Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Y - from.Y, 2)) / 128;
        output.WriteLine($"went {went:F2} m; at most {ownStep:F2} m a tick for himself, {seenStep:F2} for her");
        return (went, ownStep, seenStep);
    }

    // Alice on (8, 12), Bob on the tile east of her.
    private static (RealHeadlessWorld W, RealHeadlessWorld.Player Alice, RealHeadlessWorld.Player Bob, mob_living_carbon_human BobMob) Two(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player alice, _) = Scene(latency, 8, 12);
        RealHeadlessWorld.Player bob = w.Join("Bob", inputBufferTarget: latency > 0 ? 2 : 1);
        var bobMob = (mob_living_carbon_human)w.MobOf(bob);
        using (w.World.Enter())
            Waiting.NoSleep(bobMob.forceMove(locate(9, 12, 1)));
        w.Run(2 * latency + 20);
        return (w, alice, bob, bobMob);
    }

    private static bool Down(RealHeadlessWorld w, mob_living who)
    {
        using (w.World.Enter())
            return truthy(who.IsKnockdown());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void InTheOpenHeSlidesTwoMetresAndMayWalkMeanwhile(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player alice, RealHeadlessWorld.Player bob, mob_living_carbon_human bobMob) = Two(latency);
        using (w)
        {
            var before = (bob.Counters.Corrections, bob.Counters.Mismatches, bob.Counters.Snaps);
            var (went, ownStep, seenStep) = Shove(w, alice, bob, bobMob, 20 + 4 * latency);
            Assert.InRange(went, 1.98, 2.02);
            Assert.InRange(ownStep, 0.1, 0.6);
            Assert.InRange(seenStep, 0.1, 0.5);
            Assert.False(Down(w, bobMob));
            SameOnBothSides(w, bob, before);

            // the second time he runs north, across it: he gets both ways
            using (w.World.Enter())
            {
                GlobalProcs.ADD_TRAIT(bobMob, Defines.TRAIT_NO_STAGGER, "test"); // (a change of his speed is a correction of its own)
                bobMob.remove_status_effect(typeof(datum_status_effect_staggered));
                Waiting.NoSleep(bobMob.forceMove(locate(9, 12, 1)));
            }
            w.Run(20 + 2 * latency); // (and her hand is ready again)
            before = (bob.Counters.Corrections, bob.Counters.Mismatches, bob.Counters.Snaps);
            bob.Yaw = 0;
            bob.Keys = MoveKeys.Forward;
            MotionState from = w.ServerState(bob);
            Shove(w, alice, bob, bobMob, 16 + 2 * latency);
            bob.Keys = MoveKeys.None;
            w.Run(20 + 2 * latency);
            MotionState to = w.ServerState(bob);
            Assert.InRange(to.X - from.X, 180, 256); // (she stood where he had begun: a little askew)
            Assert.InRange(to.Y - from.Y, 500, 1500);
            SameOnBothSides(w, bob, before);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void AgainstAWallHeGoesUpToItAndFalls(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player alice, RealHeadlessWorld.Player bob, mob_living_carbon_human bobMob) = Two(latency);
        using (w)
        {
            using (w.World.Enter())
                Waiting.NoSleep(locate(10, 12, 1).ChangeTurf(typeof(turf_closed_wall), flags: Defines.CHANGETURF_NO_AREA_CHANGE));
            w.Run(10 + 2 * latency);
            var before = (bob.Counters.Corrections, bob.Counters.Mismatches, bob.Counters.Snaps);
            var (went, ownStep, _) = Shove(w, alice, bob, bobMob, 20 + 4 * latency);
            Assert.True(Down(w, bobMob));
            Assert.Equal(83 / 128.0, went, 2); // from the middle of his tile until he touches it
            Assert.InRange(ownStep, 0.05, 0.4);
            SameOnBothSides(w, bob, before);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void OverAnOpenLockerHeIsShutIn(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player alice, RealHeadlessWorld.Player bob, mob_living_carbon_human bobMob) = Two(latency);
        using (w)
        {
            obj_structure_closet locker;
            using (w.World.Enter())
            {
                locker = Dm.@new<obj_structure_closet>(locate(10, 12, 1));
                Waiting.NoSleep(locker.open());
            }
            w.Run(10 + 2 * latency);
            long snaps = bob.Counters.Snaps;
            Assert.True(alice.Session.Click(bobMob.dm_id, ClickButton.Right, ClickModifiers.None));
            w.Run(20 + 2 * latency);
            using (w.World.Enter())
            {
                Assert.Same(locker, bobMob.loc);
                Assert.False(truthy(locker.opened));
            }
            Assert.Equal(snaps, bob.Counters.Snaps);
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void OverTheEdgeOfALevelHeFallsAndIsHurt(int latency)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 2013, TimeoutSteps = 800, MinLatencySteps = latency, MaxLatencySteps = latency },
            MapJoinTests.MapConfig("multiz", MultiZGameplayTests.Fixture()), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice", inputBufferTarget: latency > 0 ? 2 : 1), bob = w.Join("Bob", inputBufferTarget: latency > 0 ? 2 : 1);
        var bobMob = (mob_living_carbon_human)w.MobOf(bob);
        using (w.World.Enter())
        {
            // the room of three by three on the upper level: Alice, Bob, and the hole beside him
            Waiting.NoSleep(locate(3, 3, 2).ChangeTurf(typeof(turf_open_floor_iron), flags: Defines.CHANGETURF_NO_AREA_CHANGE));
            Waiting.NoSleep(locate(4, 3, 2).ChangeTurf(typeof(turf_open_openspace), flags: Defines.CHANGETURF_NO_AREA_CHANGE));
            Waiting.NoSleep(w.MobOf(alice).forceMove(locate(2, 3, 2)));
            Waiting.NoSleep(bobMob.forceMove(locate(3, 3, 2)));
        }
        w.Run(20 + 2 * latency);
        float brute = Brute();
        long snaps = bob.Counters.Snaps, corrections = bob.Counters.Corrections;
        Assert.Equal(2, w.ServerState(bob).Z);
        var height = new HeightGameplayTests.Watch(bob, bobMob.dm_id, "Bob");
        height.Look();
        Assert.True(alice.Session.Click(bobMob.dm_id, ClickButton.Right, ClickModifiers.None));
        int air = 0, hurtInTheAir = 0;
        for (int i = 0; i < 40 + 4 * latency; i++)
        {
            w.Run(1);
            if (w.ServerState(bob).VelH != 0)
            {
                air++;
                hurtInTheAir += Brute() > brute ? 1 : 0;
            }
            height.Look();
        }
        MotionState end = w.ServerState(bob);
        output.WriteLine($"{air} ticks in the air, hurt by {Brute() - brute}, his view went at most {height.Most:F2} m a tick, {bob.Counters.Corrections - corrections} corrections");
        Assert.Equal((1, 0), (end.Z, end.Height));
        Assert.InRange(end.X / 256.0, 3.9, 4.1);
        Assert.InRange(air, 12, 14);
        Assert.Equal(0, hurtInTheAir);
        Assert.True(Brute() > brute, "the fall did not hurt");
        Assert.True(Down(w, bobMob));
        Assert.InRange(height.Most, 0.1, 0.5);
        Assert.Equal(snaps, bob.Counters.Snaps);
        Assert.InRange(bob.Counters.Corrections - corrections, 0, 1); // the knockdown of the landing
        Assert.Equal((end.X, end.Y), (bob.Session.Prediction.Predicted.X, bob.Session.Prediction.Predicted.Y));

        float Brute()
        {
            using (w.World.Enter())
                return Dm.num(bobMob.get_brute_loss());
        }
    }
}
