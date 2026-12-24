// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/blood_worm_tester.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_blood_worm_tester;

namespace Anomaly.Core.Tg;

// The whole file: the single-use hemoparasite testing tool security orders, which jabs a human and reports a blood worm host after
// three seconds. The var block is generated.

// tg: code/modules/antagonists/blood_worm/blood_worm_tester.dm:1
public partial class obj_item_blood_worm_tester : obj_item
{
    // tg: code/modules/antagonists/blood_worm/blood_worm_tester.dm:16
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        Waiting.NoSleep(AddElement(typeof(datum_element_update_icon_updates_onmob)));
        update_appearance(Dm.bitor(UPDATE_ICON_STATE, UPDATE_DESC));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_tester.dm:21
    public override async DmTask<object> update_icon_state(params object[] __extra)
    {
        icon_state = Dm.truthy(spent) ? "tester_spent" : "tester";
        inhand_icon_state = Dm.truthy(spent) ? "blood_worm_tester_spent" : "blood_worm_tester";
        return await base.update_icon_state(__extra);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_tester.dm:26
    public override object update_desc(float? updates = null)
    {
        desc = I18n.Kept(Tx.text, Dm.initial(this, nameof(desc)), Dm.truthy(spent) ? I18n.T(Tx.this_one_is_spent) : I18n.T(Tx.its_loaded_for_a_single_use));
        return base.update_desc(updates);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_tester.dm:30
    public override async DmTask<object> attack__proc(mob_living target_mob = null, mob_living user = null, DmList modifiers = null, object attack_modifiers = null, params object[] __extra)
    {
        if (Dm.truthy(spent))
        {
            target_mob.balloon_alert(user, I18n.T(Tx.already_spent));
            return null;
        }
        if (!ISADVANCEDTOOLUSER(user))
        {
            target_mob.balloon_alert(user, I18n.T(Tx.needs_dexterity));
            return null;
        }
        if (!ishuman(target_mob))
        {
            target_mob.balloon_alert(user, I18n.T(Tx.target_a_human));
            return null;
        }
        if (!Dm.truthy(target_mob.try_inject(user, injection_flags: INJECT_TRY_SHOW_ERROR_MESSAGE)))
            return null;

        if (target_mob != user)
        {
            user.visible_message(
                message: span_danger(I18n.T(Tx.jab_with, user, user.p_s(), target_mob, this)),
                self_message: span_danger(I18n.T(Tx.you_jab_with, target_mob, this)),
                ignored_mobs: target_mob);

            target_mob.show_message(
                msg: span_userdanger(I18n.T(Tx.jab_you_with, user, user.p_s(), this)),
                type: MSG_VISUAL);
        }
        else
        {
            user.visible_message(
                message: span_notice(I18n.T(Tx.jab_with_2, user, user.p_s(), user.p_themselves(), this)),
                self_message: span_notice(I18n.T(Tx.you_jab_yourself_with, this)));
        }

        log_combat(user, target_mob, "tested", this);

        target_mob.painful_scream();
        await target_mob.apply_damage(rand(10, 15), BRUTE, def_zone: check_zone(user.zone_selected), wound_bonus: CANT_WOUND, attack_direction: get_dir(user, target_mob), attacking_item: this);
        await target_mob.add_mood_event("tester", typeof(datum_mood_event_jabbed_with_tester));

        playsound(this, Dm.resource("sound/items/hypospray.ogg"), 50, TRUE);

        await say(I18n.T(Tx.scanning));

        // Handling it as a timer instead of a do_after prevents abusing the do_after to do antag checks.
        // Otherwise, if the target runs away from the testing do_after, then that means they're likely a host.
        // So, contrary to intuition, having this on a timer is way better for the blood worms than a do_after.
        _addtimer(Dm.@new<datum_callback>(this, nameof(report_results), HAS_TRAIT(target_mob, TRAIT_BLOOD_WORM_HOST) ? TRUE : FALSE), 3 * SECONDS, file: "code/modules/antagonists/blood_worm/blood_worm_tester.dm", line: 76);

        spent = TRUE;
        update_appearance(Dm.bitor(UPDATE_ICON_STATE, UPDATE_DESC));
        return null;
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_tester.dm:78
    public virtual object can_inject(mob_living target_mob = null, mob_living user = null, object target_zone = null)
    {
        return target_mob.try_inject(user, target_zone, injection_flags: INJECT_TRY_SHOW_ERROR_MESSAGE);
    }

    // tg: code/modules/antagonists/blood_worm/blood_worm_tester.dm:81
    public virtual async DmTask report_results(object is_worm = null)
    {
        if (Dm.truthy(is_worm))
        {
            await say(I18n.T(Tx.active_hemoparasite_presence_detected));
            playsound(this, Dm.resource("sound/machines/beep/twobeep.ogg"), 50, TRUE);
        }
        else
        {
            await say(I18n.T(Tx.no_anomalous_readings_found));
            playsound(this, Dm.resource("sound/machines/buzz/buzz-two.ogg"), 40, TRUE);
        }
    }
}
