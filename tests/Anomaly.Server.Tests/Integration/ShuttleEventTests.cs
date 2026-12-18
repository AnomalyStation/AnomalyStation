using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tg;
using Anomaly.Net;
using Anomaly.Server.Tests.M3Maps.R4;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Server.Tests.Integration;

/// <summary>tg's flight events on the emergency shuttle in transit: a carp event spawns around it (turbulence is only added, its knockdown is not checked);
/// the hitchhiker event polls the ghosts and puts the one who signs up in hyperspace beside the shuttle.</summary>
public class ShuttleEventTests
{
    private static T In<T>(RealHeadlessWorld w, Func<T> f) { using (w.World.Enter()) return f(); }

    [MetaServerFact]
    public void Events_run_while_the_shuttle_flies()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 61, TimeoutSteps = 40000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        var me = (mob_living_carbon_human)w.MobOf(alice);
        datum_shuttle_event_simple_spawner_carp_friendly carp = null;
        using (w.World.Enter())
        {
            SSshuttle.emergency_call_time = 100;
            SSshuttle.emergency_dock_time = 100;
            SSshuttle.emergency_escape_time = 600;
            SSticker.round_start_time = Dm.num(Dm.world.time) - 12000;
            SSshuttle.emergency.event_list.Cut();
            carp = (datum_shuttle_event_simple_spawner_carp_friendly)SSshuttle.emergency.add_shuttle_event(typeof(datum_shuttle_event_simple_spawner_carp_friendly));
            SSshuttle.emergency.add_shuttle_event(typeof(datum_shuttle_event_turbulence));
        }
        alice.Session.DevCommand("shuttle call");
        for (int i = 0; i < 2000 && !In(w, () => Dm.eq(SSshuttle.emergency.mode, SHUTTLE_ESCAPE)); i++)
            w.Run(1);
        Assert.True(In(w, () => Dm.eq(SSshuttle.emergency.mode, SHUTTLE_ESCAPE)));
        Assert.True(In(w, () => carp.spawning_turfs_hit.len > 0 && carp.spawning_turfs_miss.len > 0));
        int before = In(w, () => Dm.each<mob_living_basic_carp_passive>(Dm.world).Count());
        for (int i = 0; i < 200 && In(w, () => Dm.each<mob_living_basic_carp_passive>(Dm.world).Count()) == before; i++)
            w.Run(1);
        Assert.True(In(w, () => Dm.each<mob_living_basic_carp_passive>(Dm.world).Count()) > before, "the event spawns carp in hyperspace");
    }

    [MetaServerFact]
    public void A_ghost_who_answers_the_hitchhiker_poll_drifts_in_hyperspace_beside_the_shuttle()
    {
        using var w = new RealHeadlessWorld(new LoopbackOptions { Seed = 19277, TimeoutSteps = 40000 },
            MapJoinTests.MapConfig("metastation", MetaServer.Folder(), noInterest: true), strict: false);
        RealHeadlessWorld.Player alice = w.Join("Alice");
        RealHeadlessWorld.Player gina = w.Join("Gina");
        datum_shuttle_event_simple_spawner_player_controlled_human_hitchhiker hitchhiker = null;
        using (w.World.Enter())
        {
            ((mob_living)w.MobOf(gina)).ghostize(Dm.TRUE);
            SSshuttle.emergency_call_time = 100;
            SSshuttle.emergency_dock_time = 100;
            SSshuttle.emergency_escape_time = 1200;
            SSticker.round_start_time = Dm.num(Dm.world.time) - 12000;
            SSshuttle.emergency.event_list.Cut();
            hitchhiker = (datum_shuttle_event_simple_spawner_player_controlled_human_hitchhiker)SSshuttle.emergency.add_shuttle_event(
                typeof(datum_shuttle_event_simple_spawner_player_controlled_human_hitchhiker));
            hitchhiker.spawn_probability_per_process = 100; // tg's 5% a process, made certain so the flight need not be long
        }
        alice.Session.DevCommand("shuttle call");
        datum_candidate_poll Poll() => In(w, () => Dm.each_cast<datum_candidate_poll>(SSpolling.currently_polling).FirstOrDefault());
        for (int i = 0; i < 4000 && Poll() == null; i++)
            w.Run(1);
        datum_candidate_poll poll = Poll();
        Assert.True(poll != null, w.Err.ToString());
        Assert.True(In(w, () => Dm.eq(SSshuttle.emergency.mode, SHUTTLE_ESCAPE)));
        Assert.Equal("shot at shuttle", In(w, () => poll.role));
        In(w, () =>
        {
            var ghost = Dm.each<mob_dead_observer>(GLOB.player_list).First(g => g.ckey == "gina");
            Assert.Contains(Dm.each(ghost.alerts).Select(k => ghost.alerts[k]), a => a is atom_movable_screen_alert_poll_alert);
            Assert.True(Dm.truthy(poll.sign_up(ghost, Dm.TRUE)));
            return 0;
        });
        mob Mob() => In(w, () => ((client)GLOB.directory["gina"]).mob);
        for (int i = 0; i < 12 * 20 && Mob() is not mob_living_carbon_human; i++)
            w.Run(1); // the poll runs ten seconds

        var body = Assert.IsType<mob_living_carbon_human>(Mob());
        Assert.True(In(w, () => body.loc is turf_open_space_transit && (hitchhiker.spawning_turfs_hit.Find(body.loc) > 0 || hitchhiker.spawning_turfs_miss.Find(body.loc) > 0)),
            "she lands in hyperspace on one of the event's spawn turfs beside the shuttle");
        w.Run(2 * 20);
        Assert.True(In(w, () => body.loc is turf_open_space_transit), "she drifts on in hyperspace");
        Assert.True(In(w, () => !HAS_TRAIT(body, TRAIT_STASIS) && HAS_TRAIT(body, TRAIT_FREE_HYPERSPACE_SOFTCORDON_MOVEMENT)));
        Assert.IsType<obj_item_clothing_suit_space_eva>(In(w, () => body.wear_suit));
    }
}
