// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/machinery/camera.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The abductors' human observation console: a remote camera eye whose actions drive the ship's pad and the vest.

// tg: code/modules/antagonists/abductor/machinery/camera.dm:1
public partial class obj_machinery_computer_camera_advanced_abductor : obj_machinery_computer_camera_advanced
{
    // tg: code/game/machinery/computer/camera_advanced.dm:150
    public override async DmTask<object> can_use(mob_living user = null)
    {
        if (!HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_KNOWLEDGE))
            return FALSE;
        return await base.can_use(user);
    }

    // tg: code/modules/antagonists/abductor/machinery/camera.dm:20
    public override object Destroy(float? force = null)
    {
        if (console != null)
        {
            console.camera = null;
            console = null;
        }
        return base.Destroy(force);
    }

    // tg: code/modules/antagonists/abductor/machinery/camera.dm:26
    public override async DmTask<object> CreateEye()
    {
        object dot = await base.CreateEye();
        //For observers
        eyeobj.icon = Dm.resource("icons/mob/eyemob.dmi");
        eyeobj.icon_state = "abductor_camera";
        //For the user
        eyeobj.set_user_icon(eyeobj.icon, eyeobj.icon_state);
        return dot;
    }

    // tg: code/modules/antagonists/abductor/machinery/camera.dm:33
    public override async DmTask GrantActions(mob_living user = null)
    {
        if (!Dm.truthy(abduct_created))
        {
            abduct_created = TRUE;
            Dm.append(ref actions, await Dm.new_async<datum_action_innate_teleport_in>(console.pad));
            Dm.append(ref actions, await Dm.new_async<datum_action_innate_teleport_out>(console));
            Dm.append(ref actions, await Dm.new_async<datum_action_innate_teleport_self>(console.pad));
            Dm.append(ref actions, await Dm.new_async<datum_action_innate_vest_mode_swap>(console));
            Dm.append(ref actions, await Dm.new_async<datum_action_innate_vest_disguise_swap>(console));
            Dm.append(ref actions, await Dm.new_async<datum_action_innate_set_droppoint>(console));
        }
        await base.GrantActions(user);
    }

    // tg: code/modules/antagonists/abductor/machinery/camera.dm:44
    public virtual bool IsScientist(mob_living_carbon_human H = null)
    {
        return HAS_TRAIT(H, TRAIT_ABDUCTOR_SCIENTIST_TRAINING);
    }
}

// tg: code/modules/antagonists/abductor/machinery/camera.dm:47
public partial class datum_action_innate_teleport_in : datum_action_innate
{
    // tg: code/modules/antagonists/abductor/machinery/camera.dm:55
    public override async DmTask<object> Activate()
    {
        if (target == null || !iscarbon(owner))
            return null;
        if (world.time < Dm.num(use_delay))
        {
            to_chat(owner, span_warning(I18n.T("You must wait [] to use the [] again!", DisplayTimeText(Dm.num(use_delay) - world.time), target)));
            return null;
        }
        var C = owner as mob_living_carbon_human;
        var remote_eye = C.remote_control as mob_eye_camera_remote;
        var P = target as obj_machinery_abductor_pad;

        var target_area = get_area(remote_eye) as area;
        if (Dm.truthy(Dm.bitand(target_area.area_flags, NOTELEPORT)) && target_area is not area_centcom_abductor_ship)
        {
            to_chat(owner, span_warning(I18n.T("This area is too heavily shielded to safely transport to.")));
            return null;
        }

        if (Dm.truthy(target_area.motion_monitored))
        {
            to_chat(owner, span_warning(I18n.T("This area is too heavily shielded to safely transport to.")));
            return null;
        }

        use_delay = world.time + abductor_pad_cooldown;

        if (SScameras.is_visible_by_cameras(remote_eye.loc))
            P.PadToLoc(remote_eye.loc);
        return null;
    }
}

// tg: code/modules/antagonists/abductor/machinery/camera.dm:79
public partial class datum_action_innate_teleport_out : datum_action_innate
{
    // tg: code/modules/antagonists/abductor/machinery/camera.dm:84
    public override async DmTask<object> Activate()
    {
        if (target == null || !iscarbon(owner))
            return null;
        var console = target as obj_machinery_abductor_console;

        await console.TeleporterRetrieve();
        return null;
    }
}

// tg: code/modules/antagonists/abductor/machinery/camera.dm:92
public partial class datum_action_innate_teleport_self : datum_action_innate
{
    // tg: code/modules/antagonists/abductor/machinery/camera.dm:99
    public override async DmTask<object> Activate()
    {
        if (target == null || !iscarbon(owner))
            return null;
        if (world.time < Dm.num(use_delay))
        {
            to_chat(owner, span_warning(I18n.T("You can only teleport to one place at a time!")));
            return null;
        }
        var C = owner as mob_living_carbon_human;
        var remote_eye = C.remote_control as mob_eye_camera_remote;
        var P = target as obj_machinery_abductor_pad;

        var target_area = get_area(remote_eye) as area;
        if (Dm.truthy(Dm.bitand(target_area.area_flags, NOTELEPORT)) && target_area is not area_centcom_abductor_ship)
        {
            to_chat(owner, span_warning(I18n.T("This area is too heavily shielded to safely transport to.")));
            return null;
        }

        if (Dm.truthy(target_area.motion_monitored))
        {
            to_chat(owner, span_warning(I18n.T("This area is too heavily shielded to safely transport to.")));
            return null;
        }

        use_delay = world.time + teleport_self_cooldown;

        if (SScameras.is_visible_by_cameras(remote_eye.loc))
            P.MobToLoc(remote_eye.loc, C);
        return null;
    }
}

// tg: code/modules/antagonists/abductor/machinery/camera.dm:123
public partial class datum_action_innate_vest_mode_swap : datum_action_innate
{
    // tg: code/modules/antagonists/abductor/machinery/camera.dm:128
    public override async DmTask<object> Activate()
    {
        if (target == null || !iscarbon(owner))
            return null;
        var console = target as obj_machinery_abductor_console;
        console.FlipVest();
        return null;
    }
}

// tg: code/modules/antagonists/abductor/machinery/camera.dm:135
public partial class datum_action_innate_vest_disguise_swap : datum_action_innate
{
    // tg: code/modules/antagonists/abductor/machinery/camera.dm:140
    public override async DmTask<object> Activate()
    {
        if (target == null || !iscarbon(owner))
            return null;
        var console = target as obj_machinery_abductor_console;
        await console.SelectDisguise(remote: 1);
        return null;
    }
}

// tg: code/modules/antagonists/abductor/machinery/camera.dm:146
public partial class datum_action_innate_set_droppoint : datum_action_innate
{
    // tg: code/modules/antagonists/abductor/machinery/camera.dm:151
    public override async DmTask<object> Activate()
    {
        if (target == null || !iscarbon(owner))
            return null;

        var C = owner as mob_living_carbon_human;
        var remote_eye = C.remote_control as mob_eye_camera_remote;

        var console = target as obj_machinery_abductor_console;
        console.SetDroppoint(remote_eye.loc, owner);
        return null;
    }
}
