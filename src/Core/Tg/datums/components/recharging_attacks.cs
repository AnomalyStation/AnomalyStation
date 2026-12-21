// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/recharging_attacks.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Reduces the cooldown of a given action upon landing attacks, critting, or killing mobs.
// tg: code/datums/components/recharging_attacks.dm:2
public partial class datum_component_recharging_attacks : datum_component
{
    // tg: code/datums/components/recharging_attacks.dm:14
    [DmParams("recharged_action", "attack_refund", "crit_refund")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        datum_action_cooldown recharged_action = Dm.arg(__extra, 0) as datum_action_cooldown;
        if (!isbasicmob(parent) || recharged_action == null)
            return COMPONENT_INCOMPATIBLE;
        this.recharged_action = recharged_action;
        this.attack_refund = Dm.arg(__extra, 1) ?? 1 * SECONDS;
        this.crit_refund = Dm.arg(__extra, 2) ?? 5 * SECONDS;
        return null;
    }

    // tg: code/datums/components/recharging_attacks.dm:26
    public override object Destroy(float? force = null)
    {
        UnregisterSignal(recharged_action, COMSIG_QDELETING);
        recharged_action = null;
        return base.Destroy(force);
    }

    // tg: code/datums/components/recharging_attacks.dm:31
    public override async DmTask RegisterWithParent()
    {
        RegisterSignal(parent, COMSIG_HOSTILE_PRE_ATTACKINGTARGET, nameof(set_old_stat));
        RegisterSignal(parent, COMSIG_HOSTILE_POST_ATTACKINGTARGET, nameof(check_stat));
        RegisterSignal(recharged_action, COMSIG_QDELETING, nameof(on_action_qdel));
    }

    // tg: code/datums/components/recharging_attacks.dm:38
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, Dm.list(COMSIG_HOSTILE_PRE_ATTACKINGTARGET, COMSIG_HOSTILE_POST_ATTACKINGTARGET));
        if (recharged_action != null)
            UnregisterSignal(recharged_action, COMSIG_QDELETING);
    }

    // tg: code/datums/components/recharging_attacks.dm:44
    [SignalHandler]
    public virtual void set_old_stat(mob attacker = null, mob attacked = null)
    {
        if (!isliving(attacked))
            return;
        last_target = attacked;
        last_stat = attacked.stat;
    }

    // tg: code/datums/components/recharging_attacks.dm:50
    [SignalHandler]
    public virtual void check_stat(mob_living attacker = null, mob_living attacked = null, object success = null)
    {
        if (!isliving(attacked) || attacked != last_target || Dm.truthy(attacker.faction_check_atom(attacked)))
            return;

        object final_refund = attack_refund;
        if (QDELETED(attacked) || (Dm.eq(attacked.stat, DEAD) && !Dm.eq(last_stat, DEAD))) //The target is dead and we killed them - full refund
            final_refund = recharged_action.cooldown_time;
        else if (!Dm.eq(attacked.stat, STABLE) && Dm.eq(last_stat, STABLE)) //We knocked the target unconscious - partial refund
            final_refund = crit_refund;

        recharged_action.next_use_time -= Dm.num(final_refund);
        Waiting.NoSleep(recharged_action.build_all_button_icons());
    }

    // tg: code/datums/components/recharging_attacks.dm:63
    [SignalHandler]
    public virtual void on_action_qdel()
    {
        qdel(this);
    }
}
