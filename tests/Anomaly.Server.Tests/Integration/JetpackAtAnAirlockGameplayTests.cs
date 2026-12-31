using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Server.Tests.M3Maps.R4;
using Xunit.Abstractions;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>A player who flies by a jetpack into the shut outer doors of an airlock, where the station's weight begins, is seen where the server has them.</summary>
[Trait("Category", "Meta")]
public class JetpackAtAnAirlockGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    [MetaServerTheory]
    [InlineData(0)]
    [InlineData(2)]
    public void FlyingAlongTheShutDoorsIsPredicted(int latency)
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 22, TimeoutSteps = 20000, MinLatencySteps = latency, MaxLatencySteps = latency },
            MapJoinTests.MapConfig("metastation_tall", MetaServer.Folder()), strict: false);
        RealHeadlessWorld.Player p = w.Join("Assistant", inputBufferTarget: latency > 0 ? 2 : 1);
        var me = (mob_living_carbon_human)w.MobOf(p);
        ZeroGPredictionTests.SuitUp(w, p, me, out _, out long toggle, out long stabilizers);
        ZeroGPredictionTests.ClickScreen(p, toggle);
        var log = new CorrectionLog(p.Session.Replica);
        int wrong = 0, all = 0;
        p.Session.Prediction.Mispredicted += (predicted, actual, tiles) =>
        {
            if (wrong++ < 60 && log.Note(w.World.Tick, in predicted, in actual, tiles) is { } line)
                output.WriteLine("  " + line[..Math.Min(line.Length, 230)]);
        };
        foreach (bool steady in new[] { false, true })
        {
            if (steady)
                ZeroGPredictionTests.ClickScreen(p, stabilizers);
            foreach (int compass in new[] { 221, 250, 270, 300 })
            {
                using (w.World.Enter())
                    Waiting.NoSleep(me.forceMove(locate(197, 114, OpenSpace.GroundLevel(w.World))));
                p.Keys = MoveKeys.None;
                w.Run(Second, _ => p.Session.CameraFrame(RealHeadlessWorld.TickSeconds));
                wrong = 0;
                p.Yaw = -compass * Math.PI / 180;
                p.Keys = MoveKeys.Forward;
                w.Run(3 * Second, _ => p.Session.CameraFrame(RealHeadlessWorld.TickSeconds));
                p.Keys = MoveKeys.None;
                all += wrong;
                MotionState s = w.ServerState(p);
                output.WriteLine($"{latency * 50} ms, stabilizers {steady}, {compass}: {wrong} corrections, ends at ({s.X / 256.0:0.00}, {s.Y / 256.0:0.00}, {s.Z}) {s.Driver}");
            }
        }
        Assert.Equal(0, all);
    }
}
