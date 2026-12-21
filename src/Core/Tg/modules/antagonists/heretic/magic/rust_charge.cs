// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/heretic/magic/rust_charge.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// Rust charge, a charge action that can only be started on rust (and only destroys rust tiles)
// tg: code/modules/antagonists/heretic/magic/rust_charge.dm:2
public partial class datum_action_cooldown_mob_cooldown_charge_rust : datum_action_cooldown_mob_cooldown_charge
{
    // tg: code/modules/antagonists/heretic/magic/rust_charge.dm:12
    public override async DmTask<object> Activate(atom target_atom = null)
    {
        var start_turf = get_turf(owner) as turf_open;
        if (start_turf == null || !HAS_TRAIT(start_turf, TRAIT_RUSTY))
            return FALSE;
        StartCooldown(135 * SECONDS, 135 * SECONDS);
        var living = (mob_living)owner;
        living.damage_resistance += 100;
        RegisterSignal(owner, COMSIG_FINISHED_CHARGE, nameof(affect_aoe));
        await charge_sequence(owner, target_atom, charge_delay, charge_past);
        StartCooldown();
        return TRUE;
    }

    // tg: code/modules/antagonists/heretic/magic/rust_charge.dm:24
    [SignalHandler]
    public override object on_move(atom source = null, atom new_loc = null, params object[] __extra)
    {
        var victim = get_turf(owner);
        if (!Dm.truthy(actively_moving))
            return COMPONENT_MOVABLE_BLOCK_PRE_MOVE;
        Dm.@new<obj_effect_temp_visual_decoy_fading>(source.loc, source);
        Waiting.Detach(DestroySurroundings(source as atom_movable)); // INVOKE_ASYNC
        var living_owner = (mob_living)owner;
        Waiting.NoSleep(living_owner.do_rust_heretic_act(victim));
        foreach (object dir in Dm.each(GLOB.alldirs))
        {
            if (get_step(victim, Dm.num(dir)) is turf nearby_turf)
                Waiting.NoSleep(living_owner.do_rust_heretic_act(nearby_turf));
        }
        return null;
    }

    // tg: code/modules/antagonists/heretic/magic/rust_charge.dm:37
    public override async DmTask DestroySurroundings(atom_movable charger = null)
    {
        if (!Dm.truthy(destroy_objects))
            return;
        foreach (object dir in Dm.each(GLOB.alldirs))
        {
            var source = get_turf(owner);
            var next_turf = get_step(charger, Dm.num(dir)) as turf_closed;
            if (source == null || next_turf == null)
                continue;
            Dm.append(SSexplosions.medturf, next_turf);
        }
        await DmTask.CompletedTask;
    }

    // tg: code/modules/antagonists/heretic/magic/rust_charge.dm:46
    [SignalHandler]
    public override void on_bump(atom_movable source = null, atom target = null)
    {
        if (owner == target)
            return;
        if (Dm.truthy(destroy_objects))
        {
            if (isturf(target))
                Waiting.Detach(DestroySurroundings(source)); // INVOKE_ASYNC
            if (isobj(target) && Dm.truthy(target.density))
                Dm.append(SSexplosions.med_mov_atom, target);
        }

        Waiting.Detach(DestroySurroundings(source)); // INVOKE_ASYNC
        Waiting.NoSleep(try_hit_target(source, target));
    }

    // tg: code/modules/antagonists/heretic/magic/rust_charge.dm:57
    [SignalHandler]
    public virtual void affect_aoe()
    {
        UnregisterSignal(owner, COMSIG_FINISHED_CHARGE);
        foreach (mob_living nearby_mob in Dm.each<mob_living>(view(1, owner)))
        {
            if (nearby_mob == owner)
                continue;
            Waiting.NoSleep(nearby_mob.apply_damage(charge_damage, BRUTE, wound_bonus: CANT_WOUND));
            Waiting.NoSleep(nearby_mob.Knockdown(5 * SECONDS));
        }
        var living = (mob_living)owner;
        living.damage_resistance -= 100;
    }
}
