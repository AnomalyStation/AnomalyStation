// Translated from tgstation (snapshot 1d99bd7f): code/modules/religion/dreams/dream_portent.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_religion_dreams_dream_portent;

namespace Anomaly.Core.Tg;

// The whole file: the dream sect's portent rite (the chaplain falls asleep and dreams a portent of the round's state), its moods, the
// specific portent dream and the vague portent the sect's sleepers may dream. The var blocks are generated (D111).

// tg: code/modules/religion/dreams/dream_portent.dm:1
public partial class datum_religion_rites_dream_portent : datum_religion_rites
{
    // tg: code/modules/religion/dreams/dream_portent.dm:10
    public override async DmTask New(params object[] __extra)
    {
        await base.New(__extra);
        ritual_invocations = Dm.list(
            I18n.T(Tx.o_great_shepherd_grant_me_a_vision, GLOB.deity),
            I18n.T(Tx.that_our_flock_may_persevere_through_the));
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:17
    public override object can_afford(mob_living user = null)
    {
        if (!Dm.truthy(base.can_afford(user)))
            return FALSE;
        if (!iscarbon(user))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_are_not_the_sort_of_creature)));
            return FALSE;
        }
        return TRUE;
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:25
    public override async DmTask<object> invoke_effect(mob_living user = null, atom religious_tool = null)
    {
        if (!Dm.truthy(await user.SetSleeping(10 * SECONDS)))
        {
            to_chat(user, span_warning(I18n.T(Tx.you_fail_to_fall_asleep)));
            return FALSE;
        }

        user.visible_message(span_notice(I18n.T(Tx.suddenly_falls_into_a_deep_slumber_eyes, user, user.p_their())));
        await user.adjust_drowsiness(30 * SECONDS);
        return await base.invoke_effect(user, religious_tool);
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:34
    public override async DmTask post_invoke_effects(mob_living user = null, atom religious_tool = null)
    {
        await base.post_invoke_effects(user, religious_tool);
        RegisterSignal(user, COMSIG_PRE_DREAMING, nameof(add_portent));
        RegisterSignal(user, COMSIG_START_DREAMING, nameof(check_portent));
        RegisterSignal(user, COMSIG_END_DREAMING, nameof(end_portent));
        RegisterSignal(user, COMSIG_MOB_APPLY_DAMAGE, nameof(interrupt_portent));
        _addtimer(Dm.@new<datum_callback>(this, nameof(force_dream), user), rand(2, 5) * SECONDS, TIMER_DELETE_ME, file: "code/modules/religion/dreams/dream_portent.dm", line: 40); // force the dream to start immediately
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:42
    public virtual void force_dream(mob_living dreamer = null)
    {
        if (!iscarbon(dreamer) || HAS_TRAIT(dreamer, TRAIT_DREAMING))
            return; // dreamed naturally already
        ((mob_living_carbon)dreamer).dream();
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:47
    [SignalHandler]
    public virtual void add_portent(mob_living dreamer = null, DmList dream_pool = null)
    {
        // removes any pre-existing vague portents in the dream pool so we can give the real deal
        foreach (datum_dream_random_vague_portent existing in Dm.each<datum_dream_random_vague_portent>(dream_pool))
            Dm.remove(ref dream_pool, existing);

        dream_pool[Dm.@new<datum_dream_specific_portent>()] = 2000f;
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:56
    [SignalHandler]
    public virtual void check_portent(mob_living dreamer = null, datum_dream current_dream = null)
    {
        if (current_dream is datum_dream_specific_portent)
            return;

        to_chat(dreamer, span_cyan(I18n.T(Tx.your_mind_wanders_yet_you_receive_no)));
        refund(0.8f);
        Waiting.NoSleep(dreamer.adjust_drowsiness(10 * SECONDS));
        Waiting.NoSleep(dreamer.add_mood_event("dream_failed", typeof(datum_mood_event_dream_failed)));
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:67
    [SignalHandler]
    public virtual void interrupt_portent(mob_living dreamer = null, object damage_amount = null, params object[] __extra)
    {
        if (!prob(Dm.num(damage_amount) * 10)) // higher damage = higher chance to interrupt
            return;

        to_chat(dreamer, span_warning(I18n.T(Tx.your_dream_is_interrupted_as_you_are)));
        Waiting.NoSleep(dreamer.SetSleeping(0));
        Waiting.NoSleep(dreamer.adjust_drowsiness(10 * SECONDS));
        Waiting.NoSleep(dreamer.add_mood_event("dream_interrupted", typeof(datum_mood_event_dream_interrupted)));
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:78
    [SignalHandler]
    public virtual void end_portent(mob_living dreamer = null, datum_dream current_dream = null)
    {
        qdel(this);
    }
}

// tg: code/modules/religion/dreams/dream_portent.dm:93
public partial class datum_dream_specific_portent : datum_dream
{
    // tg: code/modules/religion/dreams/dream_portent.dm:97
    public override object GenerateDream(mob_living_carbon dreamer = null)
    {
        DmList dot = Dm.list();
        Dm.append(ref dot, span_cyan(I18n.T(Tx.a_portent_of_the_future)));

        DmList portent_types = Dm.list(
            Dm.kv(I18n.T(Tx.greets_you_warmly, GLOB.deity), I18n.T(Tx.bids_you_farewell_though_you_feel_their, GLOB.deity)),
            Dm.kv(I18n.T(Tx.a_crystal_ball_reveals_a_vision_of), I18n.T(Tx.ultimately_the_crystal_ball_returns_to_i)),
            Dm.kv(I18n.T(Tx.a_divine_light_blinds_you_revealing_glim), I18n.T(Tx.finally_the_light_fades_leaving_you_with)),
            Dm.kv(I18n.T(Tx.a_full_moon_illuminates_the_sky), I18n.T(Tx.the_moon_crosses_the_horizon_bringing_fo)),
            Dm.kv(I18n.T(Tx.a_mysterious_figure_appears_cloaked_in_s), I18n.T(Tx.they_depart_leaving_you_with_a_sense, pick(I18n.T(Tx.wonder), I18n.T(Tx.dread), I18n.T(Tx.curiosity), I18n.T(Tx.foreboding)))),
            Dm.kv(I18n.T(Tx.an_incomprehensible_entity_envelops_you), I18n.T(Tx.the_entity_releases_you_leaving_you_with)),
            Dm.kv(I18n.T(Tx.an_old_approaches_you_offering_cryptic_a, pick(I18n.T(Tx.man), I18n.T(Tx.woman), I18n.T(Tx.prophet), I18n.T(Tx.oracle))), I18n.T(Tx.they_vanish_before_you_can_ask_any)),
            Dm.kv(I18n.T(Tx.the_stars_align_in_a_way_youve), I18n.T(Tx.finally_the_stars_return_to_their_normal)),
            Dm.kv(I18n.T(Tx.the_trees_ahead_parts_to_reveal_a), I18n.T(Tx.ultimately_you_lose_the_path_as_the)),
            Dm.kv(I18n.T(Tx.walking_through_a_featureless_landscape), I18n.T(Tx.finally_the_shapes_fade_away_leaving_you)),
            Dm.kv(I18n.T(Tx.you_see_yourself_sleeping_peacefully), I18n.T(Tx.finally_you_see_yourself_waking_up_calml)),
            Dm.kv(I18n.T(Tx.your_third_eye_opens_to_reveal_a), I18n.T(Tx.finally_your_third_eye_closes_but_the)));
        object picked_portent = pick(portent_types);

        Dm.append(ref dot, span_cyan(Dm.str(picked_portent)));
        foreach (object part in Dm.each(get_portent(dreamer)))
            Dm.append(ref dot, span_cyan(Dm.str(part)));
        Dm.append(ref dot, span_cyan(Dm.str(portent_types[picked_portent])));
        return dot;
    }

    // tg: code/modules/religion/dreams/dream_portent.dm:122
    public virtual object get_portent(mob_living_carbon dreamer = null)
    {
        if (prob(1))
        {
            GLOB.religious_sect.adjust_favor(25, dreamer);
            return pick(Dm.list(
                Dm.list(I18n.T(Tx.reply_hazy), I18n.T(Tx.try_again_later)),
                Dm.list(I18n.T(Tx.ask_again_later)),
                Dm.list(I18n.T(Tx.better_not_tell_you_now)),
                Dm.list(I18n.T(Tx.cannot_predict_now)),
                Dm.list(I18n.T(Tx.concentrate_and_ask_again))));
        }

        foreach (datum_antagonist_nightmare nightmare in Dm.each<datum_antagonist_nightmare>(GLOB.antagonists))
        {
            if (nightmare.owner?.current != null && Dm.eq(nightmare.owner.current.stat, STABLE))
            {
                return pick(Dm.list(
                    Dm.list(I18n.T(Tx.you_have_a_terrible_nightmare), I18n.T(Tx.filled_with_indescribable_horrors), I18n.T(Tx.leaving_you_with_a_lingering_sense_of)),
                    Dm.list(I18n.T(Tx.you_have_a_terrible_nightmare), I18n.T(Tx.filled_with_visions_of_your_own_death), I18n.T(Tx.leaving_you_with_a_lingering_sense_of_2)),
                    Dm.list(I18n.T(Tx.you_have_a_terrible_nightmare), I18n.T(Tx.filled_with_horrible_memories_of_your_pa), I18n.T(Tx.leaving_you_with_a_lingering_sense_of_3)),
                    Dm.list(I18n.T(Tx.you_have_a_terrible_nightmare), I18n.T(Tx.filled_with_the_influence_of_an_uncertai), I18n.T(Tx.leaving_you_with_a_lingering_sense_of_4)),
                    Dm.list(I18n.T(Tx.you_have_a_terrible_nightmare), I18n.T(Tx.filled_with_stabbing_pain_and_suffocatin), I18n.T(Tx.leaving_you_with_a_lingering_sense_of_5))));
            }
        }

        foreach (datum_team_cult cult in Dm.each<datum_team_cult>(GLOB.antagonist_teams))
        {
            if (Dm.truthy(cult.cult_ascendent))
                return Dm.list(I18n.T(Tx.the_blood_geometer_narsie_invades_your_d), I18n.T(Tx.her_pressence_overwhelming_and_suffocati), I18n.T(Tx.she_eyes_you_greedily));
        }

        foreach (datum_antagonist_heretic heretic in Dm.each<datum_antagonist_heretic>(GLOB.antagonists))
        {
            if (!Dm.truthy(heretic.ascended) || heretic.owner?.current == null)
                continue;
            if (IS_UNCONSCIOUS_OR_CRIT(heretic.owner.current as mob_living))
            {
                return Dm.list(
                    I18n.T(Tx.the_doors_of_the_mansus_loom_ahead),
                    I18n.T(Tx.intricately_decorated_but_cracked_broken),
                    I18n.T(Tx.a_great_locked_away_for_good, IS_HERETIC(dreamer) ? I18n.T(Tx.force) : I18n.T(Tx.evil)));
            }

            DmList heretic_text = Dm.list(I18n.T(Tx.the_doors_of_the_mansus_loom_ahead), I18n.T(Tx.intricately_decorated_and_ajar), I18n.T(Tx.you_look_through_the_crack));
            object route = prob(75) ? heretic.heretic_path.route : null;
            if (Dm.eq(route, PATH_ASH))
            {
                Dm.append(ref heretic_text, I18n.T(Tx.beyond_it_you_see_a_barren_wasteland));
                Dm.append(ref heretic_text, I18n.T(Tx.all_life_long_gone_scorched_to_ash));
                Dm.append(ref heretic_text, I18n.T(Tx.you_can_hardly_breathe_through_the_smog));
            }
            else if (Dm.eq(route, PATH_FLESH))
            {
                Dm.append(ref heretic_text, I18n.T(Tx.beyond_it_you_see_a_vast_sea));
                Dm.append(ref heretic_text, I18n.T(Tx.the_screams_of_the_drowning_fill_the));
                Dm.append(ref heretic_text, I18n.T(Tx.the_blood_laps_at_your_feet));
            }
            else if (Dm.eq(route, PATH_VOID))
            {
                Dm.append(ref heretic_text, I18n.T(Tx.beyond_it_a_vast_emptiness_stretches_out));
                Dm.append(ref heretic_text, I18n.T(Tx.the_silence_is_deafening));
                Dm.append(ref heretic_text, I18n.T(Tx.you_know_you_are_not_alone));
            }
            else if (Dm.eq(route, PATH_COSMIC))
            {
                Dm.append(ref heretic_text, I18n.T(Tx.beyond_it_you_see_the_birth_and));
                Dm.append(ref heretic_text, I18n.T(Tx.the_beauty_of_it_all_is_overwhelming));
                Dm.append(ref heretic_text, I18n.T(Tx.you_feel_insignificant));
            }
            else if (Dm.eq(route, PATH_BLADE))
            {
                Dm.append(ref heretic_text, I18n.T(Tx.beyond_it_you_see_a_great_battle));
                Dm.append(ref heretic_text, I18n.T(Tx.countless_warriors_grappling_in_an_endle));
                Dm.append(ref heretic_text, I18n.T(Tx.the_sound_of_clashing_steel_and_cries));
            }
            else if (Dm.eq(route, PATH_LOCK))
            {
                Dm.append(ref heretic_text, I18n.T(Tx.beyond_it_you_see_an_endless_labyrinth));
                Dm.append(ref heretic_text, I18n.T(Tx.the_walls_shifting_and_changing_as_you));
                Dm.append(ref heretic_text, I18n.T(Tx.no_matter_which_turn_you_take_you));
            }
            else if (Dm.eq(route, PATH_MOON))
            {
                Dm.append(ref heretic_text, I18n.T(Tx.beyond_it_you_bear_witness_to_a));
                Dm.append(ref heretic_text, I18n.T(Tx.filled_with_strange_sights_and_smells_bu));
                Dm.append(ref heretic_text, I18n.T(Tx.you_cant_shake_the_feeling_something_is));
            }
            else
            {
                Dm.append(ref heretic_text, I18n.T(Tx.what_lies_beyond_cannot_be_comprehended));
                Dm.append(ref heretic_text, I18n.T(Tx.the_sheer_magnitude_of_it_overwhelms_you));
                Dm.append(ref heretic_text, I18n.T(Tx.you_feel_a_strange_mix_of_awe));
            }

            return heretic_text;
        }

        foreach (datum_antagonist_wizard wizard in Dm.each<datum_antagonist_wizard>(GLOB.antagonists))
        {
            if (wizard.owner?.current == null || IS_UNCONSCIOUS_OR_CRIT(wizard.owner.current as mob_living))
                return null;
            if (Dm.num(wizard.ritual?.times_completed) < GRAND_RITUAL_RUNES_WARNING_POTENCY)
            {
                if (prob(1))
                {
                    return Dm.list(
                        I18n.T(Tx.a_garish_fool_puts_on_a_show),
                        I18n.T(Tx.many_lament_their_antics_but_some_are),
                        I18n.T(Tx.they_seem_to_have_no_sense_of),
                        I18n.T(Tx.what_an_asshole));
                }
                return null;
            }

            if (wizard.ritual.times_completed == GRAND_RITUAL_FINALE_COUNT)
            {
                return Dm.list(
                    I18n.T(Tx.the_magician_appears_once_more),
                    I18n.T(Tx.they_ignore_you_bowing_to_an_unseen),
                    I18n.T(Tx.you_hear_a_crowd_cheering_and_applause),
                    I18n.T(Tx.a_bright_light_envelops_you_blinding_you),
                    I18n.T(Tx.when_your_vision_returns_the_magician_is));
            }

            if (wizard.ritual.times_completed == GRAND_RITUAL_IMMINENT_FINALE_POTENCY)
            {
                return Dm.list(
                    I18n.T(Tx.the_magician_greets_you_once_more_grinni),
                    I18n.T(Tx.they_tell_you_the_grand_finale_is),
                    I18n.T(Tx.you_can_feel_the_air_around_you),
                    I18n.T(Tx.they_magician_winks_promising_an_unforge),
                    I18n.T(Tx.before_you_can_question_they_vanish_once));
            }

            return Dm.list(
                I18n.T(Tx.a_robed_figure_manifests_in_your_dream),
                I18n.T(Tx.they_introduce_themselves_as_the_magicia),
                I18n.T(Tx.a_demonstration_of_their_powers_leaves_y),
                I18n.T(Tx.they_depart_as_suddenly_as_they_arrived));
        }

        foreach (obj_machinery_nuclearbomb bomb in Dm.each_cast<obj_machinery_nuclearbomb>(SSmachines.get_machines_by_type_and_subtypes(typeof(obj_machinery_nuclearbomb))))
        {
            if (Dm.truthy(bomb.timing))
            {
                return pick(Dm.list(
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_supernova), I18n.T(Tx.bright_and_blinding), I18n.T(Tx.consuming_everything_in_an_instant)),
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_mushroom_cloud_on_the_horizon), I18n.T(Tx.a_sign_of_devastation_and_ruin)),
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_ticking_clock), I18n.T(Tx.counting_down_to_an_inevitable_disaster)),
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_looming_tower_atop_a_rocky_mountain), I18n.T(Tx.lightning_strikes_bringing_it_down), I18n.T(Tx.this_reads_as_active_calamity))));
            }
        }

        foreach (obj_item_disk_nuclear nuke_disk in Dm.each_cast<obj_item_disk_nuclear>(SSpoints_of_interest.real_nuclear_disks))
        {
            area disk_loc = get_area(nuke_disk) as area;
            if (disk_loc is not area_station && disk_loc is not area_space)
            {
                return pick(Dm.list(
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_dying_star), I18n.T(Tx.slowly_dimming), I18n.T(Tx.on_the_verge_of_collapse)),
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_fool_dancing_aimlessly), I18n.T(Tx.they_hold_a_ticking_bomb), I18n.T(Tx.a_sign_of_recklessness)),
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.an_inverted_man), I18n.T(Tx.swaying_gently_by_one_ankle), I18n.T(Tx.this_reads_as_suspense)),
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_looming_tower_atop_a_rocky_mountain), I18n.T(Tx.it_rains_heavily_there_is_distant_thunde), I18n.T(Tx.this_reads_as_imminent_calamity))));
            }
        }

        foreach (mob_living_carbon_human clone in Dm.each_cast<mob_living_carbon_human>(GLOB.human_list))
        {
            if (clone != dreamer && Dm.eq(clone.real_name, dreamer.real_name) && !IS_UNCONSCIOUS_OR_CRIT(clone) && prob(50))
            {
                return Dm.list(
                    I18n.T(Tx.you_see_yourself),
                    I18n.T(Tx.in_a_foggy_mirror),
                    I18n.T(Tx.the_reflection_is_warped_and_distorted),
                    I18n.T(Tx.but_unquestionably_you));
            }
        }

        if (prob(Dm.length(dreamer.get_all_orbiters()) * 20))
        {
            return Dm.list(
                I18n.T(Tx.you_feel_a_ghostly, pick(I18n.T(Tx.presence), I18n.T(Tx.entity), I18n.T(Tx.figure))),
                I18n.T(Tx.it_seems_to_be_trying_to_communicate),
                I18n.T(Tx.yet_you_cant_comprehend_its_message),
                I18n.T(Tx.a_sense_of_sadness_and_longing_washes));
        }

        if (IS_HERETIC(dreamer) && prob(50))
        {
            datum_antagonist_heretic heretic = GET_HERETIC(dreamer);
            if (prob(75) && !Dm.truthy(heretic.feast_of_owls))
            {
                object route = heretic.heretic_path?.route;
                if (Dm.eq(route, PATH_START))
                    return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_fork_in_the_road_ahead), I18n.T(Tx.the_path_before_you_uncertain_and_full));
                if (Dm.eq(route, PATH_ASH))
                    return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_barren_wasteland_ahead), I18n.T(Tx.burned_trees_line_the_horizon), I18n.T(Tx.the_air_thick_with_smoke_and_ash), I18n.T(Tx.a_bleak_and_desolate_sight));
                if (Dm.eq(route, PATH_FLESH))
                    return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_legion_of_amalgamations_ahead), I18n.T(Tx.twisted_and_grotesque), I18n.T(Tx.marching_in_unison_towards_an_unknown_de));
                if (Dm.eq(route, PATH_VOID))
                    return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.nothing), I18n.T(Tx.a_void_that_seems_to_swallow_all), I18n.T(Tx.the_silence_deafening_and_oppressive));
                if (Dm.eq(route, PATH_COSMIC))
                    return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.the_birth_of_a_new_star), I18n.T(Tx.radiant_and_reaching_out), I18n.T(Tx.you_are_not_alone));
                if (Dm.eq(route, PATH_BLADE))
                    return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_towering_fortress_ahead), I18n.T(Tx.its_walls_lined_with_stalwart_defenders), I18n.T(Tx.each_and_every_one_bowing_in_respect));
                if (Dm.eq(route, PATH_LOCK))
                    return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.and_endless_labyrinth), I18n.T(Tx.the_walls_shifting_and_changing_as_you), I18n.T(Tx.a_test_of_your_resolve_and_cunning));
                if (Dm.eq(route, PATH_MOON))
                    return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.an_everlasting_carnival), I18n.T(Tx.the_air_filled_with_joy_and_laughter), I18n.T(Tx.but_with_an_undercurrent_of_melancholy_a));
            }

            return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_large_door_ahead), I18n.T(Tx.intricately_decorated_and_emanating_a_po), I18n.T(Tx.but_never_opening), I18n.T(Tx.no_matter_how_long_you_wait));
        }

        float dead = 0;
        foreach (mob deceased in Dm.each_cast<mob>(GLOB.player_list))
        {
            if (deceased.stat == DEAD)
                dead += 1;
        }

        float dead_share = Dm.num(Dm.div(dead, Dm.length(GLOB.joined_player_list)));
        if (dead_share >= 0.25f && dead_share <= 0.5f)
        {
            return pick(Dm.list(
                Dm.list(I18n.T(Tx.you_find_yourself), I18n.T(Tx.in_a_small_graveyard), I18n.T(Tx.humble_in_size_but_lovingly_maintained), I18n.T(Tx.with_fresh_flowers_on_the_graves)),
                Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_vision_of_spirits), I18n.T(Tx.floating_throughout_the_station))));
        }
        if (dead_share >= 0.5f && dead_share <= 0.75f)
        {
            return pick(Dm.list(
                Dm.list(I18n.T(Tx.you_find_yourself), I18n.T(Tx.in_a_dimly_lit_hallway), I18n.T(Tx.with_a_sense_of_dread_in_the)),
                Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_vision_of_an_encroaching_darkness), I18n.T(Tx.threatening_you_eerily))));
        }
        if (dead_share >= 0.75f && dead_share <= 0.9f)
        {
            return pick(Dm.list(
                Dm.list(I18n.T(Tx.you_find_yourself), I18n.T(Tx.in_a_lonely_ballroom), I18n.T(Tx.barely_lit_with_flickering_lights)),
                Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_picture_of_a_silent_battlefield), I18n.T(Tx.no_clear_victor_but_heavy_losses_on))));
        }
        if (dead_share >= 0.9f && dead_share <= 1)
        {
            return pick(Dm.list(
                Dm.list(I18n.T(Tx.you_find_yourself), I18n.T(Tx.alone), I18n.T(Tx.no_sight_but_your_darkness), I18n.T(Tx.no_sound_but_your_heartbeat), I18n.T(Tx.a_bleak_and_hopeless_vision)),
                Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_vision_of_yourself_alone), I18n.T(Tx.in_a_desolate_wasteland), I18n.T(Tx.with_no_signs_of_life_or_hope))));
        }

        float max_law_changes = 0;
        foreach (mob_living_silicon_ai ai in Dm.each_cast<mob_living_silicon_ai>(GLOB.ai_list))
            max_law_changes = max(max_law_changes, ai.law_change_counter);

        if (prob(clamp((max_law_changes - 10) * 10, 0, 50)))
        {
            return pick(Dm.list(
                Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_twisted_and_sickly_tree), I18n.T(Tx.with_branches_that_seem_to_reach_into), I18n.T(Tx.its_roots_drip_with_a_inky_black)),
                Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_corrupt_political_figure), I18n.T(Tx.surrounded_by_sycophants_and_puppets), I18n.T(Tx.pulling_the_strings_from_behind_the_scen)),
                Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.buzzing_electronics), I18n.T(Tx.wires_that_seem_to_snake_off_into), I18n.T(Tx.it_bathes_you_in_red_light_and))));
        }

        if (datum_controller_subsystem_shuttle.EMERGENCY_ESCAPED_OR_ENDGAMED())
            return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_new_beginning_on_the_horizon), I18n.T(Tx.it_feels_warm));

        if (datum_controller_subsystem_shuttle.EMERGENCY_PAST_POINT_OF_NO_RETURN())
            return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.salvation_just_out_of_reach));

        if (prob(75) || Dm.truthy(GLOB.communications_controller.announced_greenshift))
        {
            if (Dm.length(GLOB.admins) >= 5)
                return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_gathering_of_powerful_beings_in_the), I18n.T(Tx.their_intentions_unclear));

            float tier = Dm.num(SSdynamic.current_tier.tier);
            if (tier == 0)
                return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_flourishing_field), I18n.T(Tx.teeming_with_life_and_vitality), I18n.T(Tx.a_symbol_of_hope_for_the_future));
            if (tier == 1)
            {
                return pick(Dm.list(
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_lone_figure_in_the_distance), I18n.T(Tx.shrouded_in_mystery)),
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_stalking_through_the_shadows, pick(I18n.T(Tx.beast), I18n.T(Tx.monster), I18n.T(Tx.animal))), I18n.T(Tx.its_intentions_unknown)),
                    Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.a_rolling_in, pick(I18n.T(Tx.fog), I18n.T(Tx.haze), I18n.T(Tx.cloud))), I18n.T(Tx.obscuring_everything_in_its_path))));
            }
            if (tier == 2)
            {
                return pick(Dm.list(
                    Dm.list(I18n.T(Tx.you_find_yourself), I18n.T(Tx.in_a_branching_forest), I18n.T(Tx.dark_and_with_many_potential_paths)),
                    Dm.list(I18n.T(Tx.you_find_yourself), I18n.T(Tx.in_an_old_city), I18n.T(Tx.still_bustling_with_activity), I18n.T(Tx.but_with_an_omnipresent_feel_of_decay))));
            }
            if (tier == 3)
                return Dm.list(I18n.T(Tx.you_find_yourself), I18n.T(Tx.in_a_burning_city), I18n.T(Tx.flames_reaching_high), I18n.T(Tx.but_with_everyone_doing_their_best_to));
            if (tier == 4)
                return Dm.list(I18n.T(Tx.you_find_yourself), I18n.T(Tx.in_a_chaotic_battlefield), I18n.T(Tx.with_no_clear_sides_or_victors), I18n.T(Tx.only_endless_conflict_and_suffering));
        }

        return Dm.list(I18n.T(Tx.you_see), I18n.T(Tx.nothing_of_note), I18n.T(Tx.but_have_a_lingering_feeling_of_unease));
    }
}

