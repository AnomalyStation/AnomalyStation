// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/silicon/robot/examine.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_silicon_robot_examine;

namespace Anomaly.Core.Tg;

// The whole file (silicons SI2, D326).

// tg: code/modules/mob/living/silicon/robot/examine.dm:1
public partial class mob_living_silicon_robot : mob_living_silicon
{
    // tg: code/modules/mob/living/silicon/robot/examine.dm:1
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        DmList dot = Dm.list();
        if (Dm.truthy(desc))
            Dm.append(ref dot, Dm.text("[]", desc));

        string model_name = model != null ? Dm.text("\\improper []", model.name) : "\\improper Default";
        Dm.append(ref dot, I18n.T(Tx.currently_type_cyborg, p_Theyre(), model_name));

        obj act_module = get_active_held_item() as obj;
        if (act_module != null)
            Dm.append(ref dot, I18n.T(Tx.holding, p_Theyre(), icon2html(act_module, user), act_module));
        Dm.append(ref dot, get_status_effect_examinations(user));
        if (Dm.truthy(get_brute_loss()))
        {
            if (Dm.num(get_brute_loss()) < Dm.num(maxHealth) * 0.5f)
                Dm.append(ref dot, span_warning(I18n.T(Tx.look_slightly_dented, p_They(), p_s())));
            else
                Dm.append(ref dot, span_boldwarning(I18n.T(Tx.look_severely_dented, p_They(), p_s())));
        }
        if (Dm.truthy(get_fire_loss()) || Dm.truthy(get_tox_loss()))
        {
            float overall_fireloss = Dm.num(get_fire_loss()) + Dm.num(get_tox_loss());
            if (overall_fireloss < Dm.num(maxHealth) * 0.5f)
                Dm.append(ref dot, span_warning(I18n.T(Tx.look_slightly_charred, p_They(), p_s())));
            else
                Dm.append(ref dot, span_boldwarning(I18n.T(Tx.look_severely_burnt_and_heat_warped, p_They(), p_s())));
        }
        if (Dm.num(health) < -Dm.num(maxHealth) * 0.5f)
            Dm.append(ref dot, span_warning(I18n.T(Tx.look_barely_operational, p_They(), p_s())));
        if (Dm.num(fire_stacks) < 0)
            Dm.append(ref dot, span_warning(I18n.T(Tx.covered_in_water, p_Theyre())));
        else if (Dm.num(fire_stacks) > 0)
            Dm.append(ref dot, span_warning(I18n.T(Tx.coated_in_something_flammable, p_Theyre())));

        if (Dm.truthy(opened))
            Dm.append(ref dot, span_warning(cell != null ? I18n.T(Tx.cover_is_open_and_the_power_cell, p_Their()) : I18n.T(Tx.cover_is_open_and_the_power_cell_2, p_Their())));
        else
        {
            string cover_message = I18n.T(Tx.cover_is_closed, p_Their());
            if (Dm.truthy(locked))
            {
                if (user == this)
                    cover_message += I18n.T(Tx.though_you_may_unlock_it, REF(this));
            }
            else
                cover_message += I18n.T(Tx.and_looks_unlocked);
            Dm.append(ref dot, span_notice(Dm.text("[].", cover_message)));
        }

        if (cell != null && Dm.num(cell__obj.charge) <= 0)
            Dm.append(ref dot, span_warning(I18n.T(Tx.battery_indicator_is_blinking_red, p_Their())));

        if (IS_UNCONSCIOUS_AND_ALIVE(this))
            Dm.append(ref dot, span_warning(I18n.T(Tx.do_nt_seem_to_be_responding, p_They(), p_es())));

        switch (stat)
        {
            case STABLE:
                if (Dm.truthy(shell))
                    Dm.append(ref dot, Dm.truthy(deployed) ? I18n.T(Tx.appear_to_be_an_active_ai_shell, p_They(), p_s()) : I18n.T(Tx.appear_to_be_an_empty_ai_shell, p_They(), p_s()));
                else if (client == null)
                    Dm.append(ref dot, I18n.T(Tx.appear_to_be_in_stand_by_mode, p_They(), p_s())); //afk
                break;
            case DEAD:
                Dm.append(ref dot, span_deadsay(I18n.T(Tx.look_like_its_system_is_corrupted_and, p_They(), p_s())));
                break;
        }

        Dm.append(ref dot, await base.examine(user, __extra));
        return dot;
    }

    // tg: code/modules/mob/living/silicon/robot/examine.dm:59
    public override object examine_descriptor(mob user = null)
    {
        return I18n.T(Tx.cyborg);
    }
}
