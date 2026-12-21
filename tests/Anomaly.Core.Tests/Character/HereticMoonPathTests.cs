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
/// The heretic's Path of Moon (knowledge/moon_lore.dm: the grasp that hides the heretic and maddens the victim, Mind Gate,
/// Lunar Parade, Ringleader's Rise, the moon amulet and robes, the blade's upgrade, the lunatics and the ascension).
/// </summary>
public class HereticMoonPathTests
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
            GLOB.station_levels_cache.len = 1;
            GLOB.station_levels_cache[1] = TRUE;
            SSmapping.z_list = Dm.list(Dm.@new<datum_space_level>(1, "station", Dm.list(Dm.kv(ZTRAIT_STATION, TRUE))));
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

    private static bool Has(AudioRoom r, mob_living who, Type effect) => r.In(() => who.has_status_effect(effect) != null);

    private static float Brain(AudioRoom r, mob_living who) => r.In(() => Dm.num(who.get_organ_loss(ORGAN_SLOT_BRAIN)));

    private static float Sanity(AudioRoom r, mob_living who) => r.In(() => Dm.num(who.mob_mood.sanity));

    private static void SetSanity(AudioRoom r, mob_living who, float to) => r.In(() => Waiting.NoSleep(who.mob_mood.adjust_sanity(to - Dm.num(who.mob_mood.sanity))));

    [Fact]
    public void The_grasp_hides_the_heretic_and_maddens_the_victim_and_the_mark_pacifies_until_hurt()
    {
        var (r, _, bob, alice) = Room(18830);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Assert.True(r.In(() => Dm.truthy(GLOB.heretic_path_datums[PATH_MOON])));
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        Assert.True(Has(r, bob, typeof(datum_status_effect_heretic_passive_moon)));
        Assert.True(r.In(() => Dm.truthy(bob.GetComponent(typeof(datum_component_empathy)))));
        Assert.False(Has(r, bob, typeof(datum_status_effect_moon_grasp_hide)));

        float sanity = Sanity(r, alice);
        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(Second);
        Assert.True(Has(r, bob, typeof(datum_status_effect_moon_grasp_hide)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_UNKNOWN_APPEARANCE)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_SILENT_FOOTSTEPS)));
        Assert.True(Sanity(r, alice) <= sanity - 29);

        // the mark: no hurting a soul until 15 damage came in; the trigger confuses and hurts the mind
        r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_eldritch_moon))));
        var mark = r.In(() => alice.has_status_effect(typeof(datum_status_effect_eldritch_moon)) as datum_status_effect_eldritch_moon);
        Assert.NotNull(mark);
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_PACIFISM)));
        r.In(() => alice.SEND_SIGNAL(COMSIG_MOB_APPLY_DAMAGE, Dm.list(alice, 20f, BRUTE)));
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_PACIFISM)));
        float brain = Brain(r, alice);
        r.In(() => Waiting.NoSleep(mark.on_effect()));
        r.Step(Second);
        Assert.True(Brain(r, alice) >= brain + 25);
        Assert.False(Has(r, alice, typeof(datum_status_effect_eldritch_moon)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_passive_heals_the_brain_and_shuts_out_traumas()
    {
        var (r, _, bob, _) = Room(18831);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        r.In(() => Waiting.NoSleep(bob.adjust_organ_loss(ORGAN_SLOT_BRAIN, 40)));
        var brain = r.In(() => bob.get_organ_slot(ORGAN_SLOT_BRAIN) as obj_item_organ_brain);
        Assert.True(r.In(() => HAS_TRAIT(brain, TRAIT_BRAIN_TRAUMA_IMMUNITY)));
        var passive = r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_moon)) as datum_status_effect_heretic_passive_moon);
        float before = Brain(r, bob);
        r.In(() => Waiting.NoSleep(passive.tick(1f)));
        Assert.True(Brain(r, bob) < before);
        r.In(() => passive.heretic_level_upgrade());
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_SLEEPIMMUNE)));
        r.In(() => passive.heretic_level_final());
        Assert.NotNull(r.In(() => passive.amulet));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_amulet_maddens_the_weak_minded_and_turns_the_blade_into_a_mind_weapon()
    {
        var (r, _, bob, alice) = Room(18832);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        var amulet = r.In(() => Dm.@new<obj_item_clothing_neck_moon_amulet>(bob.loc));
        var blade = r.In(() => Dm.@new<obj_item_melee_sickly_blade_moon>(bob.loc));
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(bob.put_in_hands(blade)))));
        float force = r.In(() => Dm.num(blade.force));
        Assert.True(force > 0);
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(amulet, ITEM_SLOT_NECK)));
        r.Step(Second);
        Assert.Equal(0, r.In(() => Dm.num(blade.force)));
        Assert.Equal(200, r.In(() => Dm.num(blade.armour_penetration)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_THERMAL_VISION)));
        Assert.True(r.In(() => Dm.truthy(Dm.num(Dm.locate<datum_status_effect_heretic_passive_moon>(bob.status_effects)?.amulet_equipped))));

        // a clear mind only loses sanity; an insane one goes berserk
        SetSanity(r, alice, 120);
        float sanity = Sanity(r, alice);
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(amulet.channel_amulet(bob, alice)))));
        Assert.True(Sanity(r, alice) < sanity);
        Assert.False(Has(r, alice, typeof(datum_status_effect_moon_converted)));
        SetSanity(r, alice, 0);
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(amulet.channel_amulet(bob, alice)))));
        r.Step(Second);
        Assert.True(Has(r, alice, typeof(datum_status_effect_moon_converted)));
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_MUTE)));
        Assert.True(r.In(() => Dm.truthy(alice.IsUnconscious())));

        // hitting a maddened mind hurts it; enough damage wakes the victim up again
        float brain = Brain(r, alice);
        r.In(() => Waiting.NoSleep(amulet.channel_amulet(bob, alice)));
        Assert.True(Brain(r, alice) >= brain + 25);
        r.In(() => alice.SEND_SIGNAL(COMSIG_MOB_APPLY_DAMAGE, Dm.list(alice, 80f, BRUTE)));
        r.Step(Second);
        Assert.False(Has(r, alice, typeof(datum_status_effect_moon_converted)));

        // taking the amulet off gives the blade its own numbers back
        r.In(() => Waiting.NoSleep(bob.dropItemToGround(amulet)));
        r.Step(Second);
        Assert.Equal(force, r.In(() => Dm.num(blade.force)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Someone_who_is_not_a_heretic_pays_for_wearing_the_amulet()
    {
        var (r, _, bob, alice) = Room(18833);
        var amulet = r.In(() => Dm.@new<obj_item_clothing_neck_moon_amulet>(alice.loc));
        float sanity = Sanity(r, alice);
        r.In(() => Waiting.NoSleep(alice.equip_to_slot_if_possible(amulet, ITEM_SLOT_NECK)));
        r.Step(Second);
        Assert.True(Sanity(r, alice) <= sanity - 50 + 1);
        // a mindshielded head is only put to sleep
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var heretic_amulet = r.In(() => Dm.@new<obj_item_clothing_neck_moon_amulet>(bob.loc));
        SetSanity(r, bob, 100);
        r.In(() => ADD_TRAIT(alice, TRAIT_MINDSHIELD, "test"));
        SetSanity(r, alice, 0);
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(heretic_amulet.channel_amulet(bob, alice)))));
        Assert.True(Has(r, alice, typeof(datum_status_effect_moon_slept)));
        Assert.False(Has(r, alice, typeof(datum_status_effect_moon_converted)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Mind_gate_blinds_mutes_and_hurts_the_target_and_costs_the_caster_brain()
    {
        var (r, _, bob, alice) = Room(18834);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_mind_gate>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_pointed_mind_gate>(bob.actions));
        Assert.NotNull(spell);
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(spell.is_valid_target(alice)))));
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(spell.is_valid_target(bob.loc)))));
        float own = Brain(r, bob);
        r.In(() => Waiting.NoSleep(spell.cast(alice)));
        r.Step(Second);
        Assert.True(Brain(r, bob) > own);
        Assert.True(Brain(r, alice) >= 30);
        Assert.True(r.In(() => Dm.truthy(alice.is_blind())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Lunar_parade_makes_the_victim_follow_the_projectile_until_hurt_enough()
    {
        var (r, _, bob, alice) = Room(18835);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_moon_parade>(r, heretic);
        Assert.NotNull(r.In(() => Dm.locate<datum_action_cooldown_spell_pointed_projectile_moon_parade>(bob.actions)));
        var shot = r.In(() => Dm.@new<obj_projectile_moon_parade>(bob.loc));
        r.In(() => shot.firer = bob);
        // the caster is phased through; the victim joins the parade
        Assert.Equal(PROJECTILE_PIERCE_PHASE, r.In(() => Waiting.NoSleep(shot.prehit_pierce(bob))));
        float sanity = Sanity(r, alice);
        r.In(() => Waiting.NoSleep(shot.on_hit(alice, 0f, null)));
        r.Step(Second);
        Assert.True(Has(r, alice, typeof(datum_status_effect_moon_parade)));
        Assert.True(Sanity(r, alice) <= sanity - 20 + 1);
        Assert.True(r.In(() => Dm.truthy(alice.GetComponent(typeof(datum_component_leash)))));
        object block = r.In(() => alice.SEND_SIGNAL(COMSIG_MOB_CLIENT_PRE_LIVING_MOVE, Dm.list(alice)));
        Assert.True(r.In(() => Dm.truthy(Dm.bitand(block, COMSIG_MOB_CLIENT_BLOCK_PRE_LIVING_MOVE))));
        r.In(() => alice.SEND_SIGNAL(COMSIG_MOB_APPLY_DAMAGE, Dm.list(alice, 60f, BRUTE)));
        r.Step(Second);
        Assert.False(Has(r, alice, typeof(datum_status_effect_moon_parade)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Ringleaders_rise_summons_clones_that_burst_when_a_stranger_hits_them()
    {
        var (r, _, bob, alice) = Room(18836);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        heretic.unlimited_blades = TRUE;
        Learn<datum_heretic_knowledge_spell_moon_ringleader>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_aoe_moon_ringleader>(bob.actions));
        Assert.NotNull(spell);
        var targets = r.In(() => spell.get_things_to_cast_on(bob));
        Assert.Equal(1, r.In(() => targets.len));
        Assert.Same(alice, r.In(() => targets[1]));

        r.In(() => Waiting.NoSleep(spell.cast(bob)));
        r.Step(Second);
        var clone = r.In(() => Dm.each<mob_living_basic_illusion_shover>(world).FirstOrDefault());
        Assert.NotNull(clone);

        // the heretic's own hands do nothing to it; a stranger's blow sets off the confetti and the mind damage
        float brain = Brain(r, alice);
        r.In(() => clone.SEND_SIGNAL(COMSIG_ATOM_WAS_ATTACKED, Dm.list(clone, bob)));
        Assert.False(r.In(() => QDELETED(clone)));
        r.In(() => clone.SEND_SIGNAL(COMSIG_ATOM_WAS_ATTACKED, Dm.list(clone, alice)));
        r.Step(Second);
        Assert.True(r.In(() => QDELETED(clone)));
        Assert.True(Brain(r, alice) >= brain + 50);
        Assert.False(Brain(r, bob) > 0);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_moon_blade_upgrade_hurts_the_mind_more_when_the_victim_is_insane_or_asleep()
    {
        var (r, _, bob, alice) = Room(18837);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_moon>(r, heretic);
        var blade = r.In(() => Dm.@new<obj_item_melee_sickly_blade_moon>(bob.loc));
        SetSanity(r, alice, 120);
        float brain = Brain(r, alice);
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, blade)));
        r.Step(Second);
        Assert.Equal(brain + 10, Brain(r, alice));
        SetSanity(r, alice, 20);
        brain = Brain(r, alice);
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, blade)));
        r.Step(Second);
        Assert.Equal(brain + 25, Brain(r, alice));
        // a heretic never hurts themselves with it
        brain = Brain(r, bob);
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, bob, blade)));
        Assert.Equal(brain, Brain(r, bob));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_regalia_turns_every_blow_into_brain_damage_and_kills_the_wearer_once_the_brain_is_gone()
    {
        var (r, _, bob, _) = Room(18838);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        var robes = r.In(() => Dm.@new<obj_item_clothing_suit_hooded_cultrobes_eldritch_moon>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(robes, ITEM_SLOT_OCLOTHING)));
        r.Step(Second);
        Assert.True(r.In(() => bob.wear_suit == robes));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_PACIFISM)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_STUNIMMUNE)));

        float brute = r.In(() => Dm.num(bob.get_brute_loss()));
        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(10)));
        Assert.Equal(brute, r.In(() => Dm.num(bob.get_brute_loss())));
        Assert.True(Brain(r, bob) >= 11);
        // the robes cannot be taken off while the brain is hurt
        Assert.False(r.In(() => Dm.truthy(robes.can_mob_unequip(bob))));

        // enough damage ends the heretic's life after the delay; the head goes with it
        r.In(() => Waiting.NoSleep(bob.adjust_organ_loss(ORGAN_SLOT_BRAIN, 400)));
        r.In(() => robes.check_braindeath(bob));
        Assert.True(r.In(() => Dm.truthy(robes.braindead)));
        r.Step(6 * Second);
        Assert.Equal(DEAD, r.In(() => bob.stat));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_ascension_makes_the_crew_into_lunatics_and_blows_up_mindshielded_heads()
    {
        var (r, _, bob, alice) = Room(18839);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_moon>(r, heretic, HERETIC_KNOWLEDGE_START);
        heretic.unlimited_blades = TRUE;
        Learn<datum_heretic_knowledge_blade_upgrade_moon>(r, heretic);
        var rite = Learn<datum_heretic_knowledge_ultimate_moon_final>(r, heretic);

        // the sacrifice needs a brain that is already damaged
        r.In(() => Waiting.NoSleep(alice.death()));
        Assert.False(r.In(() => Dm.truthy(rite.is_valid_sacrifice(alice))));
        r.In(() => Waiting.NoSleep(alice.adjust_organ_loss(ORGAN_SLOT_BRAIN, 60)));
        Assert.True(r.In(() => Dm.truthy(rite.is_valid_sacrifice(alice))));
        r.In(() => Waiting.NoSleep(alice.revive(ADMIN_HEAL_ALL)));
        r.In(() => Waiting.NoSleep(alice.set_organ_loss(ORGAN_SLOT_BRAIN, 0)));
        mob_living_carbon_human carol = r.Join(9, 4, "Carol");
        r.In(() => Waiting.NoSleep(carol.equipOutfit(typeof(datum_outfit_job_assistant))));
        r.Step(Second);

        Assert.True(r.In(() => Dm.truthy(is_station_level(1))), "z 1 is no station level");
        Assert.NotNull(r.In(() => carol.client));
        r.In(() => Waiting.NoSleep(rite.on_finished_recipe(bob, Dm.list(), locate(5, 6, 1) as turf)));
        r.Step(Second);
        Assert.True(r.In(() => bob.mind.has_antag_datum(typeof(datum_antagonist_lunatic_master)) != null));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_MADNESS_IMMUNE)));
        // everyone who is not a heretic and can be reached becomes a lunatic with an amulet and a way to find the ringleader
        foreach (var crew in new[] { alice, carol })
        {
            var lunatic = r.In(() => crew.mind.has_antag_datum(typeof(datum_antagonist_lunatic)) as datum_antagonist_lunatic);
            if (lunatic == null)
                continue; // the manifest-sized cap leaves some of a small crew out
            Assert.Same(bob.mind, r.In(() => lunatic.ascended_heretic));
            Assert.True(r.In(() => Dm.truthy(Dm.locate<datum_action_cooldown_lunatic_track>(crew.actions))));
            Assert.True(r.In(() => IS_HERETIC_OR_MONSTER(crew)));
        }
        Assert.True(r.In(() => alice.mind.has_antag_datum(typeof(datum_antagonist_lunatic)) != null || carol.mind.has_antag_datum(typeof(datum_antagonist_lunatic)) != null));

        // a mindshield or a cult tie is a reason to burst instead of bend
        Assert.False(r.In(() => rite.should_mind_explode(bob)));
        r.In(() => ADD_TRAIT(carol, TRAIT_MINDSHIELD, "test"));
        Assert.True(r.In(() => rite.should_mind_explode(carol)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_lunatics_track_their_ringleader()
    {
        var (r, _, bob, alice) = Room(18839);
        r.In(() => Waiting.NoSleep(bob.mind.add_antag_datum(typeof(datum_antagonist_lunatic_master))));
        var lunatic = r.In(() => Waiting.NoSleep(alice.mind.add_antag_datum(typeof(datum_antagonist_lunatic))) as datum_antagonist_lunatic);
        r.In(() => lunatic.set_master(bob.mind, bob));
        r.Step(Second);
        var track = r.In(() => Dm.locate<datum_action_cooldown_lunatic_track>(alice.actions));
        Assert.NotNull(track);
        Assert.Contains("near", r.In(() => track.generate_balloon_message(bob)));
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(track.Activate(null)))));
        // with no ringleader left, the pull fails
        r.In(() => lunatic.ascended_body = null);
        r.Step(2 * Second);
        Assert.False(r.In(() => Dm.truthy(Waiting.NoSleep(track.Activate(null)))));
        r.AssertNoRuntimes();
    }
}
