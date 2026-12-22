using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.Tg.M2Locomotion.T2;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Silicons;

/// <summary>
/// An AI's own core never walks. tg's client/Move hands a held key of an AI to its eye (mob_movement.dm isAI branch)
/// and returns before the mob moves, so the core's next parameters must say it cannot move: the client's predictor (MotionPredictor)
/// walks a body only while its parameters say it can.
/// </summary>
public class AiCoreStaysTests
{
    private static readonly ushort East = T2Room.Yaw(EAST);

    [Fact]
    public void AnAIsCoreReportsItCannotMoveAndAHeldKeyStepsNothing()
    {
        var r = new T2Room(9001);
        r.In(() =>
        {
            // tg's shipped config allows the AI job (ALLOW_AI); the toy room's defaults do not, and the AI's login needs its job
            Waiting.NoSleep(config.Set(typeof(datum_config_entry_flag_allow_ai), TRUE));
            SSjob.setup_occupations();
        });
        mob_living_carbon_human bob = r.Join(4, 4, "Bob", name: "bob");
        mob_living_carbon_human alice = r.Join(8, 8, "Alice", name: "alice");
        mob_living_silicon_ai ai = null;
        r.In(() =>
        {
            // tg's admin Make AI where Alice stands (AIize(client, move = FALSE)): her client is the AI's
            Waiting.Detach(alice.AIize(alice.client, FALSE));
            ai = Dm.each<mob_living_silicon_ai>(GLOB.ai_list).Single();
        });
        r.Command(() => LocomotionSeam.Register(ai));
        r.Step(2);
        Assert.True(r.In(() => LocomotionSeam.IsRegistered(ai)));
        Assert.True(r.In(() => ai.loc is turf));

        // a player's body is not held back by the preview: the control for the AI's answer below
        Assert.True(r.Params(bob).CanMove);

        // idle: the AI's core cannot move, so the client's prediction must not walk it
        Assert.False(r.Params(ai).CanMove, "an AI's own core can never move (client/Move's isAI branch)");

        // a held key leaves the core where it is (the eye's flight is checked by the gameplay test)
        double x0 = r.State(ai).X;
        r.Go(ai, 127, 0, East, 10);
        Assert.False(r.Params(ai).CanMove);
        Assert.Equal(x0, r.State(ai).X);
        r.AssertNoRuntimes();
    }
}
