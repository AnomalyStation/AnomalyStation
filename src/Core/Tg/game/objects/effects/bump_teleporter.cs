// Translated from tgstation (snapshot 1d99bd7f): code/game/objects/effects/bump_teleporter.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.game_objects_effects_bump_teleporter;

namespace Anomaly.Core.Tg;

/// Abstract effect, that when a mob touches it, it will forceMove them to the teleporter-exit point (that matches the ID set map-side).
// tg: code/game/objects/effects/bump_teleporter.dm:3
public partial class obj_effect_bump_teleporter : obj_effect
{
    /// id of this bump_teleporter: declared here because the maps give it text (the converter would type a var named id as a path)
    // tg: code/game/objects/effects/bump_teleporter.dm:12
    public object id;

    // tg: code/game/objects/effects/bump_teleporter.dm:3  (the var block: a hand-declared var makes the class hand-written)
    public obj_effect_bump_teleporter()
    {
        name = I18n.T(Tx.bump_teleporter_forcemove);
        desc = I18n.T(Tx.use_me_when_you_want_to_move);
        icon = Dm.resource("icons/hud/screen_gen.dmi");
        icon_state = "x2";
        invisibility = 101;
        anchored = 1;
        density = 1;
        opacity = 0;
    }

    // tg: code/game/objects/effects/bump_teleporter.dm:18
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        DmList all = TgState.Current.obj_effect_bump_teleporter__AllTeleporters;
        LAZYADD(ref all, this);
        TgState.Current.obj_effect_bump_teleporter__AllTeleporters = all;
        return dot;
    }

    // tg: code/game/objects/effects/bump_teleporter.dm:22
    public override object Destroy(float? force = null)
    {
        DmList all = TgState.Current.obj_effect_bump_teleporter__AllTeleporters;
        LAZYREMOVE(ref all, this);
        TgState.Current.obj_effect_bump_teleporter__AllTeleporters = all;
        return base.Destroy(force);
    }

    // tg: code/game/objects/effects/bump_teleporter.dm:26
    public override async DmTask<object> singularity_act()
    {
        return null;
    }

    // tg: code/game/objects/effects/bump_teleporter.dm:29
    public override async DmTask<object> singularity_pull(atom singularity = null, object current_size = null)
    {
        return null;
    }

    // tg: code/game/objects/effects/bump_teleporter.dm:32
    public override object Bumped(atom_movable bumper = null)
    {
        if (!Dm.truthy(validate_setup(bumper)))
            return null;

        foreach (obj_effect_bump_teleporter teleporter in Dm.each<obj_effect_bump_teleporter>(TgState.Current.obj_effect_bump_teleporter__AllTeleporters))
        {
            if (Dm.eq(teleporter.id, id_target))
            {
                Waiting.Detach(teleport_action(bumper, get_turf(teleporter))); //Teleport to location with correct id.
                return null;
            }
        }

        stack_trace(Dm.text("Bump_teleporter [] could not find a teleporter with id []!", this, id_target), "code/game/objects/effects/bump_teleporter.dm", 41);
        return null;
    }

    /// Check to see if our teleporter was set up correctly mapside. Return TRUE if everything is fine, FALSE if not.
    // tg: code/game/objects/effects/bump_teleporter.dm:44
    public virtual object validate_setup(atom_movable checkable = null)
    {
        if (!ismob(checkable))
            return FALSE;

        if (!Dm.truthy(id_target))
        {
            string message = Dm.text("Bump teleporter [] at [] has no id_target set.", this, AREACOORD(this));
            stack_trace(message, "code/game/objects/effects/bump_teleporter.dm", 52);
            log_mapping(message);
            return FALSE;
        }

        return TRUE;
    }

    /// Actually move our target atom from one position to another. Override this proc on subtypes for specific teleportation methods.
    // tg: code/game/objects/effects/bump_teleporter.dm:59
    public virtual async DmTask teleport_action(atom_movable target = null, turf destination = null)
    {
        await target.forceMove(destination);
    }
}

/// Subtype that uses do_teleport instead, to leverage any NO_TELEPORT traits that you might need to add in a given map
// tg: code/game/objects/effects/bump_teleporter.dm:64
public partial class obj_effect_bump_teleporter_filtering : obj_effect_bump_teleporter
{
    // tg: code/game/objects/effects/bump_teleporter.dm:69
    public override async DmTask teleport_action(atom_movable target = null, turf destination = null)
    {
        await do_teleport(target, destination, channel: TELEPORT_CHANNEL_QUANTUM);
    }
}

public sealed partial class TgState
{
    // tg: code/game/objects/effects/bump_teleporter.dm:16  /obj/effect/bump_teleporter/var/static/list/AllTeleporters
    internal DmList obj_effect_bump_teleporter__AllTeleporters;
}
