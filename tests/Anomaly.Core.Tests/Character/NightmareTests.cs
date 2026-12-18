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
/// The nightmare antagonist (antagonists/nightmare/nightmare.dm): its fluff objective, its job and its dulled moods; the Terrorize
/// spell its brain grants only to an antagonist (nightmare_organs.dm:27, spell_types/pointed/terrorize.dm) and the terror it puts on a
/// victim in the dark (status_effects/debuffs/terrified.dm, the fearful component's terrified darkness source); and the "Nightmare"
/// midround ruleset's role (dynamic_ruleset_midround.dm:526).
/// </summary>
public class NightmareTests
{
    private static (AudioRoom R, mob_living_carbon_human Bob, Feed Feed) Room(ulong seed)
    {
        var r = new AudioRoom(11, 9, seed: seed);
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        r.In(() => (get_area(locate(4, 4, 1)) as area).requires_power = FALSE);
        r.Step(Second);
        return (r, bob, feed);
    }

    /// <summary>The toy room's turfs carry no lighting mark and count as lit; a marked turf with no light source is dark.</summary>
    private static void Darken(AudioRoom r, atom around)
        => r.In(() =>
        {
            foreach (turf t in Dm.each<turf>(Builtins.range(1, around)))
                t.dm_lighting_object = TRUE;
        });

    private static datum_antagonist_nightmare MakeNightmare(AudioRoom r, mob_living_carbon_human bob)
    {
        datum_antagonist_nightmare antag = null;
        async DmTask Go()
        {
            antag = await bob.mind.add_antag_datum(typeof(datum_antagonist_nightmare)) as datum_antagonist_nightmare;
            bob.set_species(typeof(datum_species_shadow_nightmare));
        }
        r.In(() => Waiting.Detach(Go()));
        r.Step(2);
        return antag;
    }

