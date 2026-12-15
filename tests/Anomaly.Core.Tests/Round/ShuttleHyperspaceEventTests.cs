using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Core.Tests.Gaps.GapsHarness;

namespace Anomaly.Core.Tests.Round;

/// <summary>
/// The escape shuttle's hyperspace events that poll the ghosts (shuttle_events/player_controlled.dm, humans.dm) and the fireballs
/// (projectile.dm), in a toy room: the mob waits out the poll in nullspace under stasis, the chosen ghost gets it on a spawn turf
/// beside the shuttle, an unanswered poll deletes it; the player-controlled carp's weighted three; the interns' announcement; the
/// fireball fired against the shuttle's heading; the ghosts told which events the shuttle selected.
/// </summary>
public class ShuttleHyperspaceEventTests
{
    private static (AudioRoom R, Feed Feed) Room(ulong seed)
    {
        var r = new AudioRoom(20, 12, seed: seed);
        Feed feed = Listen(r);
        r.Step(Second);
        return (r, feed);
    }

    private static mob_dead_observer Ghost(AudioRoom r, int x, int y, string key)
    {
        mob_living_carbon_human body = r.Join(x, y, key);
        client player = body.client;
        r.In(() => body.ghostize(TRUE));
        r.Step(2);
        return Assert.IsType<mob_dead_observer>(player.mob);
    }

    private static atom_movable_screen_alert_poll_alert AlertOf(AudioRoom r, mob who)
        => r.In(() => Dm.each(who.alerts).Select(k => who.alerts[k]).OfType<atom_movable_screen_alert_poll_alert>().SingleOrDefault());

    private static obj_docking_port_mobile_emergency Port(AudioRoom r) => r.In(() =>
    {
        var port = Dm.@new<obj_docking_port_mobile_emergency>(locate(2, 10, 1));
        SSshuttle.emergency = port;
        return port;
    });

    /// <summary>An event on the port whose spawns all land on (x, y).</summary>
    private static T Event<T>(AudioRoom r, obj_docking_port_mobile port, int x, int y) where T : datum_shuttle_event_simple_spawner => r.In(() =>
    {
        var @event = Dm.@new<T>(port);
        @event.spawning_turfs_hit = Dm.list(locate(x, y, 1));
        @event.spawning_turfs_miss = Dm.list();
        return @event;
    });

    // records what the event spawned, before the poll
    private sealed class ProbeCarp : datum_shuttle_event_simple_spawner_player_controlled_carp
    {
        public mob_living Spawned;

        public override void post_spawn(atom_movable spawnee = null)
        {
            base.post_spawn(spawnee);
            Spawned = (mob_living)spawnee;
        }
    }

    [Fact]
    public void TheEventsAreLive()
    {
        foreach (Type type in new[]
        {
            typeof(datum_shuttle_event_simple_spawner_player_controlled), typeof(datum_shuttle_event_simple_spawner_player_controlled_carp),
            typeof(datum_shuttle_event_simple_spawner_player_controlled_alien_queen), typeof(datum_shuttle_event_simple_spawner_player_controlled_fire_shark),
            typeof(datum_shuttle_event_simple_spawner_player_controlled_human), typeof(datum_shuttle_event_simple_spawner_player_controlled_human_greytide),
            typeof(datum_shuttle_event_simple_spawner_player_controlled_human_greytide_interns),
            typeof(datum_shuttle_event_simple_spawner_player_controlled_human_greytide_interns_armed),
            typeof(datum_shuttle_event_simple_spawner_player_controlled_human_hitchhiker), typeof(datum_shuttle_event_simple_spawner_player_controlled_human_nukie),
            typeof(datum_shuttle_event_simple_spawner_projectile), typeof(datum_shuttle_event_simple_spawner_projectile_fireball),
            typeof(datum_outfit_deathmatch_loadout_nukie),
        })
            Assert.False(Attribute.IsDefined(type, typeof(DmInertAttribute), inherit: false), type.Name + " is inert");
    }

