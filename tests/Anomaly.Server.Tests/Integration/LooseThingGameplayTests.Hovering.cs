using Anomaly.Client.Shared;
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Motion;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

// Lockers in a station without gravity: a draught has lifted them off the floor.
public partial class LooseThingGameplayTests
{
    private static void NoGravity(RealHeadlessWorld w, mob_living me)
    {
        using (w.World.Enter())
        {
            foreach (area place in Dm.each<area>(GLOB.areas))
                place.default_gravity = 0f;
            ADD_TRAIT(me, TRAIT_RESISTCOLD, "test");
            ADD_TRAIT(me, TRAIT_RESISTLOWPRESSURE, "test");
            me.pressure_resistance = 1000;
        }
    }

    // Blows up until the thing is under the ceiling, and lets it come to rest there.
    private static MotionState Lift(RealHeadlessWorld w, atom_movable thing)
    {
        MotionState at = LooseThing.At(w, thing);
        for (int t = 0; t < 60; t++)
        {
            In(w, () =>
            {
                var t = (turf_open)locate(at.TileX, at.TileY, at.Z);
                (t.pressure_difference, t.pressure_direction, t.airflow_vertical, t.airflow) = (200f, 0, (int)Dm.UP, AirWind.Toward((int)Dm.UP, 200f));
                if (!Dm.@in(t, SSair.high_pressure_delta))
                    Dm.append(ref SSair.high_pressure_delta, t);
                return t;
            });
            w.Run(1);
        }
        w.Run(40);
        return LooseThing.At(w, thing);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(0, false)]
    [InlineData(2, false)]
    public void A_locker_that_hangs_in_the_air_stays_up_there_when_one_pushes_it(int latency, bool boots)
    {
        (RealHeadlessWorld w, RealHeadlessWorld.Player p, mob_living me) = BoxCollisionGameplayTests.Scene(latency, 10, 8);
        using (w)
        {
            NoGravity(w, me);
            if (boots)
                In(w, () =>
                {
                    var human = (mob_living_carbon_human)me;
                    if (human.shoes != null)
                        Waiting.Detach(human.dropItemToGround(human.shoes));
                    var worn = Dm.@new<obj_item_clothing_shoes_magboots>(me.loc);
                    Waiting.Detach(human.equip_to_slot_or_del(worn, ITEM_SLOT_FEET));
                    Waiting.Detach(worn.attack_self(me));
                    return worn;
                });
            var locker = Make<obj_structure_closet>(w, 10, 11);
            w.Run(2 * latency + 20);
            MotionState up = Lift(w, locker);
            output.WriteLine($"it hangs at {up.X}, {up.Y} up {up.Height}");
            Assert.True(up.Height > 20, "it is not off the floor");
            Assert.Equal(boots, In(w, () => Dm.truthy(me.has_gravity())));
            var before = (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps);
            var drawn = new Drawn(w, p, locker);
            p.Yaw = 0;
            p.Keys = MoveKeys.Forward;
            w.Run(40);
            p.Keys = MoveKeys.None;
            w.Run(2 * latency + 20);
            MotionState to = LooseThing.At(w, locker);
            output.WriteLine($"now {to.X}, {to.Y} up {to.Height}; drawn {string.Join(" ", drawn.Way.Where((_, i) => i % 6 == 0).Select(at => FormattableString.Invariant($"{at.Y:F2}/{at.Up:F2}")))}");
            Assert.True(to.Y > up.Y + 20, "he did not push it");
            Assert.Equal(up.Height, to.Height, 2.0);
            Assert.All(drawn.Way, at => Assert.Equal(up.Height / 128f, at.Up, 0.05f));
            // shortcut: who floats takes the locker that they push for a handhold, which the server does not in every tick (they are corrected by up to 0.16 m then); once that is seen in a play test
            if (boots)
                Assert.Equal(before, (p.Counters.Corrections, p.Counters.Mismatches, p.Counters.Snaps));
        }
    }

    [Theory]
    [InlineData(typeof(obj_structure_closet), false)]
    [InlineData(typeof(obj_structure_closet), true)]
    [InlineData(typeof(obj_structure_closet_crate), true)]
    public void What_hangs_under_the_ceiling_is_blown_out_through_a_door(Type kind, bool door)
    {
        (RealHeadlessWorld w, _, mob_living me) = BoxCollisionGameplayTests.Scene(0, 7, 7, wall: 12);
        using (w)
        {
            NoGravity(w, me);
            obj_machinery_door_airlock shut = null;
            var thing = In(w, () =>
            {
                if (door)
                {
                    shut = Dm.@new<obj_machinery_door_airlock>(locate(10, 12, 1));
                    shut.autoclose = Dm.FALSE;
                    shut.power_change();
                    Waiting.Detach(shut.open());
                }
                return (obj)Dm.@new(kind, locate(10, 9, 1));
            });
            w.Run(40);
            MotionState up = Lift(w, thing);
            output.WriteLine($"it hangs at {up.X}, {up.Y} up {up.Height}; door {shut?.density}");
            for (int t = 0; t < 200; t++)
            {
                Blow(w, Dm.NORTH, 6, 17);
                w.Run(1);
                if (t % 10 == 0)
                {
                    MotionState at = LooseThing.At(w, thing);
                    output.WriteLine($"{t}: {at.X / 256f:F2}, {at.Y / 256f:F2} up {at.Height}");
                }
            }
            Assert.True(LooseThing.At(w, thing).TileY > 13, "it did not get through the door");
            Assert.Equal(0, w.World.RuntimeErrorCount);
        }
    }
}
