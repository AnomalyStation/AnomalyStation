// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/forcefields.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The whole file: the forcefield base, the mime's invisible wall, the wizard's forcefield with the forcewall spell and the heretic's
// cosmic fields.

// tg: code/game/objects/effects/forcefields.dm:1
public partial class obj_effect_forcefield : obj_effect
{
    // tg: code/game/objects/effects/forcefields.dm:12
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        if (initial_duration > 0)
            // QDEL_IN(src, initial_duration) (__DEFINES/qdel.dm:59), inline (rules 11.1 (f))
            _addtimer(Dm.@new<datum_callback>(GLOBAL_PROC, "/proc/" + nameof(GlobalProcs.qdel), initial_duration > GC_FILTER_QUEUE ? WEAKREF(this) : this), initial_duration, file: "code/game/objects/effects/forcefields.dm", line: 15);
        return dot;
    }

    // tg: code/game/objects/effects/forcefields.dm:17
    public override DmTask<object> singularity_pull(atom singularity = null, object current_size = null)
    {
        return default;
    }
}

/// The wizard's forcefield, summoned by forcewall
// tg: code/game/objects/effects/forcefields.dm:22
public partial class obj_effect_forcefield_wizard : obj_effect_forcefield
{
    // tg: code/game/objects/effects/forcefields.dm:29
    [DmParams("mapload", "caster", "flags")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        mob caster = Dm.arg(__extra, 0) as mob;
        object flags = Dm.arg(__extra, 1) ?? MAGIC_RESISTANCE;
        object dot = base.Initialize(mapload, __extra);
        if (caster != null)
            caster_weakref = WEAKREF(caster) as datum_weakref;
        antimagic_flags = Dm.num(flags);
        return dot;
    }

    // tg: code/game/objects/effects/forcefields.dm:35
    public override async DmTask<object> CanAllowThrough(atom_movable mover = null, object border_dir = null)
    {
        if (IS_WEAKREF_OF(mover, caster_weakref))
            return TRUE;
        if (isliving(mover))
        {
            mob_living living_mover = (mob_living)mover;
            if (Dm.truthy(living_mover.can_block_magic(antimagic_flags, charge_cost: 0)))
                return TRUE;
        }

        return await base.CanAllowThrough(mover, border_dir);
    }
}

/// Mime forcefields (invisible walls)
// tg: code/game/objects/effects/forcefields.dm:60
public partial class obj_effect_forcefield_mime : obj_effect_forcefield
{
    // tg: code/game/objects/effects/forcefields.dm:65
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        DmList loc_connections = Dm.list(Dm.kv(COMSIG_MOUSEDROPPED_ONTO, nameof(mousedrop_receive)));
        Waiting.NoSleep(AddElement(typeof(datum_element_connect_loc), loc_connections));
        return dot;
    }

    // tg: code/game/objects/effects/forcefields.dm:72
    [SignalHandler]
    public virtual object mousedrop_receive(atom source = null, atom_movable dropped = null, mob user = null, object @params = null)
    {
        // Reroute the call to ourselves so leanable component can trigger
        if (dropped == user)
        {
            Waiting.Detach(mouse_drop_receive(dropped, user, @params));
            return COMPONENT_CANCEL_MOUSEDROPPED_ONTO;
        }
        return null;
    }

    // tg: code/game/objects/effects/forcefields.dm:79
    public override async DmTask<object> mouse_drop_receive(atom dropped = null, mob user = null, object @params = null)
    {
        object dot = await base.mouse_drop_receive(dropped, user, @params);
        await LoadComponent(typeof(datum_component_leanable), dropped); // gaps L1
        return dot;
    }
}

// tg: code/game/objects/effects/forcefields.dm:98  GLOBAL_LIST_EMPTY_TYPED(active_cosmic_fields, /obj/effect/forcefield/cosmic_field)
public partial class datum_controller_global_vars
{
    // tg: code/game/objects/effects/forcefields.dm:98
    public DmList active_cosmic_fields;

    // tg: code/game/objects/effects/forcefields.dm:98
    public virtual void InitGlobalactive_cosmic_fields()
    {
        active_cosmic_fields = Dm.list();
        Dm.append(ref gvars_datum_init_order, "active_cosmic_fields");
    }
}

