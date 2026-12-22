using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Xunit.Abstractions;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// An AI's own core stays on its tile while its player holds a move key: the key flies the AI's eye instead (tg's client/Move isAI
/// branch). Through the real server and a headless client: Alice is made the AI where she stands; her client's prediction of her core
/// does not move while she holds forward, and the eye flies. The orbit's free look turns a left or right key into a forward wish
/// (GameScene's FreeLookMove), so forward is the input the prediction gets for those keys.
/// </summary>
public class AiCoreStaysGameplayTests(ITestOutputHelper output)
{
    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }

    private static void Do(RealHeadlessWorld w, Action a)
    {
        using (w.World.Enter())
            a();
    }

    [Fact]
    public void AnAIHoldingAMoveKeyKeepsItsCoreOnItsTileAndFliesItsEye()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 9090, TimeoutSteps = 20000 });
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var human = (mob_living_carbon_human)w.MobOf(alice);
        w.Run(10);
        int bootRuntimes = w.World.RuntimeErrorCount;
        Do(w, () =>
        {
            (get_area(locate(10, 10, 1)) as area).requires_power = FALSE; // the room has no APC
            Waiting.NoSleep(human.forceMove(locate(6, 6, 1)));
        });
        w.Run(Second);
        // tg's admin Make AI, where she stands
        Do(w, () => Waiting.Detach(human.AIize(human.client, FALSE)));
        w.Run(2 * Second);
        var ai = w.MobOf(alice) as mob_living_silicon_ai;
        Assert.NotNull(ai);

        // the core and the eye before any key: the prediction agrees with the server
        MotionState core = w.ServerState(alice);
        MotionState predicted = alice.Session.Prediction.Predicted;
        Assert.Equal((core.X, core.Y), (predicted.X, predicted.Y));
        (int eyeX, int eyeY) = In(w, () => ((int)ai.eyeobj.x, (int)ai.eyeobj.y));

        // hold forward for two seconds; the prediction must not move the core on any tick
        alice.Keys = MoveKeys.Forward;
        int predictedMoves = 0;
        w.Run(2 * Second, _ =>
        {
            MotionState p = alice.Session.Prediction.Predicted;
            if ((p.X, p.Y, p.TileX, p.TileY) != (core.X, core.Y, core.TileX, core.TileY))
                predictedMoves++;
        });
        alice.Keys = MoveKeys.None;
        output.WriteLine($"core X {core.X} Y {core.Y}; predicted ticks off the core {predictedMoves}");

        MotionState after = w.ServerState(alice);
        Assert.Equal(0, predictedMoves);
        Assert.Equal((core.X, core.Y), (after.X, after.Y));
        (int eyeEndX, int eyeEndY) = In(w, () => ((int)ai.eyeobj.x, (int)ai.eyeobj.y));
        Assert.True((eyeEndX, eyeEndY) != (eyeX, eyeY), "the held key flies the eye");
        Assert.Equal(bootRuntimes, w.World.RuntimeErrorCount);
    }
}
