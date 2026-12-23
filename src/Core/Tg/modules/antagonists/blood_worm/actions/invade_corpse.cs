// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/blood_worm/actions/invade_corpse.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_blood_worm_actions_invade_corpse;

namespace Anomaly.Core.Tg;

// The whole file: the worm's invade action, used by clicking a corpse or dragging the worm onto it; five seconds later the worm takes the body.

// tg: code/modules/antagonists/blood_worm/actions/invade_corpse.dm:1
public partial class datum_action_cooldown_mob_cooldown_blood_worm_invade : datum_action_cooldown_mob_cooldown_blood_worm
{
    // tg: code/modules/antagonists/blood_worm/actions/invade_corpse.dm:12
    public override async DmTask<object> Grant(mob grant_to = null, params object[] __extra)
    {
        object dot = await base.Grant(grant_to, __extra);
        if (owner == null)
            return dot;
        RegisterSignal(owner, COMSIG_MOUSEDROP_ONTO, nameof(on_dragged_onto));
        return dot;
    }

    // tg: code/modules/antagonists/blood_worm/actions/invade_corpse.dm:18
    public override async DmTask Remove(mob remove_from = null)
    {
        await base.Remove(remove_from);
        UnregisterSignal(remove_from, COMSIG_MOUSEDROP_ONTO);
    }

    // tg: code/modules/antagonists/blood_worm/actions/invade_corpse.dm:22
    public override async DmTask<object> IsAvailable(float? feedback = null)
    {
        if (!(owner is mob_living_basic_blood_worm))
            return FALSE;
        return await base.IsAvailable(feedback);
    }

    /// <summary>If we drag ourselves onto a corpse (or a live human) then try and climb in.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/invade_corpse.dm:28
    [SignalHandler]
    public virtual object on_dragged_onto(atom_movable source = null, atom over = null, mob user = null)
    {
        if (user != owner || !ishuman(over))
            return null;
        Waiting.Detach(Activate(over));
        return COMPONENT_CANCEL_MOUSEDROP_ONTO;
    }

    // tg: code/modules/antagonists/blood_worm/actions/invade_corpse.dm:35
    public override async DmTask<object> Activate(atom target = null)
    {
        if (!ishuman(target))
            return FALSE;

        mob_living_basic_blood_worm worm = owner as mob_living_basic_blood_worm;
        mob_living_carbon_human victim = target as mob_living_carbon_human;

        if (!Dm.truthy(await worm.Adjacent(victim)))
        {
            victim.balloon_alert(worm, I18n.T(Tx.too_far_away));
            return FALSE;
        }
        if (!Dm.truthy(await victim.IsReachableBy(worm)))
        {
            victim.balloon_alert(worm, I18n.T(Tx.cant_reach));
            return FALSE;
        }

        await unset_click_ability(worm, refund_cooldown: FALSE); // If you fail after this point, it's because your attempt got interrupted or because the victim is invalid.

        if (!invade_check(worm, victim, feedback: TRUE))
            return TRUE; // Don't bite the victim.

        worm.visible_message(
            message: span_danger(I18n.T(Tx.starts_entering, worm, victim)),
            self_message: span_notice(I18n.T(Tx.you_start_entering, victim)),
            blind_message: span_hear(I18n.T(Tx.you_hear_squeezing)));

        if (!Dm.truthy(await do_after(worm, 5 * SECONDS, victim, extra_checks: Dm.@new<datum_callback>(this, nameof(invade_check), worm, victim))))
            return TRUE; // Don't bite the victim.

        worm.enter_host(victim);

        return await base.Activate(target);
    }

    /// <summary>See if we can invade something.</summary>
    // tg: code/modules/antagonists/blood_worm/actions/invade_corpse.dm:68
    public virtual bool invade_check(mob_living_basic_blood_worm worm = null, mob_living_carbon_human victim = null, object feedback = null)
    {
        if (HAS_TRAIT(victim, TRAIT_BLOOD_WORM_HOST))
        {
            if (Dm.truthy(feedback))
                victim.balloon_alert(worm, I18n.T(Tx.already_a_host));
            return false;
        }
        if (victim.stat != DEAD)
        {
            if (Dm.truthy(feedback))
                victim.balloon_alert(worm, I18n.T(Tx.still_alive));
            return false;
        }
        if (!Dm.truthy(CAN_HAVE_BLOOD(victim)))
        {
            if (Dm.truthy(feedback))
                victim.balloon_alert(worm, I18n.T(Tx.no_blood));
            return false;
        }
        if (Dm.num(victim.get_blood_volume()) + worm.health * BLOOD_WORM_HEALTH_TO_BLOOD <= worm.get_eject_volume_threshold())
        {
            if (Dm.truthy(feedback))
                victim.balloon_alert(worm, I18n.T(Tx.not_enough_blood_for_control));
            return false;
        }
        return true;
    }
}
