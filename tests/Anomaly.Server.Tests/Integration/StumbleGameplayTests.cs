using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Xunit.Abstractions;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// DV1710 through the real server and headless clients: a drug's random step makes Bob stumble half a tile to one side over half a second,
/// which his own client receives and predicts (no snap) and leans his view into; space drugs in his blood make him stumble on their own.
/// </summary>
public class StumbleGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    [Fact]
    public void A_stumble_pushes_Bob_aside_smoothly_and_his_client_predicts_it()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 1710, TimeoutSteps = 40000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player bob = w.Join("Bob");
        var bobMob = (mob_living_carbon_human)w.MobOf(bob);
        w.Run(Second);
        MotionState before = bob.Session.Replica.Own.Motion;
        long snaps = bob.Session.Prediction.Counters.Snaps;

        using (w.World.Enter())
            Assert.True(Dm.truthy(Waiting.NoSleep(LocomotionSeam.Stumble(bobMob))));
        bool seen = false;
        float lean = 0f;
        for (int t = 0; t < 2 * Second; t++)
        {
            w.Run(1);
            Lurch lurch = bob.Session.Replica.Own.Motion.Lurch;
            seen |= lurch.Active;
            lean = Math.Max(lean, Math.Abs(CameraLayer.StumbleLean(lurch, bob.Session.Replica.Own.Motion.Yaw)));
        }
        MotionState after = bob.Session.Replica.Own.Motion;
        float dx = MotionMath.ToTiles(after.X - before.X), dy = MotionMath.ToTiles(after.Y - before.Y);
        float moved = MathF.Sqrt(dx * dx + dy * dy);
        output.WriteLine($"moved {moved} tiles, lean {lean}, snaps {bob.Session.Prediction.Counters.Snaps - snaps}");
        Assert.True(seen, "Bob's client got the stumble");
        Assert.InRange(moved, 0.3f, 0.55f);
        Assert.True(lean > 0.5f, "Bob's view leans into it");
        Assert.Equal(snaps, bob.Session.Prediction.Counters.Snaps);
        Assert.False(alice.Session.Replica.Own.Motion.Lurch.Active);

        // space drugs: tg's 5% a second of a step, each a stumble now
        alice.Session.DevCommand("reagent Bob /datum/reagent/drug/space_drugs 30");
        int stumbles = 0;
        bool was = false;
        for (int t = 0; t < 60 * Second; t++)
        {
            w.Run(1);
            bool now = bob.Session.Replica.Own.Motion.Lurch.Active;
            if (now && !was)
                stumbles++;
            was = now;
        }
        output.WriteLine($"{stumbles} stumbles in a minute of space drugs");
        Assert.True(stumbles > 0, "space drugs make Bob stumble");
        Assert.Equal(snaps, bob.Session.Prediction.Counters.Snaps);
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
