using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using static Anomaly.Core.Tests.Gaps.GapsHarness;

namespace Anomaly.Core.Tests.Blob;

/// <summary>
/// The blob's minions: the factory's spores and the blobbernaut a ghost takes (blobbernaut.dm, powers.dm:174, factory.dm:77), their
/// antagonist, their telepathy, rally and zombification (blob_spore.dm, factory.dm, overmind.dm:185 create_spore, the blob_minion component): the factory's spawn
/// cooldown and limit, the spore's AI against a crewman, its death cloud, and tg's PASSBLOB: a spore passes the blob's tiles, the crew
/// do not. Numbers are tg's (code/__DEFINES/blob_defines.dm).
/// </summary>
public class BlobMinionTests
{
    private const int W = 15, H = 11;

    private static mob_eye_blob Placed(AudioRoom r, int x, int y)
    {
        mob_eye_blob om = r.In(() => Dm.@new<mob_eye_blob>(locate(x, y, 1)));
        r.In(() => Waiting.NoSleep(om.set_strain(typeof(datum_blobstrain_reagent_reactive_spines))));
        r.In(() => Waiting.NoSleep(om.place_blob_core(BLOB_FORCE_PLACEMENT, Dm.TRUE)));
        Assert.NotNull(r.In(() => om.blob_core));
        return om;
    }

    private static obj_structure_blob_special_factory Factory(AudioRoom r, int x, int y, mob_eye_blob om)
        => r.In(() => Dm.@new<obj_structure_blob_special_factory>(locate(x, y, 1), om));

    private static void Pulse(AudioRoom r, obj_structure_blob_special_factory factory) => r.In(() => Waiting.NoSleep(factory.Be_Pulsed()));

