// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/powerup.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file (the capture the flag arena's ammo drop is the first user). The var blocks are generated.

// tg: code/game/objects/effects/powerup.dm:1
public partial class obj_effect_powerup : obj_effect
{
    // tg: code/game/objects/effects/powerup.dm:18
    [DmParams("mapload")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (Dm.truthy(lifetime))
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(qdel), Dm.num(lifetime) > GC_FILTER_QUEUE ? WEAKREF(this) : this), Dm.num(lifetime), file: "code/game/objects/effects/powerup.dm", line: 21); // QDEL_IN(src, lifetime)
        Waiting.NoSleep(AddElement(typeof(datum_element_connect_loc), TgState.Current.obj_effect_powerup__loc_connections));
        return dot;
    }

    // tg: code/game/objects/effects/powerup.dm:27
    [SignalHandler]
    public virtual void on_entered(datum source = null, atom_movable movable_atom = null, params object[] __extra)
    {
        Waiting.NoSleep(trigger(movable_atom as mob_living));
    }

    // tg: code/game/objects/effects/powerup.dm:31
    public override async DmTask<object> Bump(atom bumped_atom = null)
    {
        await trigger(bumped_atom as mob_living);
        return null;
    }

    // tg: code/game/objects/effects/powerup.dm:34
    public override object Bumped(atom_movable movable_atom = null)
    {
        Waiting.NoSleep(trigger(movable_atom as mob_living));
        return null;
    }

    /// Triggers the effect of the powerup on the target, returns FALSE if the target is not /mob/living, is dead or the cooldown hasn't finished, returns TRUE otherwise
    // tg: code/game/objects/effects/powerup.dm:38
    public virtual async DmTask<object> trigger(mob_living target = null)
    {
        if (target == null || target.stat == DEAD)
            return FALSE;
        if (Dm.truthy(respawn_time))
        {
            if (!(respawn_cooldown <= world.time)) // COOLDOWN_FINISHED(src, respawn_cooldown)
                return FALSE;
            respawn_cooldown = world.time + Dm.num(respawn_time); // COOLDOWN_START(src, respawn_cooldown, respawn_time)
            alpha = 100;
            _addtimer(Dm.@new<datum_callback>(this, nameof(restore_alpha)), Dm.num(respawn_time), file: "code/game/objects/effects/powerup.dm", line: 47); // VARSET_CALLBACK(src, alpha, initial(alpha))
        }
        else
            qdel(this);
        if (Dm.truthy(pickup_message))
            to_chat(target, span_notice(Dm.text("[]", pickup_message)));
        if (Dm.truthy(pickup_sound))
            playsound(get_turf(target), pickup_sound, 50, TRUE, -1);
        await DmTask.CompletedTask;
        return TRUE;
    }

    // tg: code/game/objects/effects/powerup.dm:47  VARSET_CALLBACK(src, alpha, initial(alpha))
    [DmCallable]
    public virtual void restore_alpha() => alpha = Dm.initial(GetType(), (obj_effect_powerup p) => p.alpha);
}

public sealed partial class TgState
{
    // tg: code/game/objects/effects/powerup.dm:21  var/static/list/loc_connections = list(COMSIG_ATOM_ENTERED = PROC_REF(on_entered))
    internal DmList obj_effect_powerup__loc_connections = Dm.list(
        Dm.kv(COMSIG_ATOM_ENTERED, nameof(obj_effect_powerup.on_entered)));
}

// tg: code/game/objects/effects/powerup.dm:60
public partial class obj_effect_powerup_health : obj_effect_powerup
{
    // tg: code/game/objects/effects/powerup.dm:77
    public override async DmTask<object> trigger(mob_living target = null)
    {
        object dot = await base.trigger(target);
        if (!Dm.truthy(dot))
            return dot;
        if (Dm.truthy(full_heal))
            await target.fully_heal(Dm.num(heal_flags));
        else if (Dm.truthy(heal_amount))
            await target.heal_ordered_damage(heal_amount, Dm.list(BRUTE, BURN));
        return dot;
    }
}

// tg: code/game/objects/effects/powerup.dm:94
public partial class obj_effect_powerup_ammo : obj_effect_powerup
{
    // tg: code/game/objects/effects/powerup.dm:105
    public override async DmTask<object> trigger(mob_living target = null)
    {
        object dot = await base.trigger(target);
        if (!Dm.truthy(dot))
            return dot;
        foreach (obj_item gun in Dm.each<obj_item>(target.get_all_contents()))
        {
            if (!isgun(gun) && !istype(gun, typeof(obj_item_flamethrower)))
                continue;
            gun.SEND_SIGNAL(COMSIG_ITEM_RECHARGED, Dm.list(gun));
        }
        return dot;
    }
}

// tg: code/game/objects/effects/powerup.dm:116
public partial class obj_effect_powerup_speed : obj_effect_powerup
{
    // tg: code/game/objects/effects/powerup.dm:122
    public override async DmTask<object> trigger(mob_living target = null)
    {
        object dot = await base.trigger(target);
        if (!Dm.truthy(dot))
            return dot;
        await target.apply_status_effect(typeof(datum_status_effect_lightningorb));
        return dot;
    }
}

// tg: code/game/objects/effects/powerup.dm:127
public partial class obj_effect_powerup_mayhem : obj_effect_powerup
{
    // tg: code/game/objects/effects/powerup.dm:132
    public override async DmTask<object> trigger(mob_living target = null)
    {
        object dot = await base.trigger(target);
        if (!Dm.truthy(dot))
            return dot;
        await target.apply_status_effect(typeof(datum_status_effect_mayhem));
        return dot;
    }
}