// tg: code/modules/religion/dreams/dream_portent.dm:360
public partial class datum_dream_random_vague_portent : datum_dream_random
{
    // tg: code/modules/religion/dreams/dream_portent.dm:364
    public override object get_dream_nouns(mob_living_carbon dreamer = null)
    {
        DmList antags = Dm.list();
        foreach (datum_antagonist antag in Dm.each_cast<datum_antagonist>(GLOB.antagonists))
            Dm.combine(ref antags, LOWER_TEXT(Dm.truthy(antag.jobban_flag) ? antag.jobban_flag : antag.pref_flag));

        if (prob(80) || !Dm.truthy(Dm.length(antags)))
        {
            foreach (System.Type ruleset in Dm.each_cast<System.Type>(subtypesof(typeof(datum_dynamic_ruleset))))
                Dm.combine(ref antags, LOWER_TEXT(Dm.truthy(Dm.initial(ruleset, (datum_dynamic_ruleset p) => p.jobban_flag)) ? Dm.initial(ruleset, (datum_dynamic_ruleset p) => p.jobban_flag) : Dm.initial(ruleset, (datum_dynamic_ruleset p) => p.pref_flag)));
        }

        // chance to make nightmares the focus of the dream
        object nightmare_id = Dm.truthy(Dm.initial(typeof(datum_antagonist_nightmare), (datum_antagonist_nightmare p) => p.jobban_flag)) ? Dm.initial(typeof(datum_antagonist_nightmare), (datum_antagonist_nightmare p) => p.jobban_flag) : Dm.initial(typeof(datum_antagonist_nightmare), (datum_antagonist_nightmare p) => p.pref_flag);
        if (prob(20) && Dm.@in(LOWER_TEXT(nightmare_id), antags))
            return Dm.list(LOWER_TEXT(nightmare_id));

        return antags;
    }
}
