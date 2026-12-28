using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Protocol;
using Anomaly.Server.Replication;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>
/// The client guesses a click's outcome only where the server's answer will match (version 122's guess limits): a xenomorph's click on an
/// item or a door shows nothing before the server answers (its claws refuse items, it pries doors), a human's still shows the pick-up and the
/// opening at once, and a door with a delayed unrestricted latch set by tg's map helper is never guessed opening for a mob without access.
/// </summary>
public class OwnGuessLimitsGameplayTests
{
    private const int Latency = 3;

    private static (RealHeadlessWorld W, RealHeadlessWorld.Player P, mob_living Me) Scene(bool alien)
    {
        var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 122, TimeoutSteps = 800, MinLatencySteps = Latency, MaxLatencySteps = Latency }, strict: false);
        var p = w.Join("Bob", inputBufferTarget: 2);
        mob_living me = w.MobOf(p);
        using (w.World.Enter())
        {
            ADD_TRAIT(me, TRAIT_GODMODE, "test");
            ((area)get_area(locate(10, 12, 1))).requires_power = FALSE;
            for (int x = 8; x <= 12; x++)
                for (int y = 9; y <= 13; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(x == 10 || y < 12 ? typeof(turf_open_floor_iron) : typeof(turf_closed_wall), flags: CHANGETURF_NO_AREA_CHANGE));
            Waiting.NoSleep(me.forceMove(locate(10, 11, 1)));
            if (alien)
            {
                var hunter = Dm.@new<mob_living_carbon_alien_adult_hunter>(locate(10, 11, 1));
                ADD_TRAIT(hunter, TRAIT_GODMODE, "test");
                Waiting.Detach(me.mind.transfer_to(hunter));
                me = hunter;
            }
        }
        w.Run(2 * Latency + 20);
        return (w, p, me);
    }

    private static obj_machinery_door_airlock Door(RealHeadlessWorld w, bool latch)
    {
        using (w.World.Enter())
        {
            var door = Dm.@new<obj_machinery_door_airlock>(locate(10, 12, 1));
            door.power_change();
            if (latch)
            {
                door.req_access = Dm.list(ACCESS_MAINT_TUNNELS);
                var helper = Dm.@new<obj_effect_mapping_helpers_airlock_unres_delayed>(locate(10, 12, 1));
                helper.dir = Dm.SOUTH;
                helper.payload(door);
            }
            return door;
        }
    }

    private static void ClickOn(RealHeadlessWorld w, RealHeadlessWorld.Player p, atom target)
        => Assert.True(p.Session.Click(new ClickTarget(TargetKind.Entity, In(w, () => target.dm_id), 0, 0, 0, 16, 16), ClickButton.Left, ClickModifiers.None));

    [Fact]
    public void A_xenomorphs_click_on_an_item_or_a_door_is_not_guessed()
    {
        var (w, p, me) = Scene(alien: true);
        using (w)
        {
            Assert.Equal(OwnGuessLimits.All, p.Session.Replica.Own.GuessLimits);
            obj_item wrench;
            using (w.World.Enter())
                wrench = Dm.@new<obj_item_wrench>(locate(10, 10, 1));
            var door = Door(w, latch: false);
            w.Run(2 * Latency + 10);
            int made = p.Session.Guesses.Made;

            ClickOn(w, p, wrench);
            bool hidden = false;
            w.Run(2 * Latency + 10, _ => hidden |= p.Session.Replica.IsHidden(In(w, () => wrench.dm_id)));
            Assert.False(hidden, "the wrench was never shown leaving the floor");
            Assert.True(In(w, () => ReferenceEquals(wrench.loc, locate(10, 10, 1))), "the wrench stayed on its tile");

            ClickOn(w, p, door);
            w.Run(2 * Latency + 10);
            Assert.Equal(made, p.Session.Guesses.Made);
            Assert.True(In(w, () => Dm.truthy(door.density)), "the door is still being pried");
        }
    }

    [Fact]
    public void A_humans_click_on_a_delayed_latch_door_is_not_guessed_and_a_plain_door_and_an_item_still_are()
    {
        var (w, p, me) = Scene(alien: false);
        using (w)
        {
            Assert.Equal(OwnGuessLimits.None, p.Session.Replica.Own.GuessLimits);
            using (w.World.Enter())
            {
                foreach (obj_item held in Dm.each_cast<obj_item>(me.held_items))
                    Waiting.NoSleep(me.dropItemToGround(held));
                if (me is mob_living_carbon_human human && human.wear_id != null)
                    qdel(human.wear_id);
            }
            var latch = Door(w, latch: true);
            w.Run(2 * Latency + 10);
            Assert.Equal((byte)0, In(w, () => ReplicatedFields.WireDoor(latch).UnresSides));
            int made = p.Session.Guesses.Made;
            p.Yaw = 0;
            p.Keys = MoveKeys.Forward; // a bump into it from the latch's side
            w.Run(Second);
            p.Keys = MoveKeys.None;
            w.Run(2 * Latency + 10);
            Assert.Equal(made, p.Session.Guesses.Made);
            ClickOn(w, p, latch);
            w.Run(2 * Latency + 10);
            Assert.Equal(made, p.Session.Guesses.Made);
            Assert.Equal(0, p.Session.Guesses.Refused);

            using (w.World.Enter())
                qdel(latch);
            var plain = Door(w, latch: false);
            w.Run(3 * Second);
            made = p.Session.Guesses.Made;
            ClickOn(w, p, plain);
            w.Run(2 * Latency + 10);
            Assert.Equal(made + 1, p.Session.Guesses.Made);
            Assert.Equal(0, p.Session.Guesses.Refused);

            obj_item wrench;
            using (w.World.Enter())
                wrench = Dm.@new<obj_item_wrench>(locate(10, 11, 1)); // (the body stands in the doorway: a tile farther is out of its reach)
            w.Run(2 * Latency + 10);
            made = p.Session.Guesses.Made;
            ClickOn(w, p, wrench);
            w.Run(2 * Latency + 10);
            Assert.Equal(made + 1, p.Session.Guesses.Made);
            Assert.True(In(w, () => Dm.truthy(me.is_holding(wrench))));
        }
    }

    private const int Second = 20;

    private static T In<T>(RealHeadlessWorld w, Func<T> f)
    {
        using (w.World.Enter())
            return f();
    }
}
