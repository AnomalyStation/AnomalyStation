// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/glands/mindshock.dm and quantum.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_equipment_glands_mindshock;

namespace Anomaly.Core.Tg;

// tg: code/modules/antagonists/abductor/equipment/glands/mindshock.dm:1
public partial class obj_item_organ_heart_gland_mindshock : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/mindshock.dm:11
    public override async DmTask activate()
    {
        to_chat(owner, span_notice(I18n.T(Tx.you_get_a_headache)));

        turf owner_turf = get_turf(owner);
        foreach (object O in Dm.each(orange_through_floors(4, owner_turf)))
        {
            if (O is not mob_living_carbon target)
                continue;
            if (target == owner)
                continue;
            if (HAS_MIND_TRAIT(target, TRAIT_MINDSHIELD))
            {
                to_chat(target, span_notice(I18n.T(Tx.you_hear_a_faint_hum_fill_your)));
                continue;
            }

            // tg picks between 1 and 3 here (pick(1,3)), so the confusion case never comes up.
            switch (Dm.num(pick(1, 3)))
            {
                case 1:
                    to_chat(target, span_userdanger(I18n.T(Tx.you_hear_a_loud_buzz_in_your)));
                    await target.Stun(50);
                    break;
                case 2:
                    to_chat(target, span_warning(I18n.T(Tx.you_hear_an_annoying_buzz_in_your)));
                    await target.adjust_confusion(15 * SECONDS);
                    await target.adjust_organ_loss(ORGAN_SLOT_BRAIN, 10, 160);
                    break;
                case 3:
                    await target.adjust_hallucinations(150 * SECONDS);
                    break;
            }
        }
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/mindshock.dm:38
    public override async DmTask<object> mind_control(object command = null, mob_living user = null)
    {
        if (!ownerCheck() || !Dm.truthy(mind_control_uses) || Dm.truthy(active_mind_control))
            return FALSE;
        mind_control_uses--;
        foreach (object M in Dm.each(oview(7, owner)))
        {
            if (M is not mob target_mob || !ishuman(target_mob))
                continue;
            var target_human = target_mob as mob_living_carbon_human;
            if (Dm.truthy(IS_UNCONSCIOUS_OR_CRIT(target_human)))
                continue;

            if (HAS_MIND_TRAIT(target_human, TRAIT_UNCONVERTABLE))
            {
                to_chat(target_human, span_notice(I18n.T(Tx.you_hear_a_low_drone_as_something)));
                continue;
            }

            Dm.append(ref broadcasted_mobs, target_human);
            to_chat(target_human, span_userdanger(I18n.T(Tx.you_suddenly_feel_an_irresistible_compul)));
            to_chat(target_human, span_mind_control(Dm.text("[]", command)));

            message_admins(Dm.text("[] broadcasted an abductor mind control message from [] to []: []", key_name(user), key_name(owner), key_name(target_human), command));
            user.log_message(Dm.text("broadcasted an abductor mind control message from [] to []: []", key_name(owner), key_name(target_human), command), LOG_GAME);

            var mind_alert = target_human.throw_alert(ALERT_MIND_CONTROL, typeof(atom_movable_screen_alert_mind_control)) as atom_movable_screen_alert_mind_control;
            mind_alert.command = command;
        }

        if (broadcasted_mobs != null && broadcasted_mobs.len > 0)
        {
            active_mind_control = TRUE;
            _addtimer(Dm.@new<datum_callback>(this, nameof(clear_mind_control)), mind_control_duration, file: "code/modules/antagonists/abductor/equipment/glands/mindshock.dm", line: 67);
        }

        update_gland_hud();
        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/mindshock.dm:68
    public override object clear_mind_control()
    {
        if (!Dm.truthy(active_mind_control) || broadcasted_mobs == null || broadcasted_mobs.len == 0)
            return FALSE;
        foreach (object target_mob in Dm.each(broadcasted_mobs))
        {
            var target_human = target_mob as mob_living_carbon_human;
            to_chat(target_human, span_userdanger(I18n.T(Tx.you_feel_the_compulsion_fade_and_you)));
            target_human.clear_alert(ALERT_MIND_CONTROL);
        }
        active_mind_control = FALSE;
        return TRUE;
    }
}

// tg: code/modules/antagonists/abductor/equipment/glands/quantum.dm:1
public partial class obj_item_organ_heart_gland_quantum : obj_item_organ_heart_gland
{
    // tg: code/modules/antagonists/abductor/equipment/glands/quantum.dm:11
    public override async DmTask activate()
    {
        if (entangled_mob != null)
            return;
        foreach (object M in Dm.each(oview(7, owner)))
        {
            if (!iscarbon(M))
                continue;
            entangled_mob = M as mob_living_carbon;
            _addtimer(Dm.@new<datum_callback>(this, nameof(quantum_swap)), rand(1 * MINUTES, 4 * MINUTES), file: "code/modules/antagonists/abductor/equipment/glands/quantum.dm", line: 18);
            return;
        }
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/quantum.dm:21
    public virtual async DmTask quantum_swap()
    {
        if (QDELETED(entangled_mob))
        {
            entangled_mob = null;
            return;
        }
        turf T = get_turf(owner);
        await do_teleport(owner, get_turf(entangled_mob), null, channel: TELEPORT_CHANNEL_QUANTUM);
        await do_teleport(entangled_mob, T, null, channel: TELEPORT_CHANNEL_QUANTUM);
        to_chat(owner, span_warning(I18n.T(Tx.you_suddenly_find_yourself_somewhere_els)));
        to_chat(entangled_mob, span_warning(I18n.T(Tx.you_suddenly_find_yourself_somewhere_els)));
        if (!Dm.truthy(active_mind_control)) //Do not reset entangled mob while mind control is active
            entangled_mob = null;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/quantum.dm:33
    public override async DmTask<object> mind_control(object command = null, mob_living user = null)
    {
        object dot = await base.mind_control(command, user);
        if (Dm.truthy(dot))
        {
            if (entangled_mob != null && ishuman(entangled_mob) && entangled_mob.stat != DEAD)
            {
                to_chat(entangled_mob, span_userdanger(I18n.T(Tx.you_suddenly_feel_an_irresistible_compul)));
                to_chat(entangled_mob, span_mind_control(Dm.text("[]", command)));
                var mind_alert = entangled_mob.throw_alert(ALERT_MIND_CONTROL, typeof(atom_movable_screen_alert_mind_control)) as atom_movable_screen_alert_mind_control;
                mind_alert.command = command;
                message_admins(Dm.text("[] mirrored an abductor mind control message to []: []", key_name(owner), key_name(entangled_mob), command));
                user.log_message(Dm.text("mirrored an abductor mind control message to []: []", key_name(entangled_mob), command), LOG_GAME);
                update_gland_hud();
            }
        }
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/glands/quantum.dm:44
    public override object clear_mind_control()
    {
        if (Dm.truthy(active_mind_control))
        {
            to_chat(entangled_mob, span_userdanger(I18n.T(Tx.you_feel_the_compulsion_fade_and_you_2)));
            entangled_mob.clear_alert(ALERT_MIND_CONTROL);
        }
        return base.clear_mind_control();
    }
}
