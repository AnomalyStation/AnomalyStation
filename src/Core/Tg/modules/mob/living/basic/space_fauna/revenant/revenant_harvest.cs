// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/basic/space_fauna/revenant/revenant_harvest.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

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
            to_chat(this, span_revenwarning(I18n.T("[]'s soul is dead and empty.", target)));
            return FALSE;
        }

        if (!Dm.truthy(cast_check(0)))
            return FALSE;

        if (Dm.truthy(draining))
        {
            to_chat(this, span_revenwarning(I18n.T("You are already siphoning the essence of a soul!")));
            return FALSE;
        }

        if (Dm.truthy(Dm.bitand(target.flags_1, HOLOGRAM_1)))
        {
            target.balloon_alert(this, I18n.T("doesn't possess a soul!")); // it's a machine generated visual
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
            to_chat(this, span_revennotice(I18n.T("[] soul is too strong to harvest.", target_Their)));
            if (prob(10))
                to_chat(target, span_revennotice(I18n.T("You feel as if you are being watched.")));
            return FALSE;
        }

        log_combat(this, target, "started to harvest");
        face_atom(target);
        float essence_drained = rand(15, 20);

        to_chat(this, span_revennotice(I18n.T("You search for the soul of [].", target)));

        if (!Dm.truthy(await do_after(this, rand(10, 20) * DECISECONDS, target, timed_action_flags: IGNORE_HELD_ITEM))) //did they get deleted in that second?
            return FALSE;

        bool target_has_client = target.client != null;
        if (target_has_client || Dm.truthy(target.ckey)) // any target that has been occupied with a ckey is considered "intelligent"
        {
            to_chat(this, span_revennotice(I18n.T("[] soul burns with intelligence.", target_Their)));
            essence_drained += rand(20, 30);
        }

        if (target.stat != DEAD && !HAS_TRAIT(target, TRAIT_LESSER_HUMANOID))
        {
            to_chat(this, span_revennotice(I18n.T("[] soul blazes with life!", target_Their)));
            essence_drained += rand(40, 50);
        }

        if (!target_has_client && HAS_TRAIT(target, TRAIT_LESSER_HUMANOID))
        {
            to_chat(this, span_revennotice(I18n.T("[] soul is weak and underdeveloped. They won't be worth very much.", target_Their)));
            essence_drained = 5;
        }

        to_chat(this, span_revennotice(I18n.T("[] soul is weak and faltering. It's time to harvest.", target_Their)));

        if (!Dm.truthy(await do_after(this, rand(15, 20) * DECISECONDS, target, timed_action_flags: IGNORE_HELD_ITEM)))
        {
            to_chat(this, span_revennotice(I18n.T("The harvest is abandoned.")));
            return FALSE;
        }

        // switch(essence_drained): DM's ranges are inclusive and the first match wins
        if (essence_drained >= 1 && essence_drained <= 30)
            to_chat(this, span_revennotice(I18n.T("[] will not yield much essence. Still, every bit counts.", target)));
        else if (essence_drained >= 30 && essence_drained <= 70)
            to_chat(this, span_revennotice(I18n.T("[] will yield an average amount of essence.", target)));
        else if (essence_drained >= 70 && essence_drained <= 90)
            to_chat(this, span_revenboldnotice(I18n.T("Such a feast! [] will yield much essence to you.", target)));
        else if (essence_drained >= 90)
            to_chat(this, span_revenbignotice(I18n.T("Ah, the perfect soul. [] will yield massive amounts of essence to you.", target)));

        if (!Dm.truthy(await do_after(this, rand(15, 25) * DECISECONDS, target, timed_action_flags: IGNORE_HELD_ITEM))) //how about now
        {
            to_chat(this, span_revenwarning(I18n.T("You are not close enough to siphon [] soul. The link has been broken.", target != null ? Dm.text("[]'s", target) : target_their)));
            return FALSE;
        }

        if (!IS_UNCONSCIOUS_OR_CRIT(target))
        {
            to_chat(this, span_revenwarning(I18n.T("[] now powerful enough to fight off your draining!", target_Theyre)));
            to_chat(target, span_bolddanger(I18n.T("You feel something tugging across your body before subsiding."))); //hey, wait a minute...
            return FALSE;
        }

        to_chat(this, span_revenminor(I18n.T("You begin siphoning essence from []'s soul.", target)));
        if (target.stat != DEAD)
            to_chat(target, span_warning(I18n.T("You feel a horribly unpleasant draining sensation as your grip on life weakens...")));
        if (target.stat == SOFT_CRIT)
            await target.Stun(4.6f * SECONDS);

        await apply_status_effect(typeof(datum_status_effect_revenant_revealed), 5 * SECONDS);
        await apply_status_effect(typeof(datum_status_effect_incapacitating_paralyzed_revenant), 5 * SECONDS);

        target.visible_message(span_warning(I18n.T("[] suddenly rises slightly into the air, [] skin turning an ashy gray.", target, target_their)));

        if (Dm.truthy(target.can_block_magic(MAGIC_RESISTANCE_HOLY)))
        {
            to_chat(this, span_revenminor(I18n.T("Something's wrong! [] seems to be resisting the siphoning, leaving you vulnerable!", target)));
            target.visible_message(
                span_warning(I18n.T("[] slumps onto the ground.", target)),
                span_revenwarning(I18n.T("Violet lights, dancing in your vision, receding--")));
            return FALSE;
        }

        datum_beam draining_beam = Beam(target, icon_state: "drain_life") as datum_beam;
        if (!Dm.truthy(await do_after(this, 4.6f * SECONDS, target, timed_action_flags: Dm.bitor(IGNORE_HELD_ITEM, IGNORE_INCAPACITATED)))) //As one cannot prove the existence of ghosts, ghosts cannot prove the existence of the target they were draining.
        {
            to_chat(this, span_revenwarning(I18n.T("[] been drawn out of your grasp. The link has been broken.", target != null ? I18n.T("[]'s soul has", target) : target_They_have)));
            if (target != null)
            {
                target.visible_message(
                    span_warning(I18n.T("[] slumps onto the ground.", target)),
                    span_revenwarning(I18n.T("Violet lights, dancing in your vision, receding--")));
            }
            qdel(draining_beam);
            return FALSE;
        }

        change_essence_amount(essence_drained, false, target);

        if (essence_drained <= 90 && target.stat != DEAD && !HAS_TRAIT(target, TRAIT_LESSER_HUMANOID))
        {
            max_essence += 5;
            to_chat(this, span_revenboldnotice(I18n.T("The absorption of []'s living soul has increased your maximum essence level. Your new maximum essence is [].", target, max_essence)));
        }

        if (essence_drained > 90)
        {
            max_essence += 15;
            perfectsouls++;
            to_chat(this, span_revenboldnotice(I18n.T("The perfection of []'s soul has increased your maximum essence level. Your new maximum essence is [].", target, max_essence)));
        }

        to_chat(this, span_revennotice(I18n.T("[]'s soul has been considerably weakened and will yield no more essence for the time being.", target)));
        target.visible_message(
            span_warning(I18n.T("[] slumps onto the ground.", target)),
            span_revenwarning(I18n.T("Violet lights, dancing in your vision, getting clo--")));

        LAZYADD(ref drained_mobs, REF(target));
        if (target.stat != DEAD)
            target.investigate_log("has died from revenant harvest.", INVESTIGATE_DEATHS);
        await target.death(FALSE);

        qdel(draining_beam);
        return TRUE;
    }
}