    [Fact]
    public void A_nightmare_antagonist_has_its_fluff_objective_job_and_dulled_moods()
    {
        var (r, bob, _) = Room(19470);
        float before = r.In(() => bob.mob_mood.mood_modifier);
        var antag = MakeNightmare(r, bob);
        Assert.NotNull(antag);
        Assert.False(InertSeam.IsInertType(typeof(datum_antagonist_nightmare)));
        r.In(() =>
        {
            var objective = Assert.IsType<datum_objective_nightmare_fluff>(Assert.Single(Dm.each(antag.objectives)));
            Assert.False(string.IsNullOrEmpty(objective.explanation_text));
            Assert.NotEqual("Nothing", objective.explanation_text);
            Assert.True(Dm.truthy(objective.check_completion()));
            Assert.IsType<datum_job_nightmare>(bob.mind.assigned_role);
            Assert.Equal(before - 1, bob.mob_mood.mood_modifier);
            Assert.Equal("AntagInfoNightmare", antag.ui_name);
        });
        r.In(() => Waiting.Detach(bob.mind.remove_antag_datum(typeof(datum_antagonist_nightmare))));
        r.Step(2);
        Assert.Equal(before, r.In(() => bob.mob_mood.mood_modifier));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Only_a_nightmare_antagonist_gets_terrorize_from_its_brain()
    {
        var (r, bob, _) = Room(19471);
        var carl = r.Join(6, 4, "Carl");
        r.In(() => carl.set_species(typeof(datum_species_shadow_nightmare)));
        MakeNightmare(r, bob);
        r.In(() =>
        {
            var brain = Assert.IsType<obj_item_organ_brain_shadow_nightmare>(bob.get_organ_slot(ORGAN_SLOT_BRAIN));
            Assert.NotNull(brain.terrorize_spell);
            Assert.Same(bob, brain.terrorize_spell.owner);
            var carlBrain = Assert.IsType<obj_item_organ_brain_shadow_nightmare>(carl.get_organ_slot(ORGAN_SLOT_BRAIN));
            Assert.Null(carlBrain.terrorize_spell);
            Assert.NotNull(carlBrain.our_jaunt);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Shadow_walk_says_it_is_not_dark_enough_only_on_a_cast_attempt()
    {
        var (r, bob, feed) = Room(19487);
        MakeNightmare(r, bob);
        var jaunt = r.In(() => ((obj_item_organ_brain_shadow_nightmare)bob.get_organ_slot(ORGAN_SLOT_BRAIN)).our_jaunt);
        Assert.NotNull(jaunt);
        static int Warnings(Feed feed) => feed.Chat.Count(line => line.Html?.Contains("It isn't dark enough here!") == true);
        // the availability check (the action button's update) is quiet: IsAvailable's feedback defaults to FALSE (action.dm, spell.dm:130)
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(jaunt.IsAvailable()))));
        r.In(() => Waiting.NoSleep(jaunt.build_all_button_icons()));
        r.Step(Second);
        Assert.Equal(0, Warnings(feed));
        // a click on the button is a cast attempt: it says why it fails
        r.In(() => Waiting.Detach(jaunt.Trigger(bob)));
        r.Step(1);
        Assert.Equal(1, Warnings(feed));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Terrorize_needs_a_human_in_the_dark()
    {
        var (r, bob, _) = Room(19472);
        var victim = r.Dummy(6, 4);
        var cat = r.In(() => Dm.@new<mob_living_basic_pet_cat>(locate(6, 6, 1)));
        MakeNightmare(r, bob);
        var spell = r.In(() => ((obj_item_organ_brain_shadow_nightmare)bob.get_organ_slot(ORGAN_SLOT_BRAIN)).terrorize_spell);
        // lit: refused
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(spell.is_valid_target(victim)))));
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(spell.is_valid_target(cat)))));
        Darken(r, victim);
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(spell.is_valid_target(victim)))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Terrorize_fills_its_victim_with_terror_and_a_second_cast_keeps_it()
    {
        var (r, bob, feed) = Room(19473);
        var victim = r.Join(6, 4, "Vic");
        MakeNightmare(r, bob);
        var spell = r.In(() => ((obj_item_organ_brain_shadow_nightmare)bob.get_organ_slot(ORGAN_SLOT_BRAIN)).terrorize_spell);
        Darken(r, victim);
        r.In(() => Waiting.Detach(spell.cast(victim)));
        r.Step(1);
        datum_component_fearful fear = null;
        float first = 0;
        r.In(() =>
        {
            Assert.NotNull(victim.has_status_effect(typeof(datum_status_effect_terrified)));
            fear = victim.GetComponent(typeof(datum_component_fearful)) as datum_component_fearful;
            Assert.NotNull(fear);
            Assert.Contains(Dm.each(fear.terror_handlers), h => h is datum_terror_handler_simple_source_nyctophobia_terrified);
            first = Dm.num(fear.terror_buildup);
            // tg's Initialize sets the initial 100 and the first on_source_add adds it again (fearful.dm:27, :55)
            Assert.True(first >= 200 - 5, "initial terror: " + first);
        });
        Assert.Contains(feed.Chat, line => line.Html?.Contains("The darkness closes in around you") == true);
        r.In(() => Waiting.Detach(spell.cast(victim)));
        r.Step(1);
        // the refresh's stack of 135 is tg's "jank way": AddComponentFrom with the source already registered returns before
        // on_source_add (_component.dm:370, allow_source_update is FALSE), so the terror stays where it was
        r.In(() =>
        {
            Assert.NotNull(victim.has_status_effect(typeof(datum_status_effect_terrified)));
            Assert.Same(fear, victim.GetComponent(typeof(datum_component_fearful)));
            Assert.True(Dm.num(fear.terror_buildup) <= first && Dm.num(fear.terror_buildup) >= first - 5, "terror after the second cast: " + fear.terror_buildup);
        });
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_nightmare_ruleset_is_live_with_tg_weight_and_min_pop_and_its_role_makes_a_nightmare()
    {
        var (r, bob, _) = Room(19474);
        var ruleset = r.In(() => Dm.@new<datum_dynamic_ruleset_midround_from_ghosts_nightmare>());
        Assert.False(InertSeam.IsInertType(typeof(datum_dynamic_ruleset_midround_from_ghosts_nightmare)));
        r.In(() =>
        {
            Assert.Equal(5f, Dm.num(ruleset.weight));
            Assert.Equal(15f, Dm.num(ruleset.min_pop));
            Assert.Equal(1f, Dm.num(ruleset.max_antag_cap));
            Assert.False(Dm.truthy(Waiting.NoSleep(ruleset.apply_prefs_to_body(bob))));
        });
        r.AssertNoRuntimes();
    }
}
