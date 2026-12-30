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

            // in mid-air, with the crate alone in reach, the keys get one nowhere (off the floor one could kick oneself)
            p.Keys = MoveKeys.Up;
            for (int i = 0; i < 20 && w.ServerState(p).Height <= MotionStep.DriftTouch; i++)
                w.Run(1);
            p.Keys = MoveKeys.None;
            In(w, () => { me.drift_handler.glide_to_halt(0); return 0; });
            w.Run(2 * latency + 10);
            Assert.InRange(w.ServerState(p).Height, MotionStep.DriftTouch + 1, MotionMath.SubunitsPerTile - MotionStep.BodyHeight - MotionStep.DriftTouch - 1);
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

    // The map that every client has whole tells only what is fixed: what moves about loose is no news of any tile. It is something to push off and in the way all the same.
    [Fact]
    public void A_loose_crate_changes_no_tile_of_the_map_wherever_it_goes()
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(0, 10, 9);
        using (w)
        {
            ReplicaWorld map = p.Session.Replica;
            bool Held(int x, int y) => map.CollisionView.IsHandhold(x, y, 1);
            Assert.False(Held(12, 9));
            var told = new List<(int, int, int)>();
            map.CellsChanged += told.AddRange;
            var crate = Make<obj_structure_closet_crate>(w, 12, 9);
            w.Run(5);
            Assert.Equal((false, true, true), (map.IsSolid(12, 9, 1), map.HasLoose(12, 9, 1), Held(12, 9)));
            Assert.False(map.HasLoose(12, 9, 1, besides: crate.dm_id));
            for (int x = 13; x <= 15; x++)
            {
                In(w, () => Waiting.NoSleep(crate.Move(locate(x, 9, 1), Dm.EAST)));
                w.Run(10);
            }
            Assert.Equal((true, true, false), (map.HasLoose(15, 9, 1), Held(15, 9), Held(12, 9)));
            Assert.Empty(told);

            // bolted down it is a part of the map, and no longer a loose thing
            In(w, () => Waiting.NoSleep(crate.set_anchored(Dm.TRUE)));
            w.Run(5);
            Assert.Equal((true, false, true), (map.IsSolid(15, 9, 1), map.HasLoose(15, 9, 1), Held(15, 9)));
            Assert.Contains((15, 9, 1), told);

            // a chair is in no body's way: nothing to hold on to. An unbolted window keeps to tg's tiles.
            Make<obj_structure_chair>(w, 12, 12);
            var pane = Make<obj_structure_window_fulltile>(w, 14, 12);
            In(w, () => Waiting.NoSleep(pane.set_anchored(Dm.FALSE)));
            w.Run(5);
            Assert.False(Held(12, 12));
            Assert.Equal((true, false), (map.IsSolid(14, 12, 1), map.HasLoose(14, 12, 1)));
        }
    }

    // What flies on as it was announced is not looked at again, and a client far off hears of it once it comes near.
    [Fact]
    public void What_drifts_on_evenly_is_announced_once()
    {
        (RealHeadlessWorld w, _, _) = BoxCollisionGameplayTests.Scene(0, 4, 4);
        using (w)
        {
            using (w.World.Enter())
                foreach (area place in Dm.each<area>(GLOB.areas))
                    place.default_gravity = 0f;
            var wrench = Make<obj_item_wrench>(w, 6, 12);
            w.Run(5);
            In(w, () => Waiting.NoSleep(wrench.newtonian_move(90f)));
            w.Run(3);
            FlightSeam flights = FlightSeam.Of(w.World);
            Assert.True(flights.IsFlying(wrench));
            FlightArc arc = wrench.dm_flight;
            (int x, int looks) = ((int)wrench.x, 0);
            w.Run(60, _ => looks += flights.Announced.Contains(wrench.dm_id) ? 1 : 0);
            Assert.True(wrench.x >= x + 5, $"it went from {x} to {wrench.x}");
            Assert.Equal((arc, 0), (wrench.dm_flight, looks));
        }
    }
}
