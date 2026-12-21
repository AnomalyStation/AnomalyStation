// Translated from tgstation (snapshot 1d99bd7f): code/modules/antagonists/abductor/equipment/gland.dm
// Original copyright and license: tgstation, AGPL-3.0 (code). See ../tgstation/LICENSE.
using Anomaly.Core.DmShim;
using Anomaly.Core.Kernel;
using static Anomaly.Core.DmShim.Dm;
using static Anomaly.Core.Tg.Builtins;
using static Anomaly.Core.Tg.Defines;
using static Anomaly.Core.Tg.GlobalProcs;

namespace Anomaly.Core.Tg;

// The base gland: what an experiment starts, what the mind device commands and what the abductor HUD shows. The gland subtypes
// with their effects are in glands/.

// tg: code/modules/antagonists/abductor/equipment/gland.dm:1
public partial class obj_item_organ_heart_gland : obj_item_organ_heart
{
    // tg: code/modules/antagonists/abductor/equipment/gland.dm:26
    public override object Initialize(object mapload = null, params object[] __extra)
    {
        object dot = base.Initialize(mapload, __extra);
        icon_state = pick(Dm.list("health", "spider", "slime", "emp", "species", "egg", "vent", "mindshock", "viral")) as string;
        Waiting.NoSleep(AddElement(typeof(datum_element_update_icon_blocker)));
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:31
    public override async DmTask<object> examine(mob user = null, params object[] __extra)
    {
        object dot = await base.examine(user, __extra);
        if (HAS_MIND_TRAIT(user, TRAIT_ABDUCTOR_SCIENTIST_TRAINING) || isobserver(user))
        {
            DmList lines = dot as DmList;
            Dm.append(ref lines, span_notice(I18n.T("It is \\a []", abductor_hint)));
            dot = lines;
        }
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:36
    public override object Stop()
    {
        return FALSE;
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:39
    public virtual bool ownerCheck()
    {
        if (ishuman(owner))
            return true;
        if (!Dm.truthy(human_only) && iscarbon(owner))
            return true;
        return false;
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:46
    public virtual void Start()
    {
        active = 1;
        activation_cooldown = world.time + rand(cooldown_low, cooldown_high); // COOLDOWN_START
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:50
    public virtual void update_gland_hud()
    {
        if (owner == null)
            return;
        if (Dm.truthy(active_mind_control))
            owner.set_hud_image_state(GLAND_HUD, hud_state: "hudgland_active");
        else if (Dm.truthy(mind_control_uses))
            owner.set_hud_image_state(GLAND_HUD, hud_state: "hudgland_ready");
        else
            owner.set_hud_image_state(GLAND_HUD, hud_state: "hudgland_spent");
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:59
    public virtual async DmTask<object> mind_control(object command = null, mob_living user = null)
    {
        if (!ownerCheck() || !Dm.truthy(mind_control_uses) || Dm.truthy(active_mind_control))
            return FALSE;
        mind_control_uses--;
        owner.balloon_alert(owner, I18n.T("new compulsion"));
        to_chat(owner, span_userdanger(I18n.T("You suddenly feel an irresistible compulsion to follow an order...")));
        to_chat(owner, span_mind_control(Dm.text("[]", command)));
        active_mind_control = TRUE;
        message_admins(Dm.text("[] sent an abductor mind control message to []: []", key_name(user), key_name(owner), command));
        user.log_message(Dm.text("sent an abductor mind control message to []: []", key_name(owner), command), LOG_GAME);
        update_gland_hud();
        var mind_alert = owner.throw_alert(ALERT_MIND_CONTROL, typeof(atom_movable_screen_alert_mind_control)) as atom_movable_screen_alert_mind_control;
        mind_alert.command = command;
        _addtimer(Dm.@new<datum_callback>(this, nameof(clear_mind_control)), mind_control_duration, file: "code/modules/antagonists/abductor/equipment/gland.dm", line: 73);
        return TRUE;
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:75
    public virtual object clear_mind_control()
    {
        if (!ownerCheck() || !Dm.truthy(active_mind_control))
            return FALSE;
        owner.balloon_alert(owner, I18n.T("compulsion forgotten"));
        to_chat(owner, span_userdanger(I18n.T("You feel the compulsion fade, and you <i>completely forget</i> about your previous orders.")));
        owner.clear_alert(ALERT_MIND_CONTROL);
        active_mind_control = FALSE;
        return TRUE;
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:84
    public override async DmTask on_mob_remove(object organ_owner = null, float? special = null, object movement_flags = null)
    {
        await base.on_mob_remove(organ_owner, special, movement_flags);
        var gland_owner = organ_owner as mob_living_carbon;
        active = FALSE;
        if (Dm.initial(this, (obj_item_organ_heart_gland p) => p.uses) == 1)
            uses = Dm.initial(this, (obj_item_organ_heart_gland p) => p.uses);
        var hud = GLOB.huds[DATA_HUD_ABDUCTOR] as datum_atom_hud_abductor;
        hud.remove_atom_from_hud(gland_owner);
        clear_mind_control();
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:94
    public override async DmTask<object> on_mob_insert(mob_living_carbon gland_owner = null, float? special = null, object movement_flags = null)
    {
        object dot = await base.on_mob_insert(gland_owner, special, movement_flags);

        if (!Dm.truthy(Dm.bitand(movement_flags, FROM_ABDUCTOR_SURGERY)) && Dm.truthy(uses))
            Start();
        var hud = GLOB.huds[DATA_HUD_ABDUCTOR] as datum_atom_hud_abductor;
        hud.add_atom_to_hud(gland_owner);
        update_gland_hud();
        return dot;
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:103
    public override async DmTask on_life(object seconds_per_tick = null)
    {
        await base.on_life(seconds_per_tick);

        if (!Dm.truthy(active))
            return;
        if (!ownerCheck())
        {
            active = FALSE;
            return;
        }
        if (Dm.num(activation_cooldown) < world.time) // COOLDOWN_FINISHED
        {
            await activate();
            uses--;
            activation_cooldown = world.time + rand(cooldown_low, cooldown_high); // COOLDOWN_START
        }
        if (!Dm.truthy(uses))
            active = FALSE;
    }

    // tg: code/modules/antagonists/abductor/equipment/gland.dm:117
    public virtual DmTask activate() => DmTask.CompletedTask;
}
