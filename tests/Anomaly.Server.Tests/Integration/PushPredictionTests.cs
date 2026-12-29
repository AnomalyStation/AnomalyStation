using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Xunit.Abstractions;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// Pushing, in PullPredictionTests' rig: the player walks north against a loose thing and takes it along. The client moves both by the same step as the server
/// (MotionStep.StepPushing), so the pusher is never corrected and the pushed thing is seen moving at once, however slow the network is.
/// </summary>
public class PushPredictionTests
{
    private readonly ITestOutputHelper _output;

    public PushPredictionTests(ITestOutputHelper output) => _output = output;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    public void PushingACrateCostsThePusherNoCorrection(int latencySteps)
        => Push(latencySteps, at => Dm.@new<obj_structure_closet_crate>(at), least: 3f);

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void PushingACanisterCostsThePusherNoCorrection(int latencySteps)
        => Push(latencySteps, at => Dm.@new<obj_machinery_portable_atmospherics_canister>(at), least: 3f);

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void PushingAHeavyLockerCostsThePusherNoCorrection(int latencySteps)
        => Push(latencySteps, at => Dm.@new<obj_structure_closet>(at), least: 1.5f);

    // what is bolted down is no loose thing: the client walks into it as into a wall
    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public void AnAnchoredCrateStays(int latencySteps)
        => Push(latencySteps, at =>
        {
            var crate = Dm.@new<obj_structure_closet_crate>(at);
            Waiting.NoSleep(crate.set_anchored(1));
            return crate;
        }, least: 0f);

    private void Push(int latencySteps, Func<turf, atom_movable> make, float least)
    {
        var net = new LoopbackOptions { Seed = 5, TimeoutSteps = 400, MinLatencySteps = latencySteps, MaxLatencySteps = latencySteps };
        using var w = new RealHeadlessWorld(net, new ServerConfig { Seed = 7, RoomWidth = 32, RoomHeight = 32, Console = false, StatusEveryTicks = 100000, MoveSpeedScale = 1f });
        RealHeadlessWorld.Player p = w.Join("Pusher", inputBufferTarget: latencySteps > 0 ? 2 : 1);
        mob_living me = w.MobOf(p);
        (int x, int y) = In(w, () =>
        {
            bool Open(int cx, int cy) => Builtins.locate(cx, cy, 1) is turf_open_indestructible t && !Dm.each_cast<atom>(t.contents).Any(a => Dm.truthy(a.density));
            for (int cy = 2; cy + 10 <= (int)Dm.world.maxy; cy++)
                for (int cx = 2; cx < (int)Dm.world.maxx; cx++)
                    if (Enumerable.Range(0, 10).All(dy => Open(cx, cy + dy)))
                        return (cx, cy);
            throw new InvalidOperationException("no open 1 x 10 floor");
        });
        using (w.World.Enter())
            Waiting.NoSleep(me.forceMove(Builtins.locate(x, y, 1)));
        atom_movable thing = In(w, () => make((turf)Builtins.locate(x, y + 1, 1)));
        w.Run(20);
        long corrections = p.Counters.Corrections, snaps = p.Counters.Snaps;
        p.Yaw = 0;
        p.Keys = MoveKeys.Forward;
        float maxError = 0;
        int ahead = 0;
        w.Run(30, _ =>
        {
            maxError = Math.Max(maxError, p.Session.Prediction.TryGetLastReconciliation(out Reconciliation r) ? r.ErrorTiles : 0);
            if (p.Session.Replica.TryGetTaken(thing.dm_id, out MotionState taken) && p.Session.Replica.TryGet(thing.dm_id, out ReplicaEntity e))
                ahead = Math.Max(ahead, taken.Y - e.State.PosY);
        });
        p.Keys = MoveKeys.None;
        w.Run(80); // (the server gives a thing back that nobody took along for two seconds)
        MotionState there = LooseThing.At(w, thing), here = w.ServerState(p);
        float went = MotionMath.ToTiles(there.Y) - (y + 1);
        long c = p.Counters.Corrections - corrections, s = p.Counters.Snaps - snaps;
        _output.WriteLine($"{latencySteps * 50} ms: {thing.GetType().Name} went {went:0.00} tiles; corrections {c}, snaps {s}, max error {maxError:0.000}, seen {ahead} subunits ahead of the server's word");
        Assert.Equal((0L, 0L, 0f), (c, s, maxError)); // the push and the steps after it were predicted
        Assert.False(p.Session.Replica.HasGuesses);
        Assert.Equal((here.X, here.Y), (p.Session.Prediction.Predicted.X, p.Session.Prediction.Predicted.Y));
        if (least > 0)
        {
            Assert.True(went >= least, "it was pushed");
            Assert.True(ahead > 0, "it did not move before the server said so");
            Assert.Equal(LooseThing.Contact(p, thing.dm_id, 0, 1), MotionMath.ToTiles(there.Y - here.Y), 1); // he stands against it
        }
        else
        {
            Assert.Equal((0f, 0), (went, ahead));
            Assert.Equal(y, In(w, () => (int)Dm.num(me.y)));
        }
        // it stays where he left it, on both sides
        Assert.Empty(p.Session.Replica.Taken);
        Assert.True(p.Session.Replica.TryGet(thing.dm_id, out ReplicaEntity seen));
        Assert.Equal((there.X, there.Y), (seen.State.PosX, seen.State.PosY));
        Assert.Equal(0, w.World.RuntimeErrorCount);
    }
}
