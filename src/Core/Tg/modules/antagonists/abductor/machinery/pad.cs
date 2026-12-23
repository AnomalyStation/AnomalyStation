// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/machinery/pad.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;
using Tx = Anomaly.Core.Tg.Texts.modules_antagonists_abductor_machinery_pad;

namespace Anomaly.Core.Tg;

// The abductor pad (the ship's teleporter) and the teleport flash.

// tg: code/modules/antagonists/abductor/machinery/pad.dm:1
public partial class obj_machinery_abductor_pad : obj_machinery_abductor
{
    // tg: code/modules/antagonists/abductor/machinery/pad.dm:9
    public override object Destroy(float? force = null)
    {
        if (console != null)
        {
            console.pad = null;
            console = null;
        }
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/abductor/machinery/pad.dm:15
    public virtual async DmTask Warp(mob_living target = null)
    {
        if (target.buckled == null)
            await target.forceMove(get_turf(this));
    }

    // tg: code/modules/antagonists/abductor/machinery/pad.dm:19
    public virtual async DmTask Send()
    {
        if (teleport_target == null)
            teleport_target = GLOB.teleportlocs[pick(GLOB.teleportlocs)] as turf;
        flick("alien-pad", this);
        foreach (mob_living target in Dm.each<mob_living>(loc.contents))
        {
            if (target.loc != loc)
                continue;
            await target.forceMove(teleport_target);
            Dm.@new<obj_effect_temp_visual_dir_setting_ninja>(get_turf(target), target.dir);
            to_chat(target, span_warning(I18n.T(Tx.the_instability_of_the_warp_leaves_you)));
            Waiting.Detach(target.Stun(60));
        }
    }

    // tg: code/modules/antagonists/abductor/machinery/pad.dm:29
    public virtual async DmTask Retrieve(mob_living target = null)
    {
        flick("alien-pad", this);
        Dm.@new<obj_effect_temp_visual_dir_setting_ninja>(get_turf(target), target.dir);
        await Warp(target);
    }

    // tg: code/modules/antagonists/abductor/machinery/pad.dm:34
    public virtual async DmTask doMobToLoc(object place = null, atom_movable target = null)
    {
        flick("alien-pad", this);
        await target.forceMove(place as atom);
        Dm.@new<obj_effect_temp_visual_dir_setting_ninja>(get_turf(target), target.dir);
    }

    // tg: code/modules/antagonists/abductor/machinery/pad.dm:39
    public virtual void MobToLoc(object place = null, mob_living target = null)
    {
        Dm.@new<obj_effect_temp_visual_teleport_abductor>(place);
        _addtimer(Dm.@new<datum_callback>(this, nameof(doMobToLoc), place, target), 8 * SECONDS, file: "code/modules/antagonists/abductor/machinery/pad.dm", line: 41);
    }

    // tg: code/modules/antagonists/abductor/machinery/pad.dm:43
    public virtual async DmTask doPadToLoc(object place = null)
    {
        flick("alien-pad", this);
        foreach (mob_living target in Dm.each_cast<mob_living>(get_turf(this).contents))
        {
            await target.forceMove(place as atom);
            Dm.@new<obj_effect_temp_visual_dir_setting_ninja>(get_turf(target), target.dir);
        }
    }

    // tg: code/modules/antagonists/abductor/machinery/pad.dm:49
    public virtual void PadToLoc(object place = null)
    {
        Dm.@new<obj_effect_temp_visual_teleport_abductor>(place);
        _addtimer(Dm.@new<datum_callback>(this, nameof(doPadToLoc), place), 8 * SECONDS, file: "code/modules/antagonists/abductor/machinery/pad.dm", line: 51);
    }
}

// tg: code/modules/antagonists/abductor/machinery/pad.dm:53
public partial class obj_effect_temp_visual_teleport_abductor : obj_effect_temp_visual
{
    // tg: code/modules/antagonists/abductor/machinery/pad.dm:59
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        do_sparks(10, FALSE, loc);
        return dot;
    }
}
