using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The giant spiders (space_fauna/spider/**, antagonists/spiders, mob_spawn/ghost_roles/spider_roles.dm): the castes and their
/// young, growing up (spider.dm:171), the broodmother's wrap (wrap.dm) and eggs (lay_eggs.dm), the egg cluster's ghost role
/// with the mother's directive (spider_roles.dm), the spider antagonist, the changeling's flesh spider eggs and the spider serum.
/// </summary>
public class SpiderTests
{
    private static readonly Type[] Live =
    {
        typeof(mob_living_basic_spider_giant_ambush), typeof(mob_living_basic_spider_giant_guard), typeof(mob_living_basic_spider_giant_scout),
        typeof(mob_living_basic_spider_giant_tangle), typeof(mob_living_basic_spider_giant_tank), typeof(mob_living_basic_spider_giant_breacher),
        typeof(mob_living_basic_spider_giant_tarantula), typeof(mob_living_basic_spider_giant_tarantula_scrawny), typeof(mob_living_basic_spider_giant_midwife),
        typeof(mob_living_basic_spider_growing_spiderling), typeof(mob_living_basic_spider_growing_spiderling_guard), typeof(mob_living_basic_spider_growing_spiderling_ambush),
        typeof(mob_living_basic_spider_growing_spiderling_scout), typeof(mob_living_basic_spider_growing_spiderling_hunter), typeof(mob_living_basic_spider_growing_spiderling_nurse),
        typeof(mob_living_basic_spider_growing_spiderling_tangle), typeof(mob_living_basic_spider_growing_spiderling_tank), typeof(mob_living_basic_spider_growing_spiderling_breacher),
        typeof(mob_living_basic_spider_growing_spiderling_midwife), typeof(mob_living_basic_spider_growing_spiderling_viper), typeof(mob_living_basic_spider_growing_spiderling_tarantula),
        typeof(mob_living_basic_spider_growing_young), typeof(mob_living_basic_spider_growing_young_guard), typeof(mob_living_basic_spider_growing_young_ambush),
        typeof(mob_living_basic_spider_growing_young_scout), typeof(mob_living_basic_spider_growing_young_hunter), typeof(mob_living_basic_spider_growing_young_nurse),
        typeof(mob_living_basic_spider_growing_young_tangle), typeof(mob_living_basic_spider_growing_young_tank), typeof(mob_living_basic_spider_growing_young_breacher),
        typeof(mob_living_basic_spider_growing_young_midwife), typeof(mob_living_basic_spider_growing_young_viper), typeof(mob_living_basic_spider_growing_young_tarantula),
        typeof(mob_living_basic_flesh_spider),
        typeof(obj_structure_spider_eggcluster), typeof(obj_structure_spider_eggcluster_abnormal), typeof(obj_structure_spider_eggcluster_enriched),
        typeof(obj_structure_spider_eggcluster_bloody), typeof(obj_structure_spider_eggcluster_midwife),
        typeof(obj_effect_mob_spawn_ghost_role_spider), typeof(obj_effect_mob_spawn_ghost_role_spider_abnormal), typeof(obj_effect_mob_spawn_ghost_role_spider_enriched),
        typeof(obj_effect_mob_spawn_ghost_role_spider_bloody), typeof(obj_effect_mob_spawn_ghost_role_spider_midwife),
    };

    private static readonly Type[] LiveDatums =
    {
        typeof(datum_action_cooldown_mob_cooldown_wrap), typeof(datum_action_cooldown_mob_cooldown_lay_eggs), typeof(datum_action_cooldown_mob_cooldown_lay_eggs_abnormal),
        typeof(datum_action_cooldown_mob_cooldown_lay_eggs_enriched), typeof(datum_action_cooldown_mob_cooldown_set_spider_directive), typeof(datum_action_cooldown_mob_cooldown_command_spiders),
        typeof(datum_action_cooldown_mob_cooldown_command_spiders_communication_spiders), typeof(datum_action_cooldown_mob_cooldown_command_spiders_warning_spiders),
        typeof(datum_action_cooldown_mob_cooldown_web_effigy), typeof(datum_action_cooldown_mob_cooldown_lay_web_solid_web), typeof(datum_action_cooldown_mob_cooldown_lay_web_web_passage),
        typeof(datum_action_cooldown_mob_cooldown_lay_web_web_reflector), typeof(datum_action_cooldown_mob_cooldown_lay_web_flesh),
        typeof(datum_antagonist_spider), typeof(datum_antagonist_spider_flesh), typeof(datum_objective_spider), typeof(datum_dynamic_ruleset_midround_spiders),
    };

    private static T Action<T>(AudioRoom r, mob owner) where T : datum_action => r.In(() => Dm.locate<T>(owner.actions));

    private static T Still<T>(AudioRoom r, int x, int y) where T : mob_living_basic
    {
        var m = Place<T>(r, x, y);
        r.In(() => qdel(m.ai_controller as datum)); // a still subject
        r.In(() => Waiting.NoSleep(m.forceMove(locate(x, y, 1)))); // back where its AI's first second may have walked it
        return m;
    }

    private static bool RunUntil(AudioRoom r, float deciseconds, Func<bool> done)
    {
        float end = r.In(() => world.time) + deciseconds;
        while (r.In(() => world.time) < end)
        {
            if (r.In(done))
                return true;
            r.Step();
        }
        return r.In(done);
    }

    [Fact]
    public void Every_spider_type_is_live_and_is_made_and_destroyed_cleanly()
    {
        foreach (Type type in Live.Concat(LiveDatums))
            Assert.False(InertSeam.IsInertType(type), type.Name + " is inert");
        var r = new AudioRoom(15, 11, seed: 19830);
        foreach (Type type in Live)
        {
            var made = r.In(() => Dm.@new(type, locate(7, 5, 1)) as atom);
            r.Step(2);
            r.In(() => qdel(made));
            r.Step(2);
        }
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Each_caste_gets_tgs_abilities()
    {
        var r = new AudioRoom(15, 11, seed: 19831);
        var midwife = Still<mob_living_basic_spider_giant_midwife>(r, 3, 3);
        foreach (Type t in new[] { typeof(datum_action_cooldown_mob_cooldown_command_spiders), typeof(datum_action_cooldown_mob_cooldown_lay_eggs),
                     typeof(datum_action_cooldown_mob_cooldown_lay_eggs_abnormal), typeof(datum_action_cooldown_mob_cooldown_lay_eggs_enriched),
                     typeof(datum_action_cooldown_mob_cooldown_lay_web_solid_web), typeof(datum_action_cooldown_mob_cooldown_lay_web_sticky_web),
                     typeof(datum_action_cooldown_mob_cooldown_lay_web_web_passage), typeof(datum_action_cooldown_mob_cooldown_lay_web_web_spikes),
                     typeof(datum_action_cooldown_mob_cooldown_set_spider_directive), typeof(datum_action_cooldown_mob_cooldown_wrap),
                     typeof(datum_action_cooldown_mob_cooldown_lay_web_sealer) })
            Assert.True(r.In(() => Dm.each<datum_action>(midwife.actions).Any(a => a.GetType() == t)), "the broodmother lacks " + t.Name);
        var tank = Still<mob_living_basic_spider_giant_tank>(r, 5, 3);
        Assert.NotNull(Action<datum_action_cooldown_mob_cooldown_lay_web_web_reflector>(r, tank));
        Assert.NotNull(Action<datum_action_cooldown_mob_cooldown_lay_web_web_passage>(r, tank));
        var breacher = Still<mob_living_basic_spider_giant_breacher>(r, 7, 3);
        Assert.NotNull(Action<datum_action_cooldown_mob_cooldown_command_spiders_warning_spiders>(r, breacher));
        var tarantula = Still<mob_living_basic_spider_giant_tarantula>(r, 9, 3);
        Assert.NotNull(tarantula.charge);
        Assert.Same(tarantula, r.In(() => tarantula.charge.owner));
        var guard = Still<mob_living_basic_spider_giant_guard>(r, 11, 3);
        Assert.NotNull(Action<datum_action_cooldown_mob_cooldown_web_effigy>(r, guard));
        var ambush = Still<mob_living_basic_spider_giant_ambush>(r, 3, 7);
        Assert.True(r.In(() => HAS_TRAIT(ambush, TRAIT_STRONG_GRABBER)));
        var scout = Still<mob_living_basic_spider_giant_scout>(r, 5, 7);
        Assert.True(r.In(() => HAS_TRAIT(scout, TRAIT_VENTCRAWLER_ALWAYS)));
        Assert.NotNull(Action<datum_action_cooldown_mob_cooldown_command_spiders_communication_spiders>(r, scout));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_spiderling_grows_into_its_young_spider_and_that_into_its_giant()
    {
        var r = new AudioRoom(15, 11, seed: 19832);
        var spiderling = Still<mob_living_basic_spider_growing_spiderling_guard>(r, 5, 5);
        r.In(() => Waiting.NoSleep(spiderling.grow_up()));
        r.Step(2);
        Assert.True(r.In(() => QDELETED(spiderling)));
        var young = r.In(() => Dm.locate<mob_living_basic_spider_growing_young_guard>(locate(5, 5, 1)));
        Assert.NotNull(young);
        Assert.True(r.In(() => HAS_TRAIT(young, TRAIT_WAS_EVOLVED)));

        r.In(() => Waiting.NoSleep(young.grow_up()));
        r.Step(2);
        var giant = r.In(() => Dm.locate<mob_living_basic_spider_giant_guard>(locate(5, 5, 1)));
        Assert.NotNull(giant);
        Assert.Null(r.In(() => giant.GetComponent(typeof(datum_component_tameable)))); // adults cannot be tamed via snacks
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_broodmother_wraps_a_human_into_a_cocoon_and_feeds_an_enriched_egg_charge()
    {
        var r = new AudioRoom(15, 11, seed: 19833);
        Feed feed = Listen(r);
        r.Join(2, 8, "Witness");
        var midwife = Still<mob_living_basic_spider_giant_midwife>(r, 5, 5);
        mob_living_carbon_human victim = r.Dummy(6, 5);
        var wrap = Action<datum_action_cooldown_mob_cooldown_wrap>(r, midwife);
        var enriched = Action<datum_action_cooldown_mob_cooldown_lay_eggs_enriched>(r, midwife);
        Assert.Equal(0f, enriched.charges);

        r.In(() => Waiting.Detach(wrap.Activate(victim)));
        r.Step(Second);
        Assert.True(feed.Any("begins to secrete a sticky substance around"));
        r.Step(5 * Second); // the 5 s wrap
        var cocoon = Assert.IsType<obj_structure_spider_cocoon>(victim.loc);
        Assert.StartsWith("cocoon_large", cocoon.icon_state);
        Assert.Equal(DEAD, victim.stat);
        Assert.True(r.In(() => HAS_TRAIT(victim, TRAIT_SPIDER_CONSUMED)));
        Assert.Equal(1f, enriched.charges);
        Assert.True(feed.Any("sticks a proboscis into"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Laid_eggs_carry_the_mothers_directive_and_faction_and_ripen()
    {
        var r = new AudioRoom(15, 11, seed: 19834);
        var midwife = Still<mob_living_basic_spider_giant_midwife>(r, 5, 5);
        Action<datum_action_cooldown_mob_cooldown_set_spider_directive>(r, midwife).current_directive = "Guard the kitchen.";
        var lay = Action<datum_action_cooldown_mob_cooldown_lay_eggs>(r, midwife);
        r.In(() => Waiting.Detach(lay.Activate(null)));
        r.Step(5 * Second); // the 4 s do_after
        var cluster = r.In(() => Dm.locate<obj_structure_spider_eggcluster>(locate(5, 5, 1)));
        Assert.NotNull(cluster);
        obj_effect_mob_spawn_ghost_role_spider spawner = cluster.spawner;
        Assert.Same(cluster, spawner.loc);
        Assert.Equal("Guard the kitchen.", spawner.directive);
        Assert.Contains(FACTION_SPIDER, r.In(() => Dm.each<object>(spawner.get_faction() as DmList).Select(Dm.str).ToList()));
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(lay.IsAvailable())))); // already eggs here (and the cooldown)

        Assert.True(RunUntil(r, 30 * Second, () => Dm.truthy(spawner.ready)), "the eggs ripen: " + spawner.amount_grown);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_ghost_hatches_from_ripe_broodmother_eggs_as_a_spider_antagonist_with_its_directive()
    {
        var r = new AudioRoom(15, 11, seed: 19835);
        r.In(() => SSticker.current_state = GAME_STATE_PLAYING);
        var spawner = r.In(() => Dm.@new<obj_effect_mob_spawn_ghost_role_spider_midwife>(locate(7, 5, 1)));
        obj_structure_spider_eggcluster cluster = spawner.egg;
        Assert.IsType<obj_structure_spider_eggcluster_midwife>(cluster);
        r.In(() => spawner.amount_grown = 98);
        Assert.True(RunUntil(r, 5 * Second, () => Dm.truthy(spawner.ready)));

        mob_living_carbon_human body = r.Join(3, 3, "Hatchling");
        client player = body.client;
        r.In(() => body.ghostize(TRUE));
        r.Step(2);
        var ghost = Assert.IsType<mob_dead_observer>(player.mob);
        r.In(() => Waiting.Detach(cluster.attack_ghost(ghost)));
        r.Step(Second);

        var spider = Assert.IsType<mob_living_basic_spider_growing_spiderling_midwife>(r.In(() => player.mob));
        Assert.Equal("Ensure the survival of the spider species and overtake whatever structure you find yourself in.", spider.directive);
        var antag = r.In(() => spider.mind.has_antag_datum(typeof(datum_antagonist_spider))) as datum_antagonist_spider;
        Assert.NotNull(antag);
        string objective = r.In(() => Dm.each<datum_objective>(antag.objectives).Single().explanation_text);
        Assert.Contains("Your queen has given you a directive!", objective);
        Assert.True(r.In(() => QDELETED(cluster)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_changelings_infestation_lays_bloody_eggs_that_hatch_flesh_spiders()
    {
        var r = new AudioRoom(15, 11, seed: 19836);
        var spawner = r.In(() => Dm.@new<obj_effect_mob_spawn_ghost_role_spider_bloody>(locate(7, 5, 1)));
        Assert.IsType<obj_structure_spider_eggcluster_bloody>(spawner.egg);
        Assert.Equal(typeof(datum_antagonist_spider_flesh), spawner.granted_datum);
        Assert.Equal(typeof(mob_living_basic_flesh_spider), r.In(() => spawner.potentialspawns[1]));
        var flesh = Still<mob_living_basic_flesh_spider>(r, 9, 5);
        Assert.NotNull(Action<datum_action_cooldown_mob_cooldown_lay_web_web_spikes>(r, flesh));
        Assert.NotNull(r.In(() => flesh.GetComponent(typeof(datum_component_regenerator))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_spider_serum_turns_its_drinker_into_a_giant_spider_antagonist()
    {
        var r = new AudioRoom(15, 11, seed: 19837);
        mob_living_carbon_human drinker = r.Join(5, 5, "Drinker");
        client player = drinker.client;
        var serum = r.In(() => Dm.@new<datum_reagent_toxin_spider_serum>());
        r.In(() => serum.current_cycle = serum.transformation_cycle);
        r.World.Rng.Reseed(19837, 1);
        r.In(() => Waiting.NoSleep(serum.on_mob_life(drinker, 1f, 1f)));
        r.Step(Second);
        var spider = Assert.IsAssignableFrom<mob_living_basic_spider_giant>(r.In(() => player.mob));
        Assert.NotNull(r.In(() => spider.mind.has_antag_datum(typeof(datum_antagonist_spider))));
        r.AssertNoRuntimes();
    }
}
