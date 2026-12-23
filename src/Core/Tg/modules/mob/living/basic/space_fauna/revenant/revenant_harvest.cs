// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/revenant_harvest.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_basic_space_fauna_revenant_revenant_harvest;

namespace Anomaly.Core.Tg;

// The whole file: the revenant's harvest of an unconscious or dead human's soul (a click beside it): three searches, then a
// 4.6 second siphon along the drain_life beam that reveals and roots the revenant, kills the target and pays its essence.

// This file contains the proc we use for revenant harvesting because it is a very long and bulky proc that takes up a lot of space elsewhere
// tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_harvest.dm:1
public partial class mob_living_basic_revenant : mob_living_basic
{
    /// Container proc for `harvest()`, handles the pre-checks as well as potential early-exits for any reason.
    /// Will return FALSE if we can't execute `harvest()`, or will otherwise the result of `harvest()`: a boolean value.
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_harvest.dm:5
    public virtual async DmTask<object> attempt_harvest(mob_living_carbon_human target = null)
    {
        if (Dm.truthy(LAZYFIND(drained_mobs, REF(target))))
        {
            to_chat(this, span_revenwarning(I18n.T(Tx.s_soul_is_dead_and_empty, target)));
            return FALSE;
        }

        if (!Dm.truthy(cast_check(0)))
            return FALSE;

        if (Dm.truthy(draining))
        {
            to_chat(this, span_revenwarning(I18n.T(Tx.you_are_already_siphoning_the_essence_of)));
            return FALSE;
        }

        if (Dm.truthy(Dm.bitand(target.flags_1, HOLOGRAM_1)))
        {
            target.balloon_alert(this, I18n.T(Tx.doesnt_possess_a_soul)); // it's a machine generated visual
            return null;
        }

        draining = TRUE;
        object value_to_return = await harvest_soul(target);
        if (!Dm.truthy(value_to_return))
            log_combat(this, target, "stopped the harvest of");
        draining = FALSE;

        return value_to_return;
    }

