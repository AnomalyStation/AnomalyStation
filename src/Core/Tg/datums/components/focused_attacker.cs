// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/focused_attacker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/**
 * Increases our attack damage every time we attack the same target
 * Not compatible with any other component or status effect which modifies attack damage
 */
// tg: code/datums/components/focused_attacker.dm:7
public partial class datum_component_focused_attacker : datum_component
{
    // tg: code/datums/components/focused_attacker.dm:19
    [DmParams("gain_per_attack", "maximum_gain")]
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        object gain_per_attack = Dm.arg(__extra, 0) ?? 5;
        object maximum_gain = Dm.arg(__extra, 1) ?? 25;
        object dot = await base.Initialize(__extra);
        if (!isliving(parent) && !isitem(parent))
            return COMPONENT_INCOMPATIBLE;
        this.maximum_gain = maximum_gain;
        this.gain_per_attack = gain_per_attack;
        return dot;
    }

    // tg: code/datums/components/focused_attacker.dm:26
    public override object Destroy(float? force = null)
    {
        if (last_target != null)
            UnregisterSignal(last_target, COMSIG_QDELETING);
        return base.Destroy(force);
    }

    // tg: code/datums/components/focused_attacker.dm:31
    public override async DmTask RegisterWithParent()
    {
        if (isliving(parent))
            RegisterSignal(parent, COMSIG_LIVING_UNARMED_ATTACK, nameof(pre_mob_attack));
        else
            RegisterSignal(parent, COMSIG_ITEM_PRE_ATTACK, nameof(pre_item_attack));
    }

    // tg: code/datums/components/focused_attacker.dm:37
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        UnregisterSignal(parent, Dm.list(COMSIG_LIVING_UNARMED_ATTACK, COMSIG_ITEM_PRE_ATTACK));
    }

    /// Before a mob attacks, try increasing its attack power
    // tg: code/datums/components/focused_attacker.dm:41
    [SignalHandler]
    public virtual void pre_mob_attack(mob_living attacker = null, atom target = null)
    {
        if (target == null || isturf(target))
            return;
        if (target == last_target)
        {
            if (attacker.melee_damage_lower - Dm.initial(attacker, (mob_living p) => p.melee_damage_lower) >= Dm.num(maximum_gain))
                return;
            attacker.melee_damage_lower += Dm.num(gain_per_attack);
            attacker.melee_damage_upper += Dm.num(gain_per_attack);
            return;
        }

        attacker.melee_damage_lower = Dm.initial(attacker, (mob_living p) => p.melee_damage_lower);
        attacker.melee_damage_upper = Dm.initial(attacker, (mob_living p) => p.melee_damage_upper);
        register_new_target(target);
    }

    /// Before an item attacks, try increasing its attack power
    // tg: code/datums/components/focused_attacker.dm:54
    [SignalHandler]
    public virtual void pre_item_attack(obj_item weapon = null, atom target = null, mob_living user = null, DmList modifiers = null, DmList attack_modifiers = null)
    {
        if (target == last_target)
        {
            current_gain = Dm.num(current_gain) + Dm.num(gain_per_attack);
            attack_modifiers[FORCE_MODIFIER] = Dm.num(attack_modifiers[FORCE_MODIFIER]) + Dm.num(current_gain); // MODIFY_ATTACK_FORCE
            return;
        }

        current_gain = 0;
        register_new_target(target);
    }

    /// Register a new target
    // tg: code/datums/components/focused_attacker.dm:63
    public virtual void register_new_target(atom target = null)
    {
        if (last_target != null)
            UnregisterSignal(last_target, COMSIG_QDELETING);
        last_target = target;
        RegisterSignal(target, COMSIG_QDELETING, nameof(on_target_deleted));
    }

    /// Drop our target ref on deletion
    // tg: code/datums/components/focused_attacker.dm:70
    [SignalHandler]
    public virtual void on_target_deleted(object target = null)
    {
        last_target = null;
    }
}