    [Fact]
    public void ThePlayerControlledCarpAreThreePickedByWeight()
    {
        var (r, _) = Room(19270);
        var counts = new Dictionary<Type, float>();
        r.In(() =>
        {
            for (int i = 0; i < 200; i++)
            {
                var @event = Dm.@new<datum_shuttle_event_simple_spawner_player_controlled_carp>(null);
                Assert.Equal(3f, Dm.each(@event.spawning_list).Sum(k => Dm.num(@event.spawning_list[k])));
                foreach (object k in Dm.each(@event.spawning_list))
                    counts[(Type)k] = counts.GetValueOrDefault((Type)k) + Dm.num(@event.spawning_list[k]);
            }
        });
        // weights 10, 2, 2, 1 of 600 carp
        Assert.Equal(600f, counts.Values.Sum());
        Assert.True(counts[typeof(mob_living_basic_carp)] > 300, string.Join(", ", counts.Select(c => c.Key.Name + " " + c.Value)));
        Assert.True(counts[typeof(mob_living_basic_carp_magic_chaos)] < counts[typeof(mob_living_basic_carp)] / 4);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AGhostTakesTheHitchhikerAndLandsInHyperspaceBesideTheShuttleInTheHitchhikersGear()
    {
        var (r, feed) = Room(19271);
        mob_dead_observer gina = Ghost(r, 8, 2, "Gina");
        client ginaClient = r.In(() => gina.client);
        obj_docking_port_mobile_emergency port = Port(r);
        var hitchhiker = Event<datum_shuttle_event_simple_spawner_player_controlled_human_hitchhiker>(r, port, 12, 6);

        r.In(() => hitchhiker.spawn_movable(hitchhiker.get_type_to_spawn()));
        r.Step(2);
        Assert.Equal(0, r.In(() => Dm.length(hitchhiker.spawning_list))); // one hitchhiker, removed once spawned
        atom_movable_screen_alert_poll_alert alert = AlertOf(r, gina);
        Assert.True(alert != null, string.Join("\n", r.Room.RuntimeText));
        Assert.True(feed.Any("Would you like to be an assistant shot at the shuttle?"), string.Join(" | ", feed.Chat.Select(c => c.Html)));
        Assert.Equal("shot at shuttle", r.In(() => alert.poll.role));
        // the mob waits out the poll in nullspace, in stasis
        var waiting = Assert.IsType<mob_living_carbon_human>(r.In(() => alert.poll.jump_to_me));
        Assert.Null(r.In(() => waiting.loc));
        Assert.True(r.In(() => HAS_TRAIT(waiting, TRAIT_STASIS)));

        Click(r, gina, alert);
        r.Step(12 * Second);
        var body = Assert.IsType<mob_living_carbon_human>(r.In(() => ginaClient.mob));
        Assert.Same(waiting, body);
        Assert.Same(r.In(() => locate(12, 6, 1)), r.In(() => body.loc));
        Assert.False(r.In(() => HAS_TRAIT(body, TRAIT_STASIS)));
        Assert.True(r.In(() => HAS_TRAIT(body, TRAIT_FREE_HYPERSPACE_SOFTCORDON_MOVEMENT) && HAS_TRAIT(body, TRAIT_DEL_ON_SPACE_DUMP)));
        // the hitchhiker's outfit: the EVA suit and helmet, the breath mask on internals, the briefcase
        Assert.IsType<obj_item_clothing_suit_space_eva>(r.In(() => body.wear_suit));
        Assert.IsType<obj_item_clothing_head_helmet_space_eva>(r.In(() => body.head));
        Assert.IsType<obj_item_clothing_mask_breath>(r.In(() => body.wear_mask));
        Assert.Contains(r.In(() => Dm.each(body.held_items).ToList()), i => i is obj_item_storage_briefcase_hitchiker);
        Assert.NotNull(r.In(() => body.@internal));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void AnUnansweredPollDeletesTheMobEvenForAnEventThatWouldSpawnItAnyway()
    {
        var (r, _) = Room(19272);
        mob_dead_observer gina = Ghost(r, 8, 2, "Gina");
        obj_docking_port_mobile_emergency port = Port(r);
        var carp = Event<ProbeCarp>(r, port, 12, 6);
        Assert.True(r.In(() => Dm.truthy(carp.spawn_anyway_if_no_player)));

        r.In(() => carp.spawn_movable(carp.get_type_to_spawn()));
        r.Step(2);
        Assert.NotNull(AlertOf(r, gina));
        Assert.NotNull(carp.Spawned);
        r.Step(12 * Second);
        Assert.True(r.In(() => QDELETED(carp.Spawned)));
        Assert.IsType<mob_dead_observer>(r.In(() => gina.client?.mob ?? gina));
        // tg makes the basic mob in nullspace too, and its Initialize stack-traces about it (basic.dm:118)
        Assert.All(r.Room.RuntimeText, t => Assert.Contains("Basic mob being instantiated in nullspace", t));
    }

    [Fact]
    public void TheInternsAreAnnouncedWhenTheirEventStarts()
    {
        var (r, feed) = Room(19273);
        r.Join(4, 4, "Bob");
        obj_docking_port_mobile_emergency port = Port(r);
        var interns = Event<datum_shuttle_event_simple_spawner_player_controlled_human_greytide_interns_armed>(r, port, 12, 6);
        r.In(() => interns.activate());
        r.Step(2);
        Assert.True(feed.Any("We&#39;re sending you our bravest interns") || feed.Any("We're sending you our bravest interns"), string.Join(" | ", feed.Chat.Select(c => c.Html)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheFireballIsFiredAgainstTheShuttlesHeading()
    {
        var (r, _) = Room(19274);
        obj_docking_port_mobile_emergency port = Port(r);
        var fireballs = Event<datum_shuttle_event_simple_spawner_projectile_fireball>(r, port, 12, 6);
        Assert.Equal(10f, r.In(() => fireballs.spawns_per_spawn));
        float heading = r.In(() => Dm.num(dir2angle(REVERSE_DIR(port.preferred_direction))));

        r.In(() => fireballs.spawn_movable(fireballs.get_type_to_spawn()));
        obj_projectile_magic_fireball fireball = r.In(() => Dm.each<obj_projectile_magic_fireball>(Dm.world).Single());
        float angle = r.In(() => Dm.num(fireball.angle));
        Assert.InRange(angle, heading - 10, heading + 10);
        Assert.True(r.In(() => HAS_TRAIT(fireball, TRAIT_FREE_HYPERSPACE_SOFTCORDON_MOVEMENT)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheGhostsAreToldTheSelectedEventsAndTheShuttleCanSelectAGhostEvent()
    {
        var (r, feed) = Room(19275);
        Ghost(r, 8, 2, "Gina");
        obj_docking_port_mobile_emergency port = Port(r);
        r.In(() =>
        {
            port.event_list.Cut();
            port.add_shuttle_event(typeof(datum_shuttle_event_simple_spawner_player_controlled_human_hitchhiker));
            port.announce_shuttle_events();
        });
        r.Step(2);
        Assert.True(feed.Any("has selected: Hitchhiker! (Harmless, single ghost spawn)"), string.Join(" | ", feed.Chat.Select(c => c.Html)));

        // tg's odds: about one flight in fifty draws a ghost event (carp 1%, hitchhiker 1%, queen 0.2%, greytide 0.1%)
        bool drawn = r.In(() =>
        {
            for (int i = 0; i < 400; i++)
            {
                port.event_list.Cut();
                port.setup_shuttle_events();
                if (Dm.each(port.event_list).Any(e => e is datum_shuttle_event_simple_spawner_player_controlled))
                    return true;
            }
            return false;
        });
        Assert.True(drawn);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void TheNuclearOperativeDressesInTheDeathmatchLoadout()
    {
        var (r, _) = Room(19276);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.In(() => Waiting.NoSleep(bob.equipOutfit(Dm.@new<datum_outfit_deathmatch_loadout_nukie>())));
        r.Step(2);
        Assert.IsType<obj_item_mod_control_pre_equipped_nuclear>(r.In(() => bob.back));
        Assert.Contains(r.In(() => Dm.each(bob.held_items).ToList()), i => i is obj_item_gun_ballistic_shotgun_bulldog_unrestricted);
        Assert.IsType<obj_item_gun_ballistic_automatic_pistol_clandestine>(r.In(() => bob.belt));
        r.AssertNoRuntimes();
    }
}
