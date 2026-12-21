// Translated from tgstation (snapshot 1d99bd7f): code/datums/components/cult_kill_tracker.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

/// Component to handle the behavior of a nullrod keeping track of cultists it has crit or killed, and converting the item into a cult weapon when sacrificed
// tg: code/datums/components/cult_kill_tracker.dm:2
public partial class datum_component_cult_kill_tracker : datum_component
{
    // tg: code/datums/components/cult_kill_tracker.dm:11
    public override async DmTask<object> Initialize(params object[] __extra)
    {
        if (parent is not obj_item)
            return COMPONENT_INCOMPATIBLE;
        await DmTask.CompletedTask;
        return null;
    }

    // tg: code/datums/components/cult_kill_tracker.dm:15
    public override async DmTask RegisterWithParent()
    {
        await base.RegisterWithParent();
        RegisterSignal(parent, COMSIG_ITEM_ATTACK_ZONE, nameof(on_attack_zone));
        RegisterSignal(parent, COMSIG_ITEM_AFTERATTACK, nameof(post_hit));
        RegisterSignal(parent, COMSIG_ATOM_EXAMINE, nameof(on_examine));
        RegisterSignal(parent, COMSIG_ITEM_CULT_SACRIFICE, nameof(on_sacrificed));
        if (isgun(parent))
        {
            RegisterSignal(parent, COMSIG_PROJECTILE_ON_HIT, nameof(on_projectile_hit));
            RegisterSignal(parent, COMSIG_PROJECTILE_POST_HIT_LIVING, nameof(post_hit));
        }
    }

    // tg: code/datums/components/cult_kill_tracker.dm:24
    public override async DmTask UnregisterFromParent(params object[] __extra)
    {
        await base.UnregisterFromParent(__extra);
        UnregisterSignal(parent, Dm.list(COMSIG_ITEM_ATTACK_ZONE, COMSIG_ITEM_AFTERATTACK, COMSIG_ATOM_EXAMINE, COMSIG_ITEM_CULT_SACRIFICE, COMSIG_PROJECTILE_ON_HIT, COMSIG_PROJECTILE_POST_HIT_LIVING));
    }

    // tg: code/datums/components/cult_kill_tracker.dm:28
    public virtual void on_attack_zone(obj_item source = null, mob_living target = null, mob_living user = null)
    {
        if (!Dm.truthy((user.mind as datum_mind)?.holy_role))
            return;
        if (!Dm.truthy(IS_CULTIST(target)) || target is mob_living_carbon_human_cult_ghost)
            return;
        last_ref = WEAKREF(target);
        last_stat = target.stat;
    }

    // tg: code/datums/components/cult_kill_tracker.dm:36
    public virtual void post_hit(object source = null, mob_living target = null)
    {
        if (last_ref == null)
            return;
        var resolved_mob = (last_ref as datum_weakref)?.resolve() as mob_living; // tg: locate(last_ref)
        //If they got deleted during the processing of the attack, they're probably fucking dead.
        if (resolved_mob == null || (resolved_mob == target && resolved_mob.stat > last_stat))
            LAZYOR(ref cultists_slain, last_ref);
        last_ref = null;
        last_stat = DEAD;
    }

    // tg: code/datums/components/cult_kill_tracker.dm:45
    public virtual void on_examine(obj_item source = null, mob viewer = null, DmList examine_list = null)
    {
        if (!Dm.truthy(IS_CULTIST(viewer)) || GET_ATOM_BLOOD_DNA_LENGTH(source) == 0)
            return;

        float num_slain = Dm.length(cultists_slain);
        Dm.append(ref examine_list, span_cult_italic(I18n.T("It has the blood of [] fallen cultist[] on it. <b>Offering</b> it to Nar'sie will transform it into a [] cult weapon.",
            num_slain, num_slain == 1 ? "" : "s", num_slain >= 3 ? "powerful" : "standard")));
    }

    // tg: code/datums/components/cult_kill_tracker.dm:53
    public virtual object on_sacrificed(obj_item source = null, obj_effect_rune_convert rune = null)
    {
        float num_slain = Dm.length(cultists_slain);
        string displayed_message = Dm.text("[] glows an unholy red and begins to transform...", source);
        if (num_slain != 0 && GET_ATOM_BLOOD_DNA_LENGTH(source) != 0)
            displayed_message += Dm.text(" The blood of [] fallen cultist[] is absorbed into []!", num_slain, num_slain == 1 ? "" : "s", source);

        source.visible_message(span_cult_italic(displayed_message));
        if (num_slain == 0)
            rune.animate_convert_item(source, typeof(obj_item_melee_cultblade_dagger));
        else if (num_slain == 1)
            rune.animate_convert_item(source, typeof(obj_item_melee_cultblade));
        else
            rune.animate_convert_item(source, typeof(obj_item_melee_cultblade_halberd));
        return COMPONENT_SACRIFICE_SUCCESSFUL;
    }

    // tg: code/datums/components/cult_kill_tracker.dm:68
    public virtual void on_projectile_hit(obj_projectile source = null, atom_movable firer = null, atom target = null)
    {
        if (firer is not mob_living firer_mob || target is not mob_living target_mob)
            return;
        if (!Dm.truthy((firer_mob.mind as datum_mind)?.holy_role))
            return;
        if (!Dm.truthy(IS_CULTIST(target_mob)) || target_mob is mob_living_carbon_human_cult_ghost)
            return;
        last_ref = WEAKREF(target_mob);
        last_stat = target_mob.stat;
    }
}