    /// Harvest; activated by clicking a target, will try to drain their essence. Handles all messages and handling of the target.
    /// Returns FALSE if we exit out of the harvest, TRUE if it is fully done.
    // tg: code/modules/mob/living/basic/space_fauna/revenant/revenant_harvest.dm:31
    public virtual async DmTask<object> harvest_soul(mob_living_carbon_human target = null) // this isn't in the main revenant code file because holyyyy shit it's long
    {
        if (QDELETED(target)) // what
            return FALSE;

        // cache pronouns in case they get deleted as well as be a nice micro-opt due to the multiple times we use them
        object target_their = target.p_their();
        object target_Their = target.p_Their();
        object target_Theyre = target.p_Theyre();
        object target_They_have = Dm.text("[] []", target.p_They(), target.p_have());

        if (!IS_UNCONSCIOUS_OR_CRIT(target))
        {
            to_chat(this, span_revennotice(I18n.T(Tx.soul_is_too_strong_to_harvest, target_Their)));
            if (prob(10))
                to_chat(target, span_revennotice(I18n.T(Tx.you_feel_as_if_you_are_being)));
            return FALSE;
        }

        log_combat(this, target, "started to harvest");
        face_atom(target);
        float essence_drained = rand(15, 20);

        to_chat(this, span_revennotice(I18n.T(Tx.you_search_for_the_soul_of, target)));

        if (!Dm.truthy(await do_after(this, rand(10, 20) * DECISECONDS, target, timed_action_flags: IGNORE_HELD_ITEM))) //did they get deleted in that second?
            return FALSE;

        bool target_has_client = target.client != null;
        if (target_has_client || Dm.truthy(target.ckey)) // any target that has been occupied with a ckey is considered "intelligent"
        {
            to_chat(this, span_revennotice(I18n.T(Tx.soul_burns_with_intelligence, target_Their)));
            essence_drained += rand(20, 30);
        }

        if (target.stat != DEAD && !HAS_TRAIT(target, TRAIT_LESSER_HUMANOID))
        {
            to_chat(this, span_revennotice(I18n.T(Tx.soul_blazes_with_life, target_Their)));
            essence_drained += rand(40, 50);
        }

        if (!target_has_client && HAS_TRAIT(target, TRAIT_LESSER_HUMANOID))
        {
            to_chat(this, span_revennotice(I18n.T(Tx.soul_is_weak_and_underdeveloped_they_won, target_Their)));
            essence_drained = 5;
        }

        to_chat(this, span_revennotice(I18n.T(Tx.soul_is_weak_and_faltering_its_time, target_Their)));

        if (!Dm.truthy(await do_after(this, rand(15, 20) * DECISECONDS, target, timed_action_flags: IGNORE_HELD_ITEM)))
        {
            to_chat(this, span_revennotice(I18n.T(Tx.the_harvest_is_abandoned)));
            return FALSE;
        }

        // switch(essence_drained): DM's ranges are inclusive and the first match wins
        if (essence_drained >= 1 && essence_drained <= 30)
            to_chat(this, span_revennotice(I18n.T(Tx.will_not_yield_much_essence_still_every, target)));
        else if (essence_drained >= 30 && essence_drained <= 70)
            to_chat(this, span_revennotice(I18n.T(Tx.will_yield_an_average_amount_of_essence, target)));
        else if (essence_drained >= 70 && essence_drained <= 90)
            to_chat(this, span_revenboldnotice(I18n.T(Tx.such_a_feast_will_yield_much_essence, target)));
        else if (essence_drained >= 90)
            to_chat(this, span_revenbignotice(I18n.T(Tx.ah_the_perfect_soul_will_yield_massive, target)));

        if (!Dm.truthy(await do_after(this, rand(15, 25) * DECISECONDS, target, timed_action_flags: IGNORE_HELD_ITEM))) //how about now
        {
            to_chat(this, span_revenwarning(I18n.T(Tx.you_are_not_close_enough_to_siphon, target != null ? Dm.text("[]'s", target) : target_their)));
            return FALSE;
        }

        if (!IS_UNCONSCIOUS_OR_CRIT(target))
        {
            to_chat(this, span_revenwarning(I18n.T(Tx.now_powerful_enough_to_fight_off_your, target_Theyre)));
            to_chat(target, span_bolddanger(I18n.T(Tx.you_feel_something_tugging_across_your_b))); //hey, wait a minute...
            return FALSE;
        }

        to_chat(this, span_revenminor(I18n.T(Tx.you_begin_siphoning_essence_from_s_soul, target)));
        if (target.stat != DEAD)
            to_chat(target, span_warning(I18n.T(Tx.you_feel_a_horribly_unpleasant_draining)));
        if (target.stat == SOFT_CRIT)
            await target.Stun(4.6f * SECONDS);

        await apply_status_effect(typeof(datum_status_effect_revenant_revealed), 5 * SECONDS);
        await apply_status_effect(typeof(datum_status_effect_incapacitating_paralyzed_revenant), 5 * SECONDS);

        target.visible_message(span_warning(I18n.T(Tx.suddenly_rises_slightly_into_the_air_ski, target, target_their)));

        if (Dm.truthy(target.can_block_magic(MAGIC_RESISTANCE_HOLY)))
        {
            to_chat(this, span_revenminor(I18n.T(Tx.somethings_wrong_seems_to_be_resisting_t, target)));
            target.visible_message(
                span_warning(I18n.T(Tx.slumps_onto_the_ground, target)),
                span_revenwarning(I18n.T(Tx.violet_lights_dancing_in_your_vision_rec)));
            return FALSE;
        }

        datum_beam draining_beam = Beam(target, icon_state: "drain_life") as datum_beam;
        if (!Dm.truthy(await do_after(this, 4.6f * SECONDS, target, timed_action_flags: Dm.bitor(IGNORE_HELD_ITEM, IGNORE_INCAPACITATED)))) //As one cannot prove the existence of ghosts, ghosts cannot prove the existence of the target they were draining.
        {
            to_chat(this, span_revenwarning(I18n.T(Tx.been_drawn_out_of_your_grasp_the, target != null ? I18n.T(Tx.s_soul_has, target) : target_They_have)));
            if (target != null)
            {
                target.visible_message(
                    span_warning(I18n.T(Tx.slumps_onto_the_ground, target)),
                    span_revenwarning(I18n.T(Tx.violet_lights_dancing_in_your_vision_rec)));
            }
            qdel(draining_beam);
            return FALSE;
        }

        change_essence_amount(essence_drained, false, target);

        if (essence_drained <= 90 && target.stat != DEAD && !HAS_TRAIT(target, TRAIT_LESSER_HUMANOID))
        {
            max_essence += 5;
            to_chat(this, span_revenboldnotice(I18n.T(Tx.the_absorption_of_s_living_soul_has, target, max_essence)));
        }

        if (essence_drained > 90)
        {
            max_essence += 15;
            perfectsouls++;
            to_chat(this, span_revenboldnotice(I18n.T(Tx.the_perfection_of_s_soul_has_increased, target, max_essence)));
        }

        to_chat(this, span_revennotice(I18n.T(Tx.s_soul_has_been_considerably_weakened_an, target)));
        target.visible_message(
            span_warning(I18n.T(Tx.slumps_onto_the_ground, target)),
            span_revenwarning(I18n.T(Tx.violet_lights_dancing_in_your_vision_get)));

        LAZYADD(ref drained_mobs, REF(target));
        if (target.stat != DEAD)
            target.investigate_log("has died from revenant harvest.", INVESTIGATE_DEATHS);
        await target.death(FALSE);

        qdel(draining_beam);
        return TRUE;
    }
}
