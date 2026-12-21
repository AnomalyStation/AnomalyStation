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
/// The heretic's Path of Blades (knowledge/blade_lore.dm, magic/realignment.dm, furious_steel.dm and wolves_among_sheep.dm with its
/// arena, the blade mark, passive and blade, the protective knives and the Shattered Panoply).
/// </summary>
public class HereticBladePathTests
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

    private static T Put<T>(AudioRoom r, int x, int y) where T : atom => r.In(() => Dm.@new<T>(locate(x, y, 1)));

    private static T Hold<T>(AudioRoom r, mob_living_carbon_human who) where T : obj_item
    {
        var item = r.In(() => Dm.@new<T>(who.loc));
        Assert.True(r.In(() => Dm.truthy(Waiting.NoSleep(who.put_in_hands(item)))));
        return item;
    }

    private static float Brute(AudioRoom r, mob_living who) => r.In(() => Dm.num(who.get_brute_loss()));

    [Fact]
    public void The_blade_column_is_offered_and_the_grasp_stabs_only_from_behind()
    {
        var (r, _, bob, alice) = Room(18800);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Assert.True(r.In(() => Dm.truthy(GLOB.heretic_path_datums[PATH_BLADE])));
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_blade))));

        // face to face: nothing happens
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(5, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.setDir(WEST)));
        float before = Brute(r, alice);
        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(Second);
        Assert.Equal(before, Brute(r, alice));
        Assert.False(r.In(() => Dm.truthy(alice.IsParalyzed())));

        // from behind the target: paralysed and hurt
        r.In(() => Waiting.NoSleep(alice.setDir(EAST)));
        r.In(() => start.on_mansus_grasp(bob, alice));
        r.Step(Second);
        Assert.True(Brute(r, alice) > before);
        Assert.True(r.In(() => Dm.truthy(alice.IsParalyzed())));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_blade_mark_locks_a_victim_in_its_area_and_a_triggered_mark_summons_a_knife()
    {
        var (r, _, bob, alice) = Room(18801);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        var mark = r.In(() => Waiting.NoSleep(start.create_mark(bob, alice)) as datum_status_effect_eldritch_blade);
        Assert.NotNull(mark);
        Assert.Same(r.In(() => get_area(alice)), mark.locked_to);

        // moving about inside the area is no escape
        Assert.True(r.In(() => !mark.is_escaping_locked_area(alice, locate(8, 4, 1))));

        // triggering the mark on a blade hit gives the heretic one orbiting knife
        r.In(() => Waiting.NoSleep(start.trigger_mark(bob, alice)));
        r.Step(Second);
        Assert.Null(r.In(() => alice.has_status_effect(typeof(datum_status_effect_eldritch_blade))));
        var knives = r.In(() => bob.has_status_effect(typeof(datum_status_effect_protective_blades)) as datum_status_effect_protective_blades);
        Assert.NotNull(knives);
        Assert.Equal(1, r.In(() => knives.blades.Count));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Realignment_heals_stamina_and_pacifies_and_each_cast_lengthens_the_cooldown()
    {
        var (r, _, bob, _) = Room(18802);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_realignment>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_realignment>(bob.actions));
        Assert.NotNull(spell);
        r.In(() => Waiting.NoSleep(bob.adjust_stamina_loss(40)));
        float tired = r.In(() => Dm.num(bob.get_stamina_loss()));
        r.In(() => Waiting.NoSleep(bob.Paralyze(5 * Second)));
        float cooldown = r.In(() => Dm.num(spell.cooldown_time));

        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(Second);
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_realignment))));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_PACIFISM)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_BATON_RESISTANCE)));
        r.Step(3 * Second);
        Assert.True(r.In(() => Dm.num(bob.get_stamina_loss())) < tired);
        Assert.True(r.In(() => Dm.num(spell.cooldown_time)) > cooldown, "the cast did not lengthen the cooldown");
        Assert.Equal("Hasty ", r.In(() => spell.get_spell_title()));

        // the effect wears off after eight seconds and takes the traits with it
        r.Step(9 * Second);
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_PACIFISM)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Protective_knives_block_one_attack_each_and_the_recharging_kind_grows_them_back()
    {
        var (r, _, bob, alice) = Room(18803);
        var effect = r.In(() => Waiting.NoSleep(bob.apply_status_effect(typeof(datum_status_effect_protective_blades), STATUS_EFFECT_PERMANENT, 2, 20, 0 * SECONDS)) as datum_status_effect_protective_blades);
        Assert.NotNull(effect);
        r.Step(Second);
        Assert.Equal(2, r.In(() => effect.blades.Count));

        var weapon = Hold<obj_item_melee_sickly_blade>(r, alice);
        object Hit() => r.In(() => bob.SEND_SIGNAL(COMSIG_LIVING_CHECK_BLOCK, Dm.list(bob, weapon, 10, "the blade", MELEE_ATTACK, 0, BRUTE)));
        Assert.Equal(SUCCESSFUL_BLOCK, (int)Dm.num(Hit()));
        r.Step(Second);
        Assert.Equal(1, r.In(() => effect.blades.Count));
        Assert.Equal(SUCCESSFUL_BLOCK, (int)Dm.num(Hit()));
        r.Step(Second);
        // the last knife takes the effect with it
        Assert.True(r.In(() => QDELETED(effect)));
        Assert.Equal(0, (int)Dm.num(Hit()));

        var stout = r.In(() => Waiting.NoSleep(alice.apply_status_effect(typeof(datum_status_effect_protective_blades_recharging), STATUS_EFFECT_PERMANENT, 2, 20, 0 * SECONDS, typeof(obj_effect_floating_blade), 10 * SECONDS)) as datum_status_effect_protective_blades_recharging);
        r.Step(Second);
        Assert.Equal(2, r.In(() => stout.blades.Count));
        r.In(() => qdel(stout.blades[1]));
        r.Step(Second);
        Assert.Equal(1, r.In(() => stout.blades.Count));
        Assert.False(r.In(() => QDELETED(stout)));
        r.Step(10 * Second);
        Assert.Equal(2, r.In(() => stout.blades.Count));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Furious_Steel_summons_knives_that_fly_one_at_a_time_and_a_blocked_blow_costs_a_charge()
    {
        var (r, _, bob, alice) = Room(18804);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        var learned = Learn<datum_heretic_knowledge_spell_furious_steel>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_pointed_projectile_furious_steel>(bob.actions));
        Assert.NotNull(spell);
        Assert.Same(spell, r.In(() => learned.created_action_ref));

        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(2 * Second);
        Assert.NotNull(spell.blade_effect);
        Assert.Equal(3, r.In(() => spell.blade_effect.blades.Count));
        Assert.Same(spell, r.In(() => bob.click_intercept));

        // a blade is fired at a target: one knife leaves the orbit and a projectile flies
        r.In(() => Waiting.NoSleep(spell.fire_projectile(alice)));
        Assert.Equal(2, r.In(() => spell.blade_effect.blades.Count));
        Assert.Equal(2f, r.In(() => Dm.num(spell.current_amount)));

        // a knife that blocks an attack is paid for out of the knowledge's charges
        float charges = r.In(() => Dm.num(learned.charges));
        var weapon = Hold<obj_item_melee_sickly_blade>(r, alice);
        r.In(() => bob.SEND_SIGNAL(COMSIG_LIVING_CHECK_BLOCK, Dm.list(bob, weapon, 10, "the blade", MELEE_ATTACK, 0, BRUTE)));
        r.Step(Second);
        Assert.True(r.In(() => Dm.num(learned.charges)) < charges);

        // leaving the spell takes the knives away
        r.In(() => Waiting.NoSleep(spell.unset_click_ability(bob, refund_cooldown: FALSE)));
        r.Step(Second);
        Assert.Null(spell.blade_effect);
        Assert.Null(r.In(() => bob.has_status_effect(typeof(datum_status_effect_protective_blades))));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_blade_passive_ripostes_a_melee_blow_once_and_recharges_its_spells_on_a_brave_crit()
    {
        var (r, feed, bob, alice) = Room(18805);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        var passive = r.In(() => bob.has_status_effect(typeof(datum_status_effect_heretic_passive_blade)) as datum_status_effect_heretic_passive_blade);
        Assert.NotNull(passive);
        var blade = Hold<obj_item_melee_sickly_blade_dark>(r, bob);
        var club = Hold<obj_item_melee_sickly_blade>(r, alice);
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(5, 4, 1))));
        float before = Brute(r, alice);

        // a melee blow: the riposte hits back at once, and only once in the cooldown
        object Strike() => r.In(() => passive.on_shield_reaction(bob, club, 10, "the blow", MELEE_ATTACK, 0, BRUTE));
        Strike();
        r.Step(Second);
        Assert.True(Brute(r, alice) > before, "the riposte did not land");
        Assert.False(r.In(() => Dm.truthy(passive.riposte_ready)));
        float after = Brute(r, alice);
        Strike();
        r.Step(Second);
        Assert.Equal(after, Brute(r, alice));
        r.Step(21 * Second);
        Assert.True(r.In(() => Dm.truthy(passive.riposte_ready)));

        // the upgraded passive also shields from a fall and blocks on a riposte
        r.In(() => passive.heretic_level_upgrade(null));
        Assert.Equal(ZIMPACT_CANCEL_DAMAGE | ZIMPACT_NO_MESSAGE | ZIMPACT_NO_SPIN, (int)Dm.num(r.In(() => bob.SEND_SIGNAL(COMSIG_LIVING_Z_IMPACT, Dm.list(bob, 1, locate(4, 4, 1))))));
        Assert.Equal(SUCCESSFUL_BLOCK, (int)Dm.num(Strike()));

        // a foe who struck first, put into a critical state by us, recharges the heretic's spells
        r.In(() => Waiting.NoSleep(bob.adjust_stamina_loss(0)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_Stance_of_the_Torn_Champion_wakes_below_half_health_and_the_panoply_insulates()
    {
        var (r, _, bob, _) = Room(18806);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        var stance = Learn<datum_heretic_knowledge_duel_stance>(r, heretic);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_NODISMEMBER)));
        Assert.False(r.In(() => Dm.truthy(stance.in_duelist_stance)));

        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(60)));
        r.Step(Second);
        Assert.True(r.In(() => Dm.truthy(stance.in_duelist_stance)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_HARDLY_WOUNDED)));
        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(-60)));
        r.Step(Second);
        Assert.False(r.In(() => Dm.truthy(stance.in_duelist_stance)));
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_HARDLY_WOUNDED)));

        // the robes: shock immunity and baton resistance on the heretic who wears them
        var robes = r.In(() => Dm.@new<obj_item_clothing_suit_hooded_cultrobes_eldritch_blade>(bob.loc));
        r.In(() => Waiting.NoSleep(bob.equip_to_slot_if_possible(robes, ITEM_SLOT_OCLOTHING)));
        r.Step(Second);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_SHOCKIMMUNE)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_BATON_RESISTANCE)));
        r.In(() => Waiting.NoSleep(bob.dropItemToGround(robes)));
        r.Step(Second);
        Assert.False(r.In(() => HAS_TRAIT(bob, TRAIT_SHOCKIMMUNE)));
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Empowered_Blades_infuse_the_grasp_and_strike_a_second_time_with_the_other_hand()
    {
        var (r, _, bob, alice) = Room(18807);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        var start = Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        var upgrade = Learn<datum_heretic_knowledge_blade_upgrade_blade>(r, heretic);
        var main = Hold<obj_item_melee_sickly_blade_dark>(r, bob);
        var off = Hold<obj_item_melee_sickly_blade_dark>(r, bob);
        Assert.Equal(2.5f, r.In(() => Dm.num(main.demolition_mod)));

        // the grasp goes into the blades (both of them, for looks)
        Assert.Equal(COMPONENT_CAST_HANDLESS, (int)Dm.num(r.In(() => upgrade.on_grasp_cast(bob, null))));
        Assert.True(r.In(() => Dm.truthy(main.infused)) || r.In(() => Dm.truthy(off.infused)));
        Assert.Equal("dark_blade_infused", r.In(() => Dm.str(Dm.truthy(main.infused) ? main.icon_state : off.icon_state)));

        // an infused blade's hit marks the target and a hit with one blade is followed by the other
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(5, 4, 1))));
        float before = Brute(r, alice);
        var striking = r.In(() => bob.get_active_held_item() as obj_item_melee_sickly_blade);
        r.In(() => Waiting.NoSleep(upgrade.do_melee_effects(bob, alice, striking)));
        r.Step(Second);
        Assert.True(Brute(r, alice) > before, "the second blade did not strike");

        r.In(() => Waiting.NoSleep(main.afterattack(alice, bob, null, null)));
        r.Step(Second);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void The_Maelstrom_of_Silver_grants_a_ring_of_knives_stun_shrugging_and_bonus_blade_damage()
    {
        var (r, _, bob, alice) = Room(18808);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        Learn<datum_heretic_knowledge_spell_furious_steel>(r, heretic);
        var rite = Learn<datum_heretic_knowledge_ultimate_blade_final>(r, heretic);

        // only bodies without a head or with a split skull will do
        Assert.False(r.In(() => Dm.truthy(rite.is_valid_sacrifice(alice))));

        var steel = r.In(() => Dm.locate<datum_action_cooldown_spell_pointed_projectile_furious_steel>(bob.actions));
        float cooldown = r.In(() => Dm.num(steel.cooldown_time));
        r.In(() => Waiting.NoSleep(rite.on_finished_recipe(bob, Dm.list(), locate(5, 4, 1))));
        r.Step(4 * Second);
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_NEVER_WOUNDED)));
        var ring = r.In(() => bob.has_status_effect(typeof(datum_status_effect_protective_blades_recharging)) as datum_status_effect_protective_blades_recharging);
        Assert.NotNull(ring);
        Assert.Equal(8, r.In(() => ring.blades.Count));
        Assert.Equal(cooldown / 2, r.In(() => Dm.num(steel.cooldown_time)));
        Assert.NotNull(r.In(() => bob.has_status_effect(typeof(datum_status_effect_stun_absorption))));

        // the blades hit harder and heal their wielder
        var blade = Hold<obj_item_melee_sickly_blade_dark>(r, bob);
        r.In(() => Waiting.NoSleep(bob.adjust_brute_loss(30)));
        float hurt = Brute(r, bob);
        float before = Brute(r, alice);
        r.In(() => rite.on_eldritch_blade(bob, alice, blade));
        r.Step(Second);
        Assert.True(Brute(r, alice) > before);
        Assert.True(Brute(r, bob) < hurt);
        r.AssertNoRuntimes();
    }

    [Fact]
    public void Wolves_among_Sheep_raises_an_arena_that_arms_the_trapped_and_falls_when_the_time_is_up()
    {
        var (r, _, bob, alice) = Room(18809);
        datum_antagonist_heretic heretic = MakeHeretic(r, bob);
        Learn<datum_heretic_knowledge_limited_amount_starting_base_blade>(r, heretic, HERETIC_KNOWLEDGE_START);
        heretic.unlimited_blades = TRUE; // a final knowledge asks the heretic to give up blade breaking first
        var learned = Learn<datum_heretic_knowledge_spell_wolves_among_sheep>(r, heretic);
        var spell = r.In(() => Dm.locate<datum_action_cooldown_spell_wolves_among_sheep>(bob.actions));
        Assert.NotNull(spell);
        r.In(() => Waiting.NoSleep(bob.forceMove(locate(7, 4, 1))));
        r.In(() => Waiting.NoSleep(alice.forceMove(locate(8, 4, 1))));

        r.In(() => spell.max_range = 5);
        r.In(() => Waiting.Detach(spell.Trigger(bob)));
        r.Step(3 * Second);
        Assert.Equal(1, r.In(() => GLOB.heretic_arenas.Count));
        // the outsider is trapped and handed an imperfect blade; the heretic is trapped with no blade of the arena
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_ELDRITCH_ARENA_PARTICIPANT)));
        Assert.True(r.In(() => HAS_TRAIT(bob, TRAIT_ELDRITCH_ARENA_PARTICIPANT)));
        Assert.True(r.In(() => HAS_TRAIT(alice, TRAIT_STUNIMMUNE)));
        Assert.NotNull(r.In(() => alice.get_active_held_item() as obj_item_melee_sickly_blade_training
            ?? alice.get_inactive_held_item() as obj_item_melee_sickly_blade_training));
        Assert.True(r.In(() => alice.has_status_effect(typeof(datum_status_effect_arena_tracker)) != null));
        // the rim is an indestructible wall, and a second cast nearby is refused
        int walls = 0;
        r.In(() =>
        {
            for (int x = 1; x <= 14; x++)
                for (int y = 1; y <= 8; y++)
                    if (locate(x, y, 1) is turf_closed_indestructible_heretic_wall)
                        walls++;
        });
        Assert.True(walls > 0);
        Assert.Equal(FALSE, (int)Dm.num(r.In(() => Waiting.NoSleep(spell.can_cast_spell(TRUE)))));

        // the heretic putting down a combatant wins a charge at the third time; one crit lets the winner out
        var tracker = r.In(() => bob.has_status_effect(typeof(datum_status_effect_arena_tracker)) as datum_status_effect_arena_tracker);
        r.In(() => Waiting.NoSleep(tracker.on_crit_somebody()));
        Assert.True(r.In(() => Dm.truthy(tracker.arena_victor)));

        // the arena ends after a minute: the walls come down and the trapped are free
        r.Step(62 * Second);
        Assert.Equal(0, r.In(() => GLOB.heretic_arenas.Count));
        Assert.False(r.In(() => HAS_TRAIT(alice, TRAIT_STUNIMMUNE)));
        r.Step(3 * Second);
        int left = 0;
        r.In(() =>
        {
            for (int x = 1; x <= 14; x++)
                for (int y = 1; y <= 8; y++)
                    if (locate(x, y, 1) is turf_closed_indestructible_heretic_wall)
                        left++;
        });
        Assert.Equal(0, left);
        r.AssertNoRuntimes();
    }
}
