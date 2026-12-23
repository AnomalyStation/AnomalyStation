// Translated from tgstation (snapshot 1d99bd7f): code/modules/mob/living/silicon/ai/examine.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_mob_living_silicon_ai_examine;

namespace Anomaly.Core.Tg;

// The whole file (X3).

// tg: code/modules/mob/living/silicon/ai/examine.dm:1
public partial class mob_living_silicon_ai : mob_living_silicon
{
    // tg: code/modules/mob/living/silicon/ai/examine.dm:1
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = Dm.list();
        if (stat == DEAD)
            Dm.append(ref dot, span_warning(I18n.T(Tx.appear_to_be_non_functional, p_They(), p_s())));
        Dm.append(ref dot, span_notice(I18n.T(Tx.floor_bolts_are, p_Their(), Dm.truthy(is_anchored) ? I18n.T(Tx.tightened) : I18n.T(Tx.loose))));
        if (Dm.truthy(is_anchored))
        {
            if (!Dm.truthy(opened))
            {
                if (!Dm.truthy(emagged))
                    Dm.append(ref dot, span_notice(I18n.T(Tx.access_panel_is_but_could_be_pried, p_Their(), stat == DEAD ? I18n.T(Tx.damaged) : I18n.T(Tx.closed_and_locked))));
                else
                    Dm.append(ref dot, span_warning(I18n.T(Tx.access_panel_lock_is_sparking_the_cover, p_Their())));
            }
            else
                Dm.append(ref dot, span_notice(I18n.T(Tx.neural_network_connection_could_be_cut_t, p_Their())));
        }
        if (stat != DEAD)
        {
            if (Dm.truthy(get_brute_loss()))
            {
                if (Dm.num(get_brute_loss()) < 30)
                    Dm.append(ref dot, span_warning(I18n.T(Tx.look_slightly_dented, p_They(), p_s())));
                else
                    Dm.append(ref dot, span_warning(I18n.T(Tx.look_severely_dented, p_They(), p_s())));
            }
            if (Dm.truthy(get_fire_loss()))
            {
                if (Dm.num(get_fire_loss()) < 30)
                    Dm.append(ref dot, span_warning(I18n.T(Tx.look_slightly_charred, p_They(), p_s())));
                else
                    Dm.append(ref dot, span_warning(I18n.T(Tx.casing_is_melted_and_heat_warped, p_Their())));
            }
            if (deployed_shell != null)
                Dm.append(ref dot, I18n.T(Tx.the_wireless_networking_light_is_blinkin));
            else if (!Dm.truthy(shunted) && client == null)
                Dm.append(ref dot, I18n.T(Tx.core_exe_has_stopped_responding_ntos_is, this));
        }

        Dm.append(ref dot, await base.examine(user, __extra));
        return dot;
    }
}
