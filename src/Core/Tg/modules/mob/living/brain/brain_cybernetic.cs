// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/brain/brain_cybernetic.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_brain_brain_cybernetic;

namespace Anomaly.Core.Tg;

// Silicons SI10 (D326): the whole file (the android's brain). The var block is generated (D111).

// tg: code/modules/mob/living/brain/brain_cybernetic.dm:1
public partial class obj_item_organ_brain_cybernetic : obj_item_organ_brain
{
    // tg: code/modules/mob/living/brain/brain_cybernetic.dm:9
    public override object brain_damage_examine()
    {
        if (Dm.truthy(suicided))
            return span_info(I18n.T(Tx.its_circuitry_is_smoking_slightly_they_m));
        if (brainmob != null && (Dm.truthy(decoy_override) || brainmob.client != null || Dm.truthy(brainmob.get_ghost())))
        {
            if (Dm.truthy(Dm.bitand(organ_flags, ORGAN_FAILING)))
                return span_info(I18n.T(Tx.it_seems_to_still_have_a_bit));
            else if (damage >= BRAIN_DAMAGE_DEATH * 0.5f)
                return span_info(I18n.T(Tx.you_can_feel_the_small_spark_of));
            else
                return span_info(I18n.T(Tx.you_can_feel_the_small_spark_of_2));
        }
        return span_info(I18n.T(Tx.this_one_is_completely_devoid_of_life));
    }

    // tg: code/modules/mob/living/brain/brain_cybernetic.dm:22
    public override async DmTask<object> check_for_repair(obj_item item = null, mob user = null)
    {
        if (Dm.eq(item.tool_behaviour, TOOL_MULTITOOL)) //attempt to repair the brain
        {
            if (brainmob?.health <= brainmob?.dead_threshold) //if the brain is fucked anyway, do nothing
            {
                to_chat(user, span_warning(I18n.T(Tx.is_far_too_damaged_theres_nothing_else, this)));
                return TRUE;
            }

            if (Dm.truthy(DOING_INTERACTION(user, this)))
            {
                to_chat(user, span_warning(I18n.T(Tx.youre_already_repairing, this)));
                return TRUE;
            }

            user.visible_message(span_notice(I18n.T(Tx.slowly_starts_to_repair_with, user, this, item)), span_notice(I18n.T(Tx.you_slowly_start_to_repair_with, this, item)));
            bool did_repair = false;
            while (damage > 0)
            {
                if (Dm.truthy(await item.use_tool(this, user as mob_living, 3 * SECONDS, volume: 50)))
                {
                    did_repair = true;
                    await set_organ_damage(Math.Max(0, Dm.num(damage) - 20));
                }
                else
                    break;
            }

            if (did_repair)
            {
                if (damage > 0)
                    user.visible_message(span_notice(I18n.T(Tx.partially_repairs_with, user, this, item)), span_notice(I18n.T(Tx.you_partially_repair_with, this, item)));
                else
                    user.visible_message(span_notice(I18n.T(Tx.fully_repairs_with_causing_its_warning_l, user, this, item)), span_notice(I18n.T(Tx.you_fully_repair_with_causing_its_warnin, this, item)));
            }
            else
                to_chat(user, span_warning(I18n.T(Tx.you_failed_to_repair_with, this, item)));

            return TRUE;
        }
        return FALSE;
    }

    // tg: code/modules/mob/living/brain/brain_cybernetic.dm:52
    public override async DmTask<object> emp_act(object severity = null, params object[] __extra)
    {
        object dot = await base.emp_act(severity, __extra);
        if (Dm.truthy(Dm.bitand(dot, EMP_PROTECT_SELF)))
            return dot;
        switch ((int)Dm.num(severity)) // Hard cap on brain damage from EMP
        {
            case EMP_HEAVY:
                await apply_organ_damage(20, BRAIN_DAMAGE_SEVERE);
                break;
            case EMP_LIGHT:
                await apply_organ_damage(10, BRAIN_DAMAGE_MILD);
                break;
        }
        return dot;
    }
}
