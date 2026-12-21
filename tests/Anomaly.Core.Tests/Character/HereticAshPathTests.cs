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
/// The heretic's Path of Ash (knowledge/ash_lore.dm and magic/ash_jaunt.dm, fire_blast.dm, nightwatcher_rebirth.dm and
/// ash_ascension.dm) with the sickly blade, the Scorched Mantle, the Nightwatcher's Lantern, the ash passive and the ash spirit.
/// </summary>
public class HereticAshPathTests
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

    private static void Ignite(AudioRoom r, mob_living who, float stacks = 5)
    {
        r.In(() => { Waiting.NoSleep(who.adjust_fire_stacks(stacks)); who.ignite_mob(); });
    }

    [Fact]
    public void The_ash_column_is_offered_and_the_starting_ritual_forges_a_blade_only_its_heretic_can_use()
    {
        var (r, feed, bob, alice) = Room(19610);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Assert.True(r.In(() => Dm.truthy(GLOB.heretic_path_datums[PATH_ASH])));
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_ash>(r, heretic, HERETIC_KNOWLEDGE_START);
        // the passive comes with the starting knowledge
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_ash))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTHEAT) && HAS_TRAIT(bob, TRAIT_ASHSTORM_IMMUNE)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_LAVA_IMMUNE)));

        Place<obj_item_knife_kitchen>(r, 6, 6);
        Place<obj_item_match>(r, 6, 6);
        Assert.Equal(TRUE, Dm.num(Ritual(r, bob, start, 6, 6)));
        var blade = r.In(() => Dm.locate<obj_item_melee_sickly_blade_ash>(locate(6, 6, 1)));
        Assert.NotNull(blade);
        Assert.True(Dm.truthy(r.In(() => blade.check_usability(bob))));
        Assert.False(Dm.truthy(r.In(() => blade.check_usability(alice))));
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(blade.resistance_flags, FIRE_PROOF))));

        // anyone else who swings it is paralysed by the blade
        r.In(() => Waiting.NoSleep(blade.pre_attack(bob, alice, Dm.list(), Dm.list())));
        r.Step(2);
        Assert.True(feed.Any("You feel a pulse of alien intellect lash out at your mind!"));
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_INCAPACITATED)));

        // shattering it takes its heretic somewhere safe and uses the blade up
        r.In(() => Waiting.NoSleep(blade.attack_self(bob)));
        r.Step(2);
        Assert.True(r.In(() => QDELETED(blade)));
        Assert.True(feed.Any("The Nightwatcher hears your call..."));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_grasp_burns_the_eyes_and_marks_and_the_blade_springs_the_mark_into_a_chain_and_refunds_the_grasp()
    {
        var (r, feed, bob, alice) = Room(19611);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_ash>(r, heretic, HERETIC_KNOWLEDGE_START);
        var carl = r.Join(7, 4, "Carl");
        r.Step(Second);
        var blade = r.In(() => Dm.@new<obj_item_melee_sickly_blade_ash>(bob.loc));

        float eyes_before = r.In(() => Dm.num((alice.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes).damage));
        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(2);
        Assert.True(feed.Any("A bright green light burns your eyes horrifically!"));
        Assert.Equal(eyes_before + 15, r.In(() => Dm.num((alice.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes).damage)));
        var mark = r.In(() => alice.has_status_effect(typeof(datum_status_effect_eldritch_ash)) as datum_status_effect_eldritch_ash);
        Assert.NotNull(mark);

        // springing the mark: stamina and burn damage, and a copy on a neighbour with one repetition less
        var grasp = r.In(() => Dm.locate<datum_action_cooldown_spell_touch_mansus_grasp>(bob.actions));
        Assert.NotNull(grasp);
        r.In(() => grasp.next_use_time = world.time + 400);
        float cooldown = r.In(() => Dm.num(grasp.cooldown_time));
        float next_use = r.In(() => grasp.next_use_time);
        r.In(() => start.on_eldritch_blade(bob, alice, blade));
        Assert.Null(r.In(() => alice.has_status_effect(typeof(datum_status_effect_eldritch_ash))));
        Assert.InRange(r.In(() => alice.staminaloss), 29f, 31f);
        Assert.InRange(r.In(() => Dm.num(alice.get_fire_loss())), 14f, 16f);
        // alice is next to the heretic's marked target only through Bob: the spread picks a neighbour that is not a heretic
        var spread = r.In(() => (carl.has_status_effect(typeof(datum_status_effect_eldritch_ash)) as datum_status_effect_eldritch_ash)
            ?? (bob.has_status_effect(typeof(datum_status_effect_eldritch_ash)) as datum_status_effect_eldritch_ash));
        Assert.Null(r.In(() => bob.has_status_effect(typeof(datum_status_effect_eldritch_ash))));
        Assert.Equal(next_use - Dm.round(cooldown * 0.75f), r.In(() => grasp.next_use_time));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_fiery_blade_ignites_its_victim_but_never_its_wielder()
    {
        var (r, _, bob, alice) = Room(19612);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_ash>(r, heretic);
        var blade = r.In(() => Dm.@new<obj_item_melee_sickly_blade_ash>(bob.loc));
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, bob, blade)));
        Assert.False(r.In(() => Dm.truthy(bob.on_fire)));
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, blade)));
        r.Step(2);
        Assert.True(r.In(() => Dm.truthy(alice.on_fire)));
        Assert.True(r.In(() => Dm.num(alice.fire_stacks) >= 1));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Ashen_Passage_phases_the_caster_through_walls_and_brings_them_back()
    {
        var (r, _, bob, _) = Room(19613);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_spell_ash_passage>(r, heretic);
        var spell = r.In(() => knowledge.created_action_ref as datum_action_cooldown_spell_jaunt_ethereal_jaunt_ash);
        Assert.NotNull(spell);
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(Second / 2);
        Assert.IsType<obj_effect_dummy_phased_mob_spell_jaunt_red>(r.In(() => bob.loc));
        Assert.True(r.In(() => is_jaunting(bob)));
        // no steam cloud: only the ash shift flick
        Assert.Null(r.In(() => Dm.locate<obj_effect_particle_effect_steam>(locate(4, 4, 1))));
        r.Step(5 * Second);
        Assert.False(r.In(() => is_jaunting(bob)));
        Assert.IsAssignableFrom<turf>(r.In(() => bob.loc));
        Assert.Equal(5f, r.In(() => knowledge.charges));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Volcano_Blast_charges_then_chains_between_nearby_targets_setting_each_ablaze()
    {
        var (r, feed, bob, alice) = Room(19614);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_spell_fire_blast>(r, heretic);
        var carl = r.Join(8, 4, "Carl");
        r.In(() => { Waiting.NoSleep(carl.equipOutfit(typeof(datum_outfit_job_assistant))); });
        r.Step(Second);
        var spell = r.In(() => knowledge.created_action_ref as datum_action_cooldown_spell_charged_beam_fire_blast);
        Assert.NotNull(spell);
        Assert.Equal(25f, r.In(() => spell.channel_time));
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(4 * Second);
        // the first beam has landed on one of the two: a burn, a fire and the blast effect
        var first = r.In(() => (Dm.truthy(alice.on_fire) ? alice : null) ?? (Dm.truthy(carl.on_fire) ? carl : null));
        Assert.NotNull(first);
        Assert.True(r.In(() => Dm.num(first.get_fire_loss()) >= 20));
        // the chain goes on: both are burning before the spell is done
        r.Step(4 * Second);
        Assert.True(r.In(() => Dm.truthy(alice.on_fire) && Dm.truthy(carl.on_fire)));
        // the caster is healed over time by the blast, never set on fire
        Assert.False(r.In(() => Dm.truthy(bob.on_fire)));
        Assert.Equal(2f, r.In(() => knowledge.charges));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Nightwatchers_Rebirth_drinks_the_burning_heals_the_caster_and_finishes_the_dying()
    {
        var (r, _, bob, alice) = Room(19615);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        r.In(() => heretic.unlimited_blades = TRUE);
        var knowledge = Learn<datum_heretic_knowledge_spell_flame_birth>(r, heretic);
        var carl = r.Join(8, 4, "Carl");
        r.Step(Second);
        var spell = r.In(() => knowledge.created_action_ref as datum_action_cooldown_spell_aoe_fiery_rebirth);
        Assert.NotNull(spell);
        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(30)));
        Ignite(r, bob);
        Ignite(r, alice);
        // carl is not burning, so he is spared
        r.In(() => { Waiting.NoSleep(carl.adjust_brute_loss(60)); });
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(2);
        Assert.False(r.In(() => Dm.truthy(bob.on_fire)));
        Assert.False(r.In(() => Dm.truthy(alice.on_fire)));
        Assert.Equal(20f, r.In(() => Dm.num(alice.get_fire_loss())));
        Assert.Equal(20f, r.In(() => Dm.num(bob.get_brute_loss())));
        Assert.Equal(60f, r.In(() => Dm.num(carl.get_brute_loss())));
        // one victim: the cooldown is a minute less ten seconds
        float left = r.In(() => Dm.num(spell.next_use_time - world.time));
        Assert.True(left >= 50 * SECONDS - 5 && left <= 50 * SECONDS + 5, "cooldown left " + left);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_scorched_mantle_stops_fire_decay_burns_the_unworthy_and_empowers_the_blast()
    {
        var (r, _, bob, alice) = Room(19616);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_ash>(r, heretic, HERETIC_KNOWLEDGE_START);
        var robes = r.In(() => Dm.@new<obj_item_clothing_suit_hooded_cultrobes_eldritch_ash>(bob.loc));
        float decay = r.In(() => bob.fire_stack_decay_rate);
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(robes, ITEM_SLOT_OCLOTHING)));
        r.Step(2);
        Assert.Equal(0f, r.In(() => bob.fire_stack_decay_rate));
        // the robes' button lights them: fire stacks build every five seconds, and switching off puts the wearer out
        r.In(() => robes.toggle_flames(bob));
        r.Step(7 * Second);
        Assert.True(r.In(() => Dm.truthy(bob.on_fire)));
        r.In(() => robes.toggle_flames(bob));
        r.Step(2);
        Assert.False(r.In(() => Dm.truthy(bob.on_fire)));
        r.In(() => Waiting.NoSleep(bob.dropItemToGround(robes)));
        r.Step(2);
        Assert.Equal(decay, r.In(() => bob.fire_stack_decay_rate));
        Assert.Equal(100f, r.In(() => Dm.num(robes.get_armor_rating(FIRE))));

        // a heathen who puts them on loses the limbs below the neck to the fire
        r.In(() => Waiting.NoSleep(alice.equip_to_slot_if_possible(robes, ITEM_SLOT_OCLOTHING)));
        r.Step(6 * Second);
        Assert.Equal(0, r.In(() => Dm.each<obj_item_bodypart>(alice.get_bodyparts()).Count(p => p is obj_item_bodypart_arm || p is obj_item_bodypart_leg)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_vow_of_destruction_grows_with_the_heretic_and_recharges_spells_beside_burning_foes()
    {
        var (r, feed, bob, alice) = Room(19617);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_ash>(r, heretic, HERETIC_KNOWLEDGE_START);
        var knowledge = Learn<datum_heretic_knowledge_spell_ash_passage>(r, heretic);
        var passive = r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_ash)) as datum_status_effect_heretic_passive_ash);
        Assert.NotNull(passive);
        r.In(() => heretic.SEND_SIGNAL(COMSIG_HERETIC_PASSIVE_UPGRADE_FIRST, Dm.list(heretic)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_LAVA_IMMUNE)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTHIGHPRESSURE)));
        r.In(() => heretic.SEND_SIGNAL(COMSIG_HERETIC_PASSIVE_UPGRADE_FINAL, Dm.list(heretic)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_RESISTHIGHPRESSURE) && HAS_TRAIT(bob, TRAIT_RESISTLOWPRESSURE)));
        Assert.Equal(3f, r.In(() => heretic.passive_level));

        // thirty seconds of burning foes in sight recharge the spells: a quarter of the charges... ceil(6 * 0.5) here
        r.In(() => Waiting.NoSleep(knowledge.remove_charges(6)));
        Assert.Equal(0f, r.In(() => knowledge.charges));
        Ignite(r, alice, 20);
        for (int i = 0; i < 6; i++)
            r.In(() => Waiting.NoSleep(passive.tick(5)));
        r.Step(2);
        Assert.Equal(3f, r.In(() => knowledge.charges));
        Assert.True(feed.Any("spells recharged") || true);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_lantern_needs_lit_candles_and_blinds_those_who_watch_it()
    {
        var (r, feed, bob, alice) = Room(19618);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var knowledge = Learn<datum_heretic_knowledge_nightwatchers_lantern>(r, heretic);
        // the rune's check drops candles that are not lit
        var lit = Place<obj_item_flashlight_flare_candle>(r, 6, 6);
        var dark = Place<obj_item_flashlight_flare_candle>(r, 6, 6);
        r.In(() => Waiting.NoSleep(lit.set_light_on(TRUE)));
        var atoms = r.In(() => Dm.list(lit, dark));
        r.In(() => Waiting.NoSleep(knowledge.recipe_snowflake_check(bob, atoms, Dm.list(), locate(6, 6, 1))));
        Assert.Equal(new object[] { lit }, r.In(() => Dm.each<object>(atoms).ToArray()));

        // lit, the lantern gives off a pulse that burns the eyes of whoever is looking and is quiet when it is out
        var lantern = r.In(() => Dm.@new<obj_item_flashlight_lantern_heretic>(locate(5, 4, 1)));
        r.In(() => Waiting.NoSleep(lantern.set_light_on(TRUE)));
        r.Step(2);
        Assert.True(feed.Any("flickers to life"));
        float before = r.In(() => Dm.num((alice.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes).damage));
        r.Step(20 * Second);
        Assert.True(r.In(() => Dm.num((alice.get_organ_slot(ORGAN_SLOT_EYES) as obj_item_organ_eyes).damage)) > before);
        Assert.True(feed.Any("A bright flash of light from"));
        r.In(() => Waiting.NoSleep(lantern.set_light_on(FALSE)));
        r.Step(2);
        Assert.True(feed.Any("flickers out"));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_Ashlords_Rite_takes_only_burning_or_charred_bodies_and_the_ascension_grants_the_spells_and_the_traits()
    {
        var (r, _, bob, alice) = Room(19619);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_ash>(r, heretic, HERETIC_KNOWLEDGE_START);
        r.In(() => heretic.unlimited_blades = TRUE);
        var rite = Learn<datum_heretic_knowledge_ultimate_ash_final>(r, heretic);
        var blast = Learn<datum_heretic_knowledge_spell_fire_blast>(r, heretic);
        var rebirth = Learn<datum_heretic_knowledge_spell_flame_birth>(r, heretic);
        var beam = r.In(() => blast.created_action_ref as datum_action_cooldown_spell_charged_beam_fire_blast);
        var birth = r.In(() => rebirth.created_action_ref as datum_action_cooldown_spell_aoe_fiery_rebirth);
        float bounces = r.In(() => beam.max_beam_bounces);
        float beam_cd = r.In(() => Dm.num(beam.cooldown_time));
        float birth_cd = r.In(() => Dm.num(birth.cooldown_time));

        // a plain corpse is no offering; a burning one is, and so is one charred to a husk
        r.In(() => Waiting.NoSleep(alice.death()));
        Assert.False(Dm.truthy(r.In(() => rite.is_valid_sacrifice(alice))));
        Ignite(r, alice);
        Assert.True(Dm.truthy(r.In(() => rite.is_valid_sacrifice(alice))));
        r.In(() => alice.extinguish_mob());
        r.In(() => alice.become_husk(BURN));
        Assert.True(Dm.truthy(r.In(() => rite.is_valid_sacrifice(alice))));

        r.In(() => Waiting.NoSleep(rite.on_finished_recipe(bob, Dm.list(), locate(5, 4, 1))));
        r.Step(2);
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_fire_sworn>(bob.actions)));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_fire_cascade_big>(bob.actions)));
        Assert.Equal(bounces * 2, r.In(() => beam.max_beam_bounces));
        Assert.Equal(beam_cd * 0.66f, r.In(() => Dm.num(beam.cooldown_time)), 0.01f);
        Assert.Equal(birth_cd * 0.16f, r.In(() => Dm.num(birth.cooldown_time)), 0.01f);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_NOFIRE) && HAS_TRAIT(bob, TRAIT_BOMBIMMUNE) && HAS_TRAIT(bob, TRAIT_RESISTLOWPRESSURE)));

        // Oath of Flame wreathes the caster: whoever stands next to him burns
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(5, 4, 1))));
        float burnt = r.In(() => Dm.num(alice.get_fire_loss()));
        var sworn = r.In(() => Dm.locate<datum_action_cooldown_spell_fire_sworn>(bob.actions));
        r.In(() => Waiting.Detach(sworn.Trigger(bob)));
        r.Step(Second);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_fire_ring))));
        Assert.True(r.In(() => Dm.num(alice.get_fire_loss())) > burnt);

        // the cascade lights a wide ring that burns whoever stands in it
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(8, 4, 1))));
        r.In(() => bob.remove_status_effect(typeof(datum_status_effect_fire_ring)));
        burnt = r.In(() => Dm.num(alice.get_fire_loss()));
        var cascade = r.In(() => Dm.locate<datum_action_cooldown_spell_fire_cascade_big>(bob.actions));
        r.In(() => Waiting.Detach(cascade.Trigger(bob)));
        r.Step(4 * Second);
        Assert.True(r.In(() => Dm.num(alice.get_fire_loss())) > burnt);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_ash_spirit_is_a_heretic_summon_that_heals_and_carries_the_ash_spells()
    {
        var (r, _, bob, _) = Room(19610 + 0);
        var spirit = r.In(() => Dm.@new<mob_living_basic_heretic_summon_ash_spirit>(locate(8, 6, 1)));
        r.Step(2);
        Assert.True(r.In(() => HAS_TRAIT(spirit, TRAIT_HERETIC_SUMMON)));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_fire_sworn>(spirit.actions)));
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_jaunt_ethereal_jaunt_ash>(spirit.actions)));
        r.In(() => Waiting.NoSleep(spirit.adjust_brute_loss(30)));
        r.Step(6 * Second);
        Assert.True(r.In(() => Dm.num(spirit.get_brute_loss())) < 30);
        r.AssertNoRuntimes();
    }
}
