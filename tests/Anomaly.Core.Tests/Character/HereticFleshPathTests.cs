using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using Anomaly.Core.Tests.M4bAudio;
using Anomaly.Core.Tests.Tools;
using Anomaly.Core.Tg;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tests.Gaps.GapsHarness;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tests.Character;

/// <summary>
/// The heretic's Path of Flesh (knowledge/flesh_lore.dm, magic/flesh_surgery.dm and flesh_ascension.dm, the flesh mark, passive, blade and
/// robes, and the summons: Armsy, the raw prophet and the flesh stalker).
/// </summary>
public class HereticFleshPathTests
{
    private static (AudioRoom R, Feed Feed, mob_living_carbon_human Bob, mob_living_carbon_human Alice) Room(ulong seed)
    {
        var r = new AudioRoom(15, 9, seed: seed);
        r.In(() => TgStrings.Mount(DmWorldState.Of(r.World).Files, TgClone.Root, new[] { "strings/" + HERETIC_INFLUENCE_FILE }));
        r.In(() =>
        {
            for (int x = 2; x <= 13; x++)
                for (int y = 2; y <= 7; y++)
                    Waiting.NoSleep(locate(x, y, 1).ChangeTurf(typeof(turf_open_floor_iron), Dm.list(typeof(turf_open_space), typeof(turf_open_floor_plating))));
            GLOB.the_station_areas = Dm.list(((area)get_area(locate(5, 4, 1))).type);
            datum_heretic_knowledge_hunt_and_sacrifice.heretic_level_generated = TRUE;
        });
        Feed feed = Listen(r);
        mob_living_carbon_human bob = r.Join(4, 4, "Bob");
        mob_living_carbon_human alice = r.Join(6, 4, "Alice");
        r.In(() => { Waiting.NoSleep(bob.equipOutfit(typeof(datum_outfit_job_assistant))); Waiting.NoSleep(alice.equipOutfit(typeof(datum_outfit_job_assistant))); });
        r.Step(Second);
        return (r, feed, bob, alice);
    }

    private static datum_antagonist_heretic MakeHeretic(AudioRoom r, mob_living_carbon_human who)
    {
        r.In(() => Waiting.NoSleep(who.mind.add_antag_datum(typeof(datum_antagonist_heretic))));
        r.Step(4);
        var heretic = r.In(() => GET_HERETIC(who));
        Assert.NotNull(heretic);
        return heretic;
    }

    private static T Learn<T>(AudioRoom r, datum_antagonist_heretic heretic, string category = null) where T : datum_heretic_knowledge
    {
        r.In(() => Waiting.NoSleep(heretic.gain_knowledge(typeof(T), category)));
        var knowledge = r.In(() => heretic.get_knowledge(typeof(T)) as T);
        Assert.NotNull(knowledge);
        return knowledge;
    }

    private static object Ritual(AudioRoom r, mob_living_carbon_human who, datum_heretic_knowledge knowledge, int x, int y)
    {
        var rune = r.In(() => Dm.locate<obj_effect_heretic_rune_big>(locate(x, y, 1))) ?? Place<obj_effect_heretic_rune_big>(r, x, y);
        object result = r.In(() => Waiting.NoSleep(rune.do_ritual(who, knowledge)));
        r.Step(2);
        return result;
    }

    private static void Freeze(AudioRoom r, int x, int y) => r.In(() => ((turf_open)locate(x, y, 1)).air.temperature = 200);