/// The cosmic heretics forcefield
// tg: code/game/objects/effects/forcefields.dm:101
public partial class obj_effect_forcefield_cosmic_field : obj_effect_forcefield
{
    // tg: code/game/objects/effects/forcefields.dm:117
    [DmParams("mapload", "flags")]
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object flags = Dm.arg(__extra, 0) ?? MAGIC_RESISTANCE;
        object dot = base.Initialize(mapload, __extra);
        antimagic_flags = Dm.num(flags);
        DmList loc_connections = TgState.Current.obj_effect_forcefield_cosmic_field__Initialize__loc_connections ??= Dm.list(
            Dm.kv(COMSIG_ATOM_ENTERED, nameof(on_entered)),
            Dm.kv(COMSIG_ATOM_EXITED, nameof(on_loc_exited)));
        Waiting.NoSleep(AddElement(typeof(datum_element_connect_loc), loc_connections));
        // Make sure that if we create a field, we apply whatever effects
        foreach (atom_movable thing in Dm.each<atom_movable>(get_turf(this)?.contents))
            on_entered(this, thing);
        return dot;
    }

    // tg: code/game/objects/effects/forcefields.dm:129
    public override object Destroy(float? force = null)
    {
        // Make sure when the field goes away that the effects don't persist
        foreach (atom_movable thing in Dm.each<atom_movable>(get_turf(this)?.contents))
            on_loc_exited(this, thing);
        Dm.remove(GLOB.active_cosmic_fields, this);
        return base.Destroy(force);
    }

    // tg: code/game/objects/effects/forcefields.dm:136
    public override async DmTask<object> CanAllowThrough(atom_movable mover = null, object border_dir = null)
    {
        if (!isliving(mover))
            return await base.CanAllowThrough(mover, border_dir);
        mob_living living_mover = (mob_living)mover;
        if (Dm.truthy(living_mover.can_block_magic(antimagic_flags, charge_cost: 0)))
            return await base.CanAllowThrough(mover, border_dir);
        // Being buckled/pulled by a cosmic heretic will allow you through cosmic fields EVEN IF you have a star mark
        if (ismob(living_mover.buckled))
        {
            var fireman = (mob_living)living_mover.buckled;
            if (Dm.truthy(fireman.has_status_effect(typeof(datum_status_effect_heretic_passive_cosmic))))
                return await base.CanAllowThrough(mover, border_dir);
        }
        if (Dm.truthy((living_mover.pulledby as mob_living)?.has_status_effect(typeof(datum_status_effect_heretic_passive_cosmic))))
            return await base.CanAllowThrough(mover, border_dir);
        if (Dm.truthy(living_mover.has_status_effect(typeof(datum_status_effect_star_mark))))
            return FALSE;
        return await base.CanAllowThrough(mover, border_dir);
    }

    // tg: code/game/objects/effects/forcefields.dm:153
    [SignalHandler]
    public virtual void on_entered(datum source = null, atom_movable thing = null)
    {
        if (isprojectile(thing) && Dm.truthy(slows_projectiles))
        {
            var bullet = (obj_projectile)thing;
            if (bullet is obj_projectile_magic_star_ball) // Don't slow down star balls
                return;
            bullet.speed *= 0.2f; // 80% Slowdown
            return;
        }
        if (!isliving(thing))
            return;
        var living_mover = (mob_living)thing;
        if (!Dm.truthy(living_mover.has_status_effect(typeof(datum_status_effect_heretic_passive_cosmic))))
            return;
        Waiting.NoSleep(living_mover.add_movespeed_modifier(typeof(datum_movespeed_modifier_cosmic_field)));
    }

    // tg: code/game/objects/effects/forcefields.dm:170
    [SignalHandler]
    public virtual void on_loc_exited(datum source = null, atom_movable thing = null)
    {
        if (isprojectile(thing) && Dm.truthy(slows_projectiles))
        {
            var bullet = (obj_projectile)thing;
            if (bullet is obj_projectile_magic_star_ball) // Don't speed up star balls
                return;
            bullet.speed /= 0.2f; // 80% Slowdown
            return;
        }
        if (!isliving(thing))
            return;
        var living_mover = (mob_living)thing;
        if (!Dm.truthy(living_mover.has_status_effect(typeof(datum_status_effect_heretic_passive_cosmic))))
            return;
        living_mover.remove_movespeed_modifier(typeof(datum_movespeed_modifier_cosmic_field));
    }

    /// Adds the ability to slow down any projectiles that enters any turf we occupy
    // tg: code/game/objects/effects/forcefields.dm:188
    public virtual void slows_projectiles__proc()
    {
        slows_projectiles = TRUE;
    }

    /// Adds our cosmic field to the global list which bombs check to see if they have to stop exploding
    // tg: code/game/objects/effects/forcefields.dm:192
    public virtual void prevents_explosions()
    {
        Dm.append(GLOB.active_cosmic_fields, this);
    }
}

public sealed partial class TgState
{
    // tg: code/game/objects/effects/forcefields.dm:119  /obj/effect/forcefield/cosmic_field/Initialize's var/static/list/loc_connections
    internal DmList obj_effect_forcefield_cosmic_field__Initialize__loc_connections;
}
