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
/// The slaughter and laughter demons' antagonist datums and their round-end report (antagonists/wizard/slaughter_antag.dm), the imp
/// (imp_antag.dm), the demon heart that grants a blood crawl to whoever eats it (basic/space_fauna/demon/demon_items.dm), the devil's
/// kiss that makes a demon spit its victim back out of the blood (alcohol_reagents.dm:1075) and the "Slaughter Demon" midround
/// ruleset (dynamic_ruleset_midround.dm:1087).
/// </summary>
public class DemonTests
{
    private static (AudioRoom R, mob_living_carbon_human Bob, Feed Feed) Room(ulong seed)
    {
        var r = new AudioRoom(11, 9, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.Step(Second);
        return (r, bob, feed);
    }

    private static void Eat(AudioRoom r, mob_living_carbon_human bob, obj_item_organ_heart_demon heart)
    {
        r.In(() =>
        {
            Waiting.NoSleep(bob.put_in_hands(heart));
            Waiting.Detach(heart.attack__proc(bob, bob));
        });
        r.Step(2);
    }

    [Fact]
    public void Eating_a_demon_heart_replaces_the_heart_and_grants_a_blood_crawl_once()
    {
        var (r, bob, feed) = Room(19479);
        var heart = r.In(() => Dm.@new<obj_item_organ_heart_demon>(get_turf(bob)));
        Assert.False(InertSeam.IsInertType(typeof(obj_item_organ_heart_demon)));
        Eat(r, bob, heart);
        r.In(() =>
        {
            Assert.Same(heart, bob.get_organ_slot(ORGAN_SLOT_HEART));
            Assert.IsType<datum_action_cooldown_spell_jaunt_bloodcrawl>(Dm.locate_type(typeof(datum_action_cooldown_spell_jaunt_bloodcrawl), bob.actions));
            Assert.False(Dm.truthy(heart.Stop()));
            Assert.True(Dm.truthy(heart.is_beating()));
        });
        Assert.True(feed.Any("you have absorbed the demon's blood-travelling powers!"));
        Assert.NotEmpty(r.Sounds.Of(bob, "sound/effects/magic/demon_consume.ogg"));

        // A second heart does nothing more and is gone.
        var second = r.In(() => Dm.@new<obj_item_organ_heart_demon>(get_turf(bob)));
        Eat(r, bob, second);
        Assert.True(feed.Any("...and you don't feel any different."));
        r.In(() =>
        {
            Assert.True(QDELETED(second));
            Assert.Same(heart, bob.get_organ_slot(ORGAN_SLOT_HEART));
        });

        // Taking the heart out takes the crawl with it.
        r.In(() => Waiting.Detach(heart.Remove(bob)));
        r.Step(2);
        r.In(() => Assert.Null(Dm.locate_type(typeof(datum_action_cooldown_spell_jaunt_bloodcrawl), bob.actions)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_slaughter_demon_report_counts_the_bodies_and_says_whether_it_survived()
    {
        var (r, bob, _) = Room(19480);
        datum_antagonist_slaughter antag = null;
        r.In(() => Waiting.Detach(Go()));
        async DmTask Go() => antag = await bob.mind.add_antag_datum(typeof(datum_antagonist_slaughter)) as datum_antagonist_slaughter;
        r.Step(2);
        Assert.NotNull(antag);
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_slaughter)));
        r.In(() =>
        {
            Assert.Equal("Kill everyone.", ((datum_objective)antag.objectives[1]).explanation_text);
            string report = (string)antag.roundend_report();
            Assert.Contains("did not consume anyone! Shame!!", report);
            Assert.Contains("survived!", report);
            antag.consume_count = 2;
        });
        r.In(() => Waiting.Detach(bob.death()));
        r.Step(2);
        r.In(() =>
        {
            string report = (string)antag.roundend_report();
            Assert.Contains("consumed a total of 2 bodies!", report);
            Assert.Contains("was vanquished!", report);
            Assert.Equal("AntagInfoDemon", antag.ui_name);
            var data = (DmList)Waiting.NoSleep(antag.ui_static_data(bob));
            Assert.True(Dm.truthy(data["explain_attack"]));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_laughter_demon_hugs_and_tickles_and_the_imp_seeks_a_promotion()
    {
        var (r, bob, _) = Room(19481);
        var carl = r.Join(6, 4, "Carl");
        datum_antagonist laughter = null, imp = null;
        async DmTask Go()
        {
            laughter = await bob.mind.add_antag_datum(typeof(datum_antagonist_slaughter_laughter)) as datum_antagonist;
            imp = await carl.mind.add_antag_datum(typeof(datum_antagonist_imp)) as datum_antagonist;
        }
        r.In(() => Waiting.Detach(Go()));
        r.Step(2);
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_slaughter_laughter)));
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_imp)));
        r.In(() =>
        {
            Assert.Equal("Hug and tickle everyone.", ((datum_objective)laughter.objectives[1]).explanation_text);
            Assert.Contains("Laughter demon", (string)laughter.roundend_report());
            Assert.Equal("Try to get a promotion to a higher devilish rank.", ((datum_objective)imp.objectives[1]).explanation_text);
            Assert.Equal("AntagInfoDemon", imp.ui_name);
            var data = (DmList)Waiting.NoSleep(imp.ui_static_data(carl));
            Assert.StartsWith("You're an Imp", (string)data["fluff"]);
            Assert.False(Dm.truthy(data["explain_attack"]));
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void A_devils_kiss_drinker_burns_the_demon_and_is_spat_out_of_the_nearest_blood()
    {
        var (r, _, feed) = Room(19482);
        var victim = r.Dummy(6, 4);
        var demon = r.In(() => Dm.@new<mob_living_basic_demon_slaughter>(locate(8, 6, 1)));
        r.Step(2);
        var blood = r.In(() => Dm.@new<obj_effect_decal_cleanable_blood>(locate(7, 4, 1)));
        r.In(() =>
        {
            var spell = Assert.IsAssignableFrom<datum_action_cooldown_spell_jaunt_bloodcrawl>(
                Dm.locate_type(typeof(datum_action_cooldown_spell_jaunt_bloodcrawl_slaughter_demon), demon.actions));
            var kiss = Dm.@new<datum_reagent_consumable_ethanol_devilskiss>();
            float health = Dm.num(demon.health);
            Assert.True(Dm.eq(COMPONENT_STOP_CONSUMPTION, kiss.on_bloodcrawl_consumed(victim, spell, demon)));
            Assert.Same(get_turf(blood), get_turf(victim));
            Assert.Equal(health - 25, Dm.num(demon.health));
        });
        Assert.Contains(r.Sounds.Heard, h => h.File == "sound/effects/magic/exit_blood.ogg");
        Assert.True(feed.Any("violently expels"));

        // No blood near: the victim appears where it is.
        r.In(() => qdel(blood));
        r.In(() =>
        {
            var spell = (datum_action_cooldown_spell_jaunt_bloodcrawl)Dm.locate_type(typeof(datum_action_cooldown_spell_jaunt_bloodcrawl), demon.actions);
            var here = get_turf(victim);
            Dm.@new<datum_reagent_consumable_ethanol_devilskiss>().on_bloodcrawl_consumed(victim, spell, demon);
            Assert.Same(here, get_turf(victim));
        });
        Assert.True(feed.Any("appears from nowhere, covered in blood!"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_slaughter_demon_ruleset_is_live_with_tg_weight_and_spawns_the_demon_in_blood_at_a_carp_spawn()
    {
        var (r, _, _) = Room(19483);
        Assert.False(InertSeam.IsInertType(typeof(datum_dynamic_ruleset_midround_from_ghosts_slaughter_demon)));
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_slaughter_demon>());
        r.In(() =>
        {
            Assert.Equal(0f, Dm.num(ruleset.weight));
            Assert.Equal(20f, Dm.num(ruleset.min_pop));
            Assert.Equal(1f, Dm.num(ruleset.max_antag_cap));
            Assert.Null(find_space_spawn());
            Dm.@new<obj_effect_landmark_carpspawn>(locate(9, 7, 1));
            var demon = Assert.IsType<mob_living_basic_demon_slaughter>(ruleset.create_ruleset_body());
            var holder = Assert.IsType<obj_effect_dummy_phased_mob_blood>(demon.loc);
            Assert.Same(locate(9, 7, 1), get_turf(holder));
        });
        r.AssertNoRuntimes();
    }
}
