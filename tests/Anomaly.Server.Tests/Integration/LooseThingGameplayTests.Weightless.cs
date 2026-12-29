using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

public partial class LooseThingGameplayTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Without_gravity_what_one_drags_is_nothing_to_push_off(int latency)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 10, 9);
        using (w)
        {
            var crate = Make<obj_structure_closet_crate>(w, 9, 9);
            using (w.World.Enter())
            {
                foreach (area place in Dm.each<area>(GLOB.areas))
                    place.default_gravity = 0f;
                ADD_TRAIT(me, TRAIT_RESISTCOLD, "test");
                ADD_TRAIT(me, TRAIT_RESISTLOWPRESSURE, "test");
                for (int x = 1; x <= 24; x++)
                    for (int y = 1; y <= 24; y++)
                        if (locate(x, y, 1) is turf_open floor)
                            floor.air = SSair.parse_gas_string(AIRLESS_ATMOS) as datum_gas_mixture;
            }
            w.Run(2 * latency + 20);
            Assert.True(p.Session.Click(crate.dm_id, ClickButton.Left, ClickModifiers.Ctrl));
            w.Run(2 * latency + 10);
            Assert.Equal(crate.dm_id, p.Session.Prediction.Params.Pulling);

            // in the middle of the room, with the crate alone in reach, the keys get one nowhere
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            MotionState at = w.ServerState(p);
            foreach (double yaw in new[] { -Math.PI / 2, Math.PI / 2, 0 }) // away from it, toward it, past it
            {
                (p.Yaw, p.Keys) = (yaw, MoveKeys.Forward);
                w.Run(20);
            }
            BoxCollisionGameplayTests.SameOnBothSides(w, p, before);
            Assert.Equal((at.X, at.Y), (w.ServerState(p).X, w.ServerState(p).Y));

            // adrift with it, it does not stop one either
            p.Keys = MoveKeys.None;
            In(w, () => Waiting.NoSleep(me.newtonian_move(90f, instant: Dm.TRUE)));
            w.Run(2 * latency + 5); // (the push is the server's: the client learns of it)
            before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            w.Run(10);
            p.Keys = MoveKeys.Forward;
            w.Run(10);
            Assert.Equal(before, (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps));
            Assert.True(w.ServerState(p).X > at.X + 2 * MotionMath.SubunitsPerTile, "it floats on");
        }
    }
}