    [Fact]
    public void AFactoryMakesASporeEachCooldownUpToItsLimitAndADeadSporeRestartsTheCooldown()
    {
        var r = new AudioRoom(W, H, seed: 19750);
        r.Step(20);
        mob_eye_blob om = Placed(r, 4, 5);
        var factory = Factory(r, 5, 5, om);

        Pulse(r, factory);
        Assert.Equal(1, r.In(() => factory.spores_and_zombies.len));
        Pulse(r, factory); // the cooldown holds the next one
        Assert.Equal(1, r.In(() => factory.spores_and_zombies.len));

        var spore = r.In(() => factory.spores_and_zombies[1] as mob_living_basic_blob_minion_spore_minion);
        Assert.NotNull(spore);
        Assert.Same(om, r.In(() => ((datum_component_blob_minion)spore.GetComponent(typeof(datum_component_blob_minion))).overmind));
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(spore.pass_flags, PASSBLOB))));
        Assert.True(r.In(() => om.blob_mobs.Contains(spore)));
        Assert.Same(r.In(() => get_turf(factory)), r.In(() => spore.z_turf));

        for (int i = 0; i < 6; i++)
        {
            r.Step(2 * BLOBMOB_SPORE_SPAWN_COOLDOWN + 1); // the cooldown is in deciseconds, a tick half of one
            Pulse(r, factory);
        }
        Assert.Equal(BLOB_FACTORY_MAX_SPORES, r.In(() => factory.spores_and_zombies.len));

        // a spore dies (DEL_ON_DEATH): it leaves the list, and the cooldown starts again so it is not replaced at once
        r.In(() => Waiting.NoSleep(spore.death()));
        Assert.Equal(BLOB_FACTORY_MAX_SPORES - 1, r.In(() => factory.spores_and_zombies.len));
        Pulse(r, factory);
        Assert.Equal(BLOB_FACTORY_MAX_SPORES - 1, r.In(() => factory.spores_and_zombies.len));
        r.Step(2 * BLOBMOB_SPORE_SPAWN_COOLDOWN + 1);
        Pulse(r, factory);
        Assert.Equal(BLOB_FACTORY_MAX_SPORES, r.In(() => factory.spores_and_zombies.len));

        // the factory's destruction kills its spores (on_factory_destroyed)
        r.In(() => qdel(factory));
        r.Step(2);
        Assert.Equal(0, r.In(() => Dm.each<mob_living_basic_blob_minion_spore>(GLOB.mob_list).Count(s => s.stat != DEAD && s.gc_destroyed == null)));
    }

    [Fact]
    public void ASporeHuntsAndBattersACrewman()
    {
        var r = new AudioRoom(W, H, seed: 19751);
        r.Step(20);
        mob_living_carbon_human bob = r.Join(8, 5, "Bob");
        mob_eye_blob om = Placed(r, 2, 5);
        var spore = r.In(() => (mob_living_basic_blob_minion_spore)Waiting.NoSleep(om.create_spore(locate(5, 5, 1))));
        float before = r.In(() => Dm.num(bob.get_brute_loss()));
        for (int i = 0; i < 30 && r.In(() => Dm.num(bob.get_brute_loss())) <= before; i++)
            r.Step(10);
        Assert.True(r.In(() => Dm.num(bob.get_brute_loss())) > before, "the spore battered Bob");
        Assert.NotEmpty(r.Sounds.Of(bob, "sound/items/weapons/genhit1.ogg"));
        Assert.True(r.In(() => get_dist(spore, bob)) <= 1);
    }

    [Fact]
    public void ADyingSporeBurstsIntoACloudOfItsStrainsReagentOrOfSporeToxin()
    {
        var r = new AudioRoom(W, H, seed: 19752);
        r.Step(20);
        mob_living_carbon_human bob = r.Join(10, 5, "Bob");
        mob_eye_blob om = Placed(r, 2, 5);
        var spore = r.In(() => (mob_living_basic_blob_minion_spore)Waiting.NoSleep(om.create_spore(locate(6, 5, 1))));
        r.In(() => Waiting.NoSleep(spore.death()));
        r.Step(2);
        Assert.NotEmpty(r.Sounds.Of(bob, "sound/mobs/non-humanoids/blobmob/blob_spore_burst.ogg"));
        var smoke = r.In(() => Dm.locate<obj_effect_particle_effect_fluid_smoke_chem>(locate(6, 5, 1)));
        Assert.NotNull(smoke);
        Assert.True(r.In(() => ((datum_reagents)smoke.reagents).has_reagent(typeof(datum_reagent_blob_reactive_spines)) != null));

        // a spore with no overmind and no strain bursts into tg's spore toxin
        var free = r.In(() => Dm.@new<mob_living_basic_blob_minion_spore>(locate(8, 7, 1)));
        r.In(() => Waiting.NoSleep(free.death()));
        r.Step(2);
        var toxin = r.In(() => Dm.locate<obj_effect_particle_effect_fluid_smoke_chem>(locate(8, 7, 1)));
        Assert.NotNull(toxin);
        Assert.True(r.In(() => ((datum_reagents)toxin.reagents).has_reagent(typeof(datum_reagent_toxin_spore)) != null));
    }

    [Fact]
    public void ASporePassesTheBlobsTilesAndACrewmanDoesNot()
    {
        var r = new AudioRoom(W, H, seed: 19753);
        r.Step(20);
        mob_eye_blob om = Placed(r, 2, 2);
        r.In(() => Dm.@new<obj_structure_blob_normal>(locate(6, 5, 1), om));
        var spore = r.In(() => (mob_living_basic_blob_minion_spore)Waiting.NoSleep(om.create_spore(locate(5, 5, 1))));
        mob_living_carbon_human crewman = r.Dummy(5, 7);
        r.In(() => Dm.@new<obj_structure_blob_normal>(locate(6, 7, 1), om));

        Assert.True(r.In(() => LocomotionSeam.IsSolid(r.World, 6, 5, 1)));
        Assert.True(r.In(() => LocomotionSeam.IsBlob(r.World, 6, 5, 1)));
        Assert.False(r.In(() => LocomotionSeam.IsBlob(r.World, 5, 5, 1)));
        Assert.True(r.In(() => LocomotionSeam.PassesBlob(spore)));
        Assert.False(r.In(() => LocomotionSeam.PassesBlob(crewman)));

        r.In(() => Waiting.NoSleep(spore.Move(locate(6, 5, 1), Dm.EAST)));
        Assert.Same(r.In(() => locate(6, 5, 1)), r.In(() => spore.loc));
        r.In(() => Waiting.NoSleep(crewman.Move(locate(6, 7, 1), Dm.EAST)));
        Assert.Same(r.In(() => locate(5, 7, 1)), r.In(() => crewman.loc));
    }

    private static mob_dead_observer Ghost(AudioRoom r, int x, int y, string key)
    {
        mob_living_carbon_human body = r.Join(x, y, key);
        client player = body.client;
        r.In(() => body.ghostize(Dm.TRUE));
        r.Step(2);
        return Assert.IsType<mob_dead_observer>(player.mob);
    }

    private static obj_structure_blob_special_factory FactoryUnderTheEye(AudioRoom r, mob_eye_blob om, int x, int y)
    {
        var factory = Factory(r, x, y, om);
        r.In(() => Waiting.NoSleep(om.forceMove(locate(x, y, 1))));
        return factory;
    }

    private static mob_living_basic_blob_minion_blobbernaut_minion TakeBlobbernaut(AudioRoom r, mob_eye_blob om, mob_dead_observer ghost, Feed feed)
    {
        r.In(() => Waiting.Detach(om.create_blobbernaut()));
        r.Step(2);
        var alert = r.In(() => Dm.each(ghost.alerts).Select(k => ghost.alerts[k]).OfType<atom_movable_screen_alert_poll_alert>().SingleOrDefault());
        Assert.True(alert != null, string.Join(" | ", feed.Chat.Select(c => c.Html)) + " || " + string.Join("\n", r.Room.RuntimeText));
        Click(r, ghost, alert);
        r.Step(21 * Second);
        return r.In(() => Dm.each<mob_living_basic_blob_minion_blobbernaut_minion>(GLOB.mob_list).SingleOrDefault());
    }

    [Fact]
    public void AGhostTakesABlobbernautFromAFactoryWhichGetsFragileAndTheNautHasItsHudKeyAndMinionAntagonist()
    {
        var r = new AudioRoom(W, H, seed: 19770);
        Feed feed = Listen(r);
        r.Step(20);
        mob_eye_blob om = Placed(r, 2, 5);
        r.In(() => om.blob_points = 60);
        var factory = FactoryUnderTheEye(r, om, 5, 5);
        mob_dead_observer gina = Ghost(r, 11, 8, "Gina");
        float points = r.In(() => om.blob_points);
        float factory_max = r.In(() => factory.max_integrity);

        var naut = TakeBlobbernaut(r, om, gina, feed);
        Assert.NotNull(naut);
        Assert.Same(naut, r.In(() => factory.blobbernaut));
        Assert.InRange(r.In(() => om.blob_points), points - BLOBMOB_BLOBBERNAUT_RESOURCE_COST, points - BLOBMOB_BLOBBERNAUT_RESOURCE_COST + 40); // the core's income runs meanwhile
        Assert.Equal(factory_max * 0.25f, r.In(() => factory.max_integrity));
        Assert.Equal(0f, r.In(() => factory.is_creating_blobbernaut));
        Assert.NotNull(r.In(() => naut.client)); // the ghost's player now plays it
        Assert.Equal(BLOBMOB_BLOBBERNAUT_HEALTH / 2f, r.In(() => naut.health), 1f);
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(naut.pass_flags, PASSBLOB))));
        Assert.True(r.In(() => om.blob_mobs.Contains(naut)));
        Assert.True(feed.Any("The blobbernaut"), "the factory's message");
        Assert.True(feed.Any("You are powerful, hard to kill"));
        Assert.True(feed.Any("Your overmind's blob reagent is"));
        Assert.NotEmpty(r.Sounds.Of(naut, "sound/effects/blob/blobattack.ogg"));
        Assert.True(r.In(() => naut.hud_used?.screen_objects?[HUD_BLOBBERNAUT_OVERMIND] is atom_movable_screen_healths_blob_overmind));

        // its player's mind carries the minion antagonist and its objective, which holds while the overmind lives
        var antag = r.In(() => naut.mind?.has_antag_datum(typeof(datum_antagonist_blob_minion)) as datum_antagonist_blob_minion);
        Assert.NotNull(antag);
        var objective = r.In(() => Assert.IsType<datum_objective_blob_minion>(antag.objectives[1]));
        Assert.Equal("Protect the blob core at all costs.", r.In(() => objective.explanation_text));
        Assert.True(r.In(() => Dm.truthy(objective.check_completion())));
        r.In(() => om.stat = DEAD);
        Assert.False(r.In(() => Dm.truthy(objective.check_completion())));
        r.In(() => om.stat = 0);

        // a second one cannot be made from the same factory
        r.In(() => Waiting.Detach(om.create_blobbernaut()));
        Assert.True(feed.Any("already sustaining a blobbernaut"));

        // its death frees the factory and restores its health
        r.In(() => Waiting.NoSleep(naut.death()));
        Assert.Null(r.In(() => factory.blobbernaut));
        Assert.Equal(factory_max, r.In(() => factory.max_integrity));
    }

    [Fact]
    public void ABlobbernautNobodyTakesRefundsItsPointsAndAFactoryTooDamagedOrOffTheEyeRefuses()
    {
        var r = new AudioRoom(W, H, seed: 19771);
        Feed feed = Listen(r);
        r.Step(20);
        mob_eye_blob om = Placed(r, 2, 5);
        r.In(() => om.blob_points = 60);
        var factory = FactoryUnderTheEye(r, om, 5, 5);
        Ghost(r, 11, 8, "Gina"); // sees the poll and ignores it
        float points = r.In(() => om.blob_points);

        r.In(() => Waiting.Detach(om.create_blobbernaut()));
        Assert.True(1f == r.In(() => factory.is_creating_blobbernaut), string.Join(" | ", feed.Chat.Select(c => c.Html)) + " || " + string.Join("\n", r.Room.RuntimeText));
        r.Step(21 * Second);
        Assert.True(feed.Any("You could not conjure a sentience for your blobbernaut"));
        Assert.True(r.In(() => om.blob_points) >= points, "the price came back"); // and the core's income on top
        Assert.Equal(0f, r.In(() => factory.is_creating_blobbernaut));
        Assert.Null(r.In(() => factory.blobbernaut));

        r.In(() => factory.atom_integrity = factory.max_integrity * 0.3f);
        r.In(() => Waiting.Detach(om.create_blobbernaut()));
        Assert.True(feed.Any("too damaged to sustain a blobbernaut"));
        r.In(() => Waiting.NoSleep(om.forceMove(locate(8, 8, 1))));
        r.In(() => Waiting.Detach(om.create_blobbernaut()));
        Assert.True(feed.Any("You must be on a factory blob!"));
    }

    [Fact]
    public void ABlobbernautHealsNearTheCoreDecaysAwayFromTheBlobAndOnceMoreWithoutItsFactory()
    {
        var r = new AudioRoom(W, H, seed: 19772);
        r.Step(20);
        mob_eye_blob om = Placed(r, 2, 5);
        r.In(() => om.blob_points = 60);
        var factory = FactoryUnderTheEye(r, om, 12, 8);
        Func<int, int, mob_living_basic_blob_minion_blobbernaut_minion> make = (x, y) => r.In(() =>
        {
            var n = Dm.@new<mob_living_basic_blob_minion_blobbernaut_minion>(locate(x, y, 1), Dm.TRUE);
            Waiting.NoSleep(n.AddComponent(typeof(datum_component_blob_minion), om, null, n.death_cloud_size));
            return n;
        });
        var near = make(3, 6); // by the core
        var far = make(8, 2); // no blob within two tiles
        var orphan = make(12, 9); // next to its factory's tile, which is destroyed
        r.In(() => Waiting.NoSleep(factory.assign_blobbernaut(orphan)));
        r.In(() => Waiting.NoSleep(near.apply_damage(100f, BRUTE)));
        r.In(() => Waiting.NoSleep(far.apply_damage(100f, BRUTE)));
        r.Step(10 * Second);
        Assert.True(r.In(() => near.health) > near.maxHealth - 100f * 0.5f, "healed by the core");
        float far_health = r.In(() => far.health);
        Assert.True(far_health < far.maxHealth - 100f * 0.5f, "decays away from the blob");
        r.In(() => qdel(factory));
        r.Step(2);
        Assert.Equal(1f, r.In(() => orphan.orphaned));
        Assert.True(r.In(() => orphan.alerts.Contains("nofactory")));
        float orphan_health = r.In(() => orphan.health);
        r.Step(10 * Second);
        Assert.True(r.In(() => orphan.health) < orphan_health, "an orphan with the blob around it still decays");
    }

    [Fact]
    public void AMinionsTalkIsBlobTelepathyThatTheOvermindTheOtherMinionsAndGhostsHear()
    {
        var r = new AudioRoom(W, H, seed: 19773);
        Feed feed = Listen(r);
        r.Step(20);
        mob_eye_blob om = Placed(r, 2, 5);
        r.In(() => om.blob_points = 60);
        var factory = FactoryUnderTheEye(r, om, 5, 5);
        mob_dead_observer gina = Ghost(r, 11, 8, "Gina");
        mob_dead_observer hal = Ghost(r, 11, 9, "Hal");
        var naut = TakeBlobbernaut(r, om, hal, feed);
        Assert.NotNull(naut);
        Assert.True(r.In(() => GLOB.blob_telepathy_mobs.Contains(naut)));
        r.In(() => Dm.combine(ref GLOB.blob_telepathy_mobs, om)); // the bare room has no station turf, so the eye's Initialize stops before it joins itself
        feed.Chat.Clear();

        r.In(() => Waiting.Detach(naut.say("tendrils to the east")));
        r.Step(4);
        Assert.True(feed.Chat.Any(c => c.Html.Contains("Blob Telepathy") && c.Html.Contains("tendrils to the east")), "the telepathy line");
        Assert.True(feed.Chat.Any(c => c.Target == (object)om && c.Html.Contains("Blob Telepathy")), "the overmind heard it");
        Assert.True(feed.Chat.Any(c => (c.Target == (object)gina || c.Target == (object)r.In(() => gina.client)) && c.Html.Contains("tendrils to the east")), "an observer heard it");
        Assert.False(feed.Chat.Any(c => c.Html.Contains("says,") && c.Html.Contains("tendrils to the east")), "no spoken line");
    }

    [Fact]
    public void AFactorysSporeRaisesADeadCrewmanAsAControlledZombieThatTheFactoryTracksAndTheOvermindRalliesOnlyTheMindlessMinions()
    {
        var r = new AudioRoom(W, H, seed: 19774);
        r.Step(20);
        mob_eye_blob om = Placed(r, 2, 5);
        var factory = Factory(r, 4, 5, om);
        r.Join(13, 9, "Watcher"); // minion AI idles on a level without a player
        mob_living_carbon_human corpse = r.Dummy(7, 5);
        r.In(() => Waiting.NoSleep(corpse.death()));
        Pulse(r, factory);
        var spore = r.In(() => factory.spores_and_zombies[1] as mob_living_basic_blob_minion_spore_minion);
        Assert.NotNull(spore);

        var zombie = r.In(() => (mob_living_basic_blob_minion_zombie_controlled)null);
        for (int i = 0; i < 60 && zombie == null; i++)
        {
            r.Step(10);
            zombie = r.In(() => Dm.each<mob_living_basic_blob_minion_zombie_controlled>(GLOB.mob_list).FirstOrDefault());
        }
        Assert.NotNull(zombie);
        Assert.True(r.In(() => spore.gc_destroyed != null), "the spore is spent");
        Assert.Same(corpse, r.In(() => zombie.corpse));
        Assert.Same(zombie, r.In(() => corpse.loc));
        Assert.True(r.In(() => factory.spores_and_zombies.Contains(zombie)), "the factory registered the zombie");
        Assert.Same(om, r.In(() => ((datum_component_blob_minion)zombie.GetComponent(typeof(datum_component_blob_minion))).overmind));
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(zombie.pass_flags, PASSBLOB))));
        Assert.True(r.In(() => om.blob_mobs.Contains(zombie)));
        Assert.True(r.In(() => Dm.truthy(zombie.GetComponent(typeof(datum_component_ghost_direct_control)))), "a ghost may take the controlled zombie");

        // the rally sends mindless minions to the clicked tile's neighbourhood; a minion with a player is left to them
        var other = r.In(() => (mob_living_basic_blob_minion_spore)Waiting.NoSleep(om.create_spore(locate(6, 8, 1))));
        r.In(() => other.key = "someone");
        r.In(() => om.rally_spores(locate(12, 2, 1)));
        object dest = r.In(() => ((datum_ai_controller)zombie.ai_controller).blackboard[BB_TRAVEL_DESTINATION]);
        Assert.IsAssignableFrom<turf>(dest);
        Assert.True(r.In(() => get_dist((turf)dest, locate(12, 2, 1))) <= 1);
        Assert.Null(r.In(() => ((datum_ai_controller)other.ai_controller).blackboard[BB_TRAVEL_DESTINATION]));
    }
}