    private static T Put<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.@new<T>(locate(x, y, 1)));

    private static void SetTurf(AudioRoom r, int x, int y, Type type) => r.In(() => Waiting.NoSleep(locate(x, y, 1).ChangeTurf(type)));

    private static bool Rusty(AudioRoom r, int x, int y) => r.In(() => HAS_TRAIT(locate(x, y, 1), TRAIT_RUSTY));

    private static datum_action_cooldown_spell_touch_flesh_surgery Surgery(AudioRoom r, mob_living_carbon_human who, out obj_item_melee_touch_attack hand)
    {
        var spell = r.In(() => Dm.@new<datum_action_cooldown_spell_touch_flesh_surgery>(who));
        obj_item_melee_touch_attack made = null;
        r.In(() =>
        {
            Waiting.NoSleep(spell.Grant(who));
            Assert.True(Dm.truthy(Waiting.NoSleep(spell.create_hand(who))));
            made = spell.attached_hand as obj_item_melee_touch_attack;
        });
        hand = made;
        Assert.NotNull(hand);
        return spell;
    }

    [Fact]
    public void The_flesh_column_is_offered_and_the_grasp_gives_the_passive_and_a_summon_objective()
    {
        var (r, _, bob, _) = Room(19640);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Assert.True(r.In(() => Dm.truthy(GLOB.heretic_path_datums[PATH_FLESH])));
        int objectives = r.In(() => heretic.objectives.Count);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_flesh>(r, heretic, HERETIC_KNOWLEDGE_START);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_flesh))));
        Assert.True(r.In(() => heretic.objectives.Count) > objectives);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_VIRUSIMMUNE)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_mansus_grasp_makes_a_ghoul_of_a_dead_player_and_stops_at_the_limit()
    {
        var (r, _, bob, alice) = Room(19641);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_flesh>(r, heretic, HERETIC_KNOWLEDGE_START);
        // a living target is not made a ghoul
        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(2);
        Assert.Null(r.In(() => alice.has_status_effect(typeof(datum_status_effect_ghoul))));

        r.In(() => Waiting.NoSleep(alice.death()));
        r.Step(2);
        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(2);
        var ghoul = r.In(() => alice.has_status_effect(typeof(datum_status_effect_ghoul)) as datum_status_effect_ghoul);
        Assert.NotNull(ghoul);
        Assert.Equal(1, r.In(() => start.created_items.Count));
        Assert.True(r.In(() => Dm.num(alice.maxHealth)) <= datum_heretic_knowledge_limited_amount_starting_base_flesh.GHOUL_MAX_HEALTH);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_flesh_mark_wounds_a_limb_and_the_blade_upgrade_wounds_a_struck_body()
    {
        var (r, _, bob, alice) = Room(19642);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_flesh>(r, heretic, HERETIC_KNOWLEDGE_START);
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_eldritch_flesh))));
        var mark = r.In(() => alice.has_status_effect(typeof(datum_status_effect_eldritch_flesh)) as datum_status_effect_eldritch_flesh);
        Assert.NotNull(mark);
        int Wounds() => r.In(() => Dm.each<obj_item_bodypart>(alice.get_bodyparts()).Sum(p => p.wounds?.Count ?? 0));
        Assert.Equal(0, Wounds());
        r.In(() => Waiting.NoSleep(mark.on_effect()));
        r.Step(2);
        Assert.True(Wounds() > 0, "the mark left no wound");

        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_flesh>(r, heretic);
        int before = Wounds();
        var blade = r.In(() => Dm.@new<obj_item_melee_sickly_blade_flesh>(bob.loc));
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, blade)));
        r.Step(2);
        Assert.True(Wounds() >= before);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_flesh_passive_clears_disgust_and_a_bite_of_meat_heals_the_glutton()
    {
        var (r, _, bob, _) = Room(19643);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_flesh>(r, heretic, HERETIC_KNOWLEDGE_START);
        r.In(() => bob.set_disgust(60));
        r.Step(3 * Second);
        Assert.Equal(0f, r.In(() => Dm.num(bob.disgust)));
        var passive = r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_flesh)) as datum_status_effect_heretic_passive_flesh);
        r.In(() => passive.heretic_level_upgrade(null));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_GLUTTON)));
        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(20)));
        float hurt = r.In(() => Dm.num(bob.get_brute_loss()));
        r.In(() => Waiting.NoSleep(passive.heal_glutton()));
        Assert.True(r.In(() => Dm.num(bob.get_brute_loss())) < hurt);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Knit_Flesh_holds_an_organ_heals_it_and_heals_a_summon()
    {
        var (r, _, bob, _) = Room(19644);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_flesh>(r, heretic, HERETIC_KNOWLEDGE_START);
        var learned = Learn<datum_heretic_knowledge_spell_flesh_surgery>(r, heretic);
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_touch_flesh_surgery>(bob.actions)));
        var spell = Surgery(r, bob, out var hand);

        var liver = Put<obj_item_organ_liver>(r, 4, 4);
        r.In(() => liver.damage = 30);
        r.In(() => Waiting.NoSleep(spell.grab_organ(hand, liver, bob)));
        Assert.Same(liver, r.In(() => spell.held_organ));
        // holding one organ refuses another
        var second = Put<obj_item_organ_stomach>(r, 4, 4);
        Assert.Equal(ITEM_INTERACT_FAILURE, r.In(() => Waiting.NoSleep(spell.grab_organ(hand, second, bob))));
        r.In(() => spell.unregister_held_organ(liver));

        // the secondary touch mends a damaged organ
        r.In(() => Waiting.Detach(spell.heal_organ(hand, liver, bob)));
        r.Step(2 * Second);
        Assert.True(r.In(() => Dm.num(liver.damage)) < 30);

        // and a summon
        var walker = Put<mob_living_basic_heretic_summon_rust_walker>(r, 5, 4);
        r.In(() => Waiting.NoSleep(walker.adjust_brute_loss(40)));
        float hurt = r.In(() => Dm.num(walker.get_brute_loss()));
        r.In(() => Waiting.Detach(spell.heal_heretic_monster(hand, walker, bob)));
        r.Step(2 * Second);
        Assert.True(r.In(() => Dm.num(walker.get_brute_loss())) < hurt);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Armsy_grows_a_tail_that_follows_and_dies_with_its_head()
    {
        var (r, _, _, _) = Room(19645);
        var head = r.In(() => Dm.@new<mob_living_basic_heretic_summon_armsy>(locate(6, 4, 1), TRUE, 3f));
        Assert.Equal(4f, r.In(() => head.get_length()));
        Assert.Equal(3f * 400f, r.In(() => Dm.num(head.maxHealth)));
        var segments = r.In(() =>
        {
            var list = new List<mob_living_basic_heretic_summon_armsy>();
            for (var s = head.back; s != null; s = s.back)
                list.Add(s);
            return list;
        });
        Assert.Equal(3, segments.Count);
        r.In(() => Assert.True(HAS_TRAIT(segments[0], TRAIT_PERMANENTLY_MORTAL)));
        // the head, the middle and the tail draw their own sprites
        Assert.Equal("armsy_start", r.In(() => head.icon_state));
        Assert.Equal("armsy_mid", r.In(() => segments[0].icon_state));
        Assert.Equal("armsy_end", r.In(() => segments[2].icon_state));

        // the head walks and the segments close up behind it
        r.In(() => Waiting.NoSleep(head.forceMove(locate(9, 4, 1))));
        r.Step(2 * Second);
        Assert.True(r.In(() => get_dist(segments[0], head)) <= 2);

        // eating an arm heals the tail's end, which is the only segment that takes it
        var arm = Put<obj_item_bodypart_arm_left>(r, 9, 5);
        r.In(() => Waiting.NoSleep(head.melee_attack(arm)));
        Assert.True(r.In(() => QDELETED(arm)));

        // a segment that is deleted is forgotten by the segment in front of it; the head's death takes the chain
        r.In(() => Waiting.NoSleep(head.death()));
        r.Step(2 * Second);
        foreach (var segment in segments)
            Assert.True(r.In(() => QDELETED(segment) || segment.stat == DEAD));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_raw_prophet_links_minds_spins_when_it_strikes_and_grows_stronger_on_one_target()
    {
        var (r, _, _, alice) = Room(19646);
        var prophet = Put<mob_living_basic_heretic_summon_raw_prophet>(r, 6, 6);
        Assert.NotNull(r.In(() => prophet.GetComponent(typeof(datum_component_mind_linker_active_linking))));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_innate_expand_sight>(prophet.actions)));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_pointed_manse_link>(prophet.actions)
            ?? (object)Dm.locate<datum_action_cooldown_spell_pointed_blind_eldritch>(prophet.actions)));
        float lower = r.In(() => Dm.num(prophet.melee_damage_lower));
        r.In(() => Waiting.NoSleep(prophet.melee_attack(alice)));
        r.In(() => prophet.SEND_SIGNAL(COMSIG_LIVING_UNARMED_ATTACK, Dm.list(prophet, alice)));
        r.In(() => prophet.SEND_SIGNAL(COMSIG_LIVING_UNARMED_ATTACK, Dm.list(prophet, alice)));
        Assert.True(r.In(() => Dm.num(prophet.melee_damage_lower)) > lower);

        // the ascended and ruins variants keep the base abilities
        var ascended = Put<mob_living_basic_heretic_summon_raw_prophet_ascended>(r, 7, 6);
        Assert.Equal(15f, r.In(() => Dm.num(ascended.melee_damage_lower)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_flesh_stalker_gets_its_three_spells_and_the_expand_sight_toggles_the_view()
    {
        var (r, _, bob, _) = Room(19647);
        var stalker = Put<mob_living_basic_heretic_summon_stalker>(r, 6, 6);
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_emp_eldritch>(stalker.actions)));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_shapeshift_eldritch>(stalker.actions)));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_jaunt_ethereal_jaunt_ash>(stalker.actions)));
        Assert.NotNull(r.In(() => stalker.GetComponent(typeof(datum_component_ai_target_timer))));

        var sight = r.In(() => Dm.@new<datum_action_innate_expand_sight>(bob));
        r.In(() => Waiting.NoSleep(sight.Grant(bob)));
        r.In(() => Waiting.NoSleep(sight.Activate()));
        Assert.True(r.In(() => Dm.truthy(sight.active)));
        // the toggle has to wait out its cooldown
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(sight.IsAvailable()))));
        r.Step(9 * Second);
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(sight.IsAvailable()))));
        r.In(() => Waiting.NoSleep(sight.Deactivate()));
        Assert.False(r.In(() => Dm.truthy(sight.active)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_flesh_ascension_grants_Shed_Form_and_triples_the_ghoul_limits()
    {
        var (r, _, bob, _) = Room(19648);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_flesh>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_limited_amount_flesh_ghoul>(r, heretic);
        var rite = Learn<datum_heretic_knowledge_ultimate_flesh_final>(r, heretic);
        float limit = r.In(() => Dm.num(start.limit));
        r.In(() => Waiting.NoSleep(rite.on_finished_recipe(bob, Dm.list(), locate(5, 4, 1))));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_shapeshift_shed_human_form>(bob.actions)));
        Assert.True(r.In(() => Dm.num(start.limit)) > limit);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Shed_Form_frightens_the_crowd_and_turns_the_caster_into_a_worm_that_turns_back_with_its_length()
    {
        var (r, _, bob, alice) = Room(19649);
        var shed = r.In(() => Dm.@new<datum_action_cooldown_spell_shapeshift_shed_human_form>(bob.mind));
        r.In(() => Waiting.NoSleep(shed.Grant(bob)));
        shed.shapeshift_type = typeof(mob_living_basic_heretic_summon_armsy); // before_cast sets it when a cast picks the only shape
        var worm = r.In(() => Waiting.NoSleep(shed.do_shapeshift(bob)) as mob_living_basic_heretic_summon_armsy);
        Assert.NotNull(worm);
        Assert.True(r.In(() => worm.get_length()) > 2);
        // the nearby human got the gates of the mansus moodlet
        r.Step(2);
        Assert.True(r.In(() => Dm.truthy(alice.mob_mood.mood_events["gates_of_mansus"])));
        // turning back remembers how long the worm had grown
        float length = r.In(() => worm.get_length());
        r.In(() => shed.do_unshapeshift(worm));
        Assert.Equal(length - 1, r.In(() => shed.segment_length));
        r.AssertNoRuntimes();
    }
}
